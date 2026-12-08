using System.ComponentModel.DataAnnotations;

namespace CustomerOrderApi.Models
{
    /// <summary>
    /// Модель сообщения чата SignalR (Лабораторная работа № 8 + защита XSS в № 9).
    /// </summary>
    public class ChatMessage
    {
        public long Id { get; set; }
        public Guid ClientMessageId { get; set; }
        public string FromUserId { get; set; } = string.Empty;
        public string FromUsername { get; set; } = string.Empty;
        public string? ToUserId { get; set; }
        public string? ToUsername { get; set; }
        public string? GroupName { get; set; }

        [Required(ErrorMessage = "Текст сообщения не может быть пустым")]
        [MaxLength(4000, ErrorMessage = "Сообщение не должно превышать 4000 символов")]
        public string Text { get; set; } = string.Empty;

        public DateTime SentAt { get; set; } = DateTime.UtcNow;
        public bool IsRead { get; set; }
    }
}
