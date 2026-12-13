using CustomerOrderApi.Data;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics;
using System.Security.Claims;

namespace CustomerOrderApi.Controllers
{
    /// <summary>
    /// Контроллер проверки безопасности, ролей, защиты от CSRF (Anti-Forgery + JWT),
    /// глобальной обработки ошибок и просмотра журнала подозрительных запросов (Лабораторная работа № 9).
    /// </summary>
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    [EnableRateLimiting("fixed")]
    public class SecureController : ControllerBase
    {
        private readonly IAntiforgery _antiforgery;
        private readonly AppDbContext _context;

        public SecureController(IAntiforgery antiforgery, AppDbContext context)
        {
            _antiforgery = antiforgery;
            _context = context;
        }

        /// <summary>
        /// Профиль текущего авторизованного пользователя (защита через JWT [Authorize])
        /// </summary>
        [HttpGet("profile")]
        public IActionResult Profile()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            return Ok(new
            {
                userId,
                email = User.FindFirstValue(ClaimTypes.Email),
                roles = User.FindAll(ClaimTypes.Role).Select(c => c.Value)
            });
        }

        /// <summary>
        /// Доступ только для пользователей с ролью Admin
        /// </summary>
        [Authorize(Roles = "Admin")]
        [HttpGet("adminOnly")]
        public IActionResult AdminOnly()
        {
            return Ok(new { message = "Only Admins can access this endpoint" });
        }

        /// <summary>
        /// Получить CSRF (Anti-Forgery) токен для выполнения защищённых POST-запросов
        /// </summary>
        [HttpGet("csrf-token")]
        public IActionResult GetCsrfToken()
        {
            var tokens = _antiforgery.GetAndStoreTokens(HttpContext);
            return Ok(new
            {
                headerName = tokens.HeaderName ?? "X-CSRF-TOKEN",
                csrfToken = tokens.RequestToken,
                instruction = "Передайте значение csrfToken в заголовке X-CSRF-TOKEN при вызове POST /api/Secure/csrf-protected-action"
            });
        }

        /// <summary>
        /// Защищённое от CSRF действие: требует и валидный JWT-токен, и заголовок X-CSRF-TOKEN
        /// </summary>
        [HttpPost("csrf-protected-action")]
        public async Task<IActionResult> CsrfProtectedAction([FromBody] CsrfActionRequest request)
        {
            try
            {
                await _antiforgery.ValidateRequestAsync(HttpContext);
            }
            catch (AntiforgeryValidationException ex)
            {
                return BadRequest(new
                {
                    message = "CSRF-проверка не пройдена: отсутствует или недействителен заголовок X-CSRF-TOKEN",
                    detail = ex.Message
                });
            }

            return Ok(new
            {
                message = "Запрос успешно прошёл двойную проверку (JWT + Anti-Forgery CSRF токен)",
                executedCommand = request.Command,
                user = User.FindFirstValue(ClaimTypes.Email)
            });
        }

        /// <summary>
        /// Просмотр журнала подозрительных запросов и попыток атак из БД (только для Admin)
        /// </summary>
        [Authorize(Roles = "Admin")]
        [HttpGet("audit-logs")]
        public async Task<IActionResult> GetAuditLogs()
        {
            var logs = await _context.SecurityAuditLogs
                .AsNoTracking()
                .OrderByDescending(l => l.CreatedAt)
                .Take(50)
                .ToListAsync();

            return Ok(logs);
        }

        /// <summary>
        /// Тестовая генерация исключения для демонстрации глобальной обработки ошибок (ProblemDetails без стектрейса)
        /// </summary>
        [AllowAnonymous]
        [DebuggerHidden]
        [HttpGet("test-exception")]
        public IActionResult TriggerTestException()
        {
            throw new InvalidOperationException("Демонстрационное исключение для проверки глобального обработчика ошибок /error (ProblemDetails).");
        }
    }

    public class CsrfActionRequest
    {
        public string Command { get; set; } = "ConfirmOrder";
    }
}
