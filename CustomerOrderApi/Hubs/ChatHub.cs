using CustomerOrderApi.Data;
using CustomerOrderApi.Models;
using CustomerOrderApi.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using System.Collections.Concurrent;

namespace CustomerOrderApi.Hubs
{
    /// <summary>
    /// SignalR-хаб чата с защитой авторизации [Authorize] и санацией сообщений от XSS.
    /// </summary>
    [Authorize]
    public class ChatHub : Hub
    {
        private static readonly ConcurrentDictionary<string, string> _connections = new();
        private static readonly ConcurrentDictionary<string, ConcurrentBag<string>> _userConnections = new();

        private readonly AppDbContext _dbContext;
        private readonly ILogger<ChatHub> _logger;

        public ChatHub(AppDbContext dbContext, ILogger<ChatHub> logger)
        {
            _dbContext = dbContext;
            _logger = logger;
        }

        public async Task Register(string username)
        {
            var safeUsername = InputSanitizer.SanitizeHtml(username);
            _connections[Context.ConnectionId] = safeUsername;

            var bag = _userConnections.GetOrAdd(safeUsername, _ => new ConcurrentBag<string>());
            bag.Add(Context.ConnectionId);

            await Clients.Caller.SendAsync("Registered", safeUsername);
            await Clients.All.SendAsync("ReceiveSystemMessage", $"{safeUsername} подключился");

            var history = await _dbContext.ChatMessages
                .Where(m => m.GroupName == null && m.ToUserId == null)
                .OrderByDescending(m => m.SentAt)
                .Take(20)
                .OrderBy(m => m.SentAt)
                .ToListAsync();

            await Clients.Caller.SendAsync("LoadHistory", history);
        }

        public async Task SendMessageToAll(string message)
        {
            var username = _connections.GetValueOrDefault(Context.ConnectionId, "Guest");
            var userId = Context.UserIdentifier ?? "anonymous";

            if (InputSanitizer.IsSuspicious(message, out var threatType))
            {
                _logger.LogWarning("Подозрительное сообщение в чате ({Threat}): от {User}", threatType, username);
            }

            var safeMessage = InputSanitizer.SanitizeHtml(message);

            var chatMessage = new ChatMessage
            {
                ClientMessageId = Guid.NewGuid(),
                FromUserId = userId,
                FromUsername = username,
                Text = safeMessage,
                SentAt = DateTime.UtcNow,
                IsRead = false
            };

            await _dbContext.ChatMessages.AddAsync(chatMessage);
            await _dbContext.SaveChangesAsync();

            await Clients.All.SendAsync("ReceiveMessage", username, safeMessage, chatMessage.SentAt);
        }

        public async Task SendMessageToAdmin(string message)
        {
            var fromUserId = Context.UserIdentifier ?? "anonymous";
            var fromUsername = _connections.GetValueOrDefault(Context.ConnectionId, "Guest");
            var toUsername = "admin@example.com";
            var safeMessage = InputSanitizer.SanitizeHtml(message);

            var chatMessage = new ChatMessage
            {
                ClientMessageId = Guid.NewGuid(),
                FromUserId = fromUserId,
                FromUsername = fromUsername,
                ToUserId = toUsername,
                ToUsername = toUsername,
                Text = safeMessage,
                SentAt = DateTime.UtcNow,
                IsRead = false
            };

            await _dbContext.ChatMessages.AddAsync(chatMessage);
            await _dbContext.SaveChangesAsync();

            if (_userConnections.TryGetValue(toUsername, out var conns))
            {
                foreach (var conn in conns)
                {
                    await Clients.Client(conn).SendAsync("ReceivePrivateMessage", fromUsername, safeMessage, chatMessage.SentAt);
                }
            }

            await Clients.Caller.SendAsync("PrivateMessageSent", toUsername, safeMessage, chatMessage.SentAt);
        }

        public async Task SendPrivateMessage(string toUsername, string message)
        {
            var fromUserId = Context.UserIdentifier ?? "anonymous";
            var fromUsername = _connections.GetValueOrDefault(Context.ConnectionId, "Guest");
            var safeTarget = InputSanitizer.SanitizeHtml(toUsername);
            var safeMessage = InputSanitizer.SanitizeHtml(message);

            var chatMessage = new ChatMessage
            {
                ClientMessageId = Guid.NewGuid(),
                FromUserId = fromUserId,
                FromUsername = fromUsername,
                ToUserId = safeTarget,
                ToUsername = safeTarget,
                Text = safeMessage,
                SentAt = DateTime.UtcNow,
                IsRead = false
            };

            await _dbContext.ChatMessages.AddAsync(chatMessage);
            await _dbContext.SaveChangesAsync();

            if (_userConnections.TryGetValue(safeTarget, out var conns))
            {
                foreach (var conn in conns)
                {
                    await Clients.Client(conn).SendAsync("ReceivePrivateMessage", fromUsername, safeMessage, chatMessage.SentAt);
                }
            }

            await Clients.Caller.SendAsync("PrivateMessageSent", safeTarget, safeMessage, chatMessage.SentAt);
        }

        public async Task SendMessageToGroup(string groupName, string message)
        {
            var username = _connections.GetValueOrDefault(Context.ConnectionId, "Guest");
            var userId = Context.UserIdentifier ?? "anonymous";
            var safeGroup = InputSanitizer.SanitizeHtml(groupName);
            var safeMessage = InputSanitizer.SanitizeHtml(message);

            var chatMessage = new ChatMessage
            {
                ClientMessageId = Guid.NewGuid(),
                FromUserId = userId,
                FromUsername = username,
                GroupName = safeGroup,
                Text = safeMessage,
                SentAt = DateTime.UtcNow,
                IsRead = false
            };

            await _dbContext.ChatMessages.AddAsync(chatMessage);
            await _dbContext.SaveChangesAsync();

            await Clients.Group(safeGroup).SendAsync("ReceiveMessage", username, safeMessage, chatMessage.SentAt);
        }

        public async Task JoinGroup(string groupName)
        {
            var safeGroup = InputSanitizer.SanitizeHtml(groupName);
            await Groups.AddToGroupAsync(Context.ConnectionId, safeGroup);
            var username = _connections.GetValueOrDefault(Context.ConnectionId, "Guest");

            var history = await _dbContext.ChatMessages
                .Where(m => m.GroupName == safeGroup)
                .OrderByDescending(m => m.SentAt)
                .Take(20)
                .OrderBy(m => m.SentAt)
                .ToListAsync();

            await Clients.Caller.SendAsync("LoadHistory", history);
            await Clients.Group(safeGroup).SendAsync("ReceiveSystemMessage", $"{username} присоединился к комнате {safeGroup}");
        }

        public async Task LeaveGroup(string groupName)
        {
            var safeGroup = InputSanitizer.SanitizeHtml(groupName);
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, safeGroup);
            var username = _connections.GetValueOrDefault(Context.ConnectionId, "Guest");
            await Clients.Group(safeGroup).SendAsync("ReceiveSystemMessage", $"{username} покинул комнату {safeGroup}");
        }

        public override async Task OnDisconnectedAsync(Exception? exception)
        {
            if (_connections.TryRemove(Context.ConnectionId, out var username))
            {
                if (_userConnections.TryGetValue(username, out var bag))
                {
                    var newBag = new ConcurrentBag<string>(bag.Where(id => id != Context.ConnectionId));
                    _userConnections[username] = newBag;
                }
                await Clients.All.SendAsync("ReceiveSystemMessage", $"{username} отключился");
            }

            await base.OnDisconnectedAsync(exception);
        }
    }
}
