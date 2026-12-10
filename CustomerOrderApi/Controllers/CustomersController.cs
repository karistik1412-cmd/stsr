using CustomerOrderApi.Data;
using CustomerOrderApi.Models;
using CustomerOrderApi.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace CustomerOrderApi.Controllers
{
    /// <summary>
    /// Контроллер управления клиентами с защитой от SQL-инъекций, XSS, CSRF ([Authorize]),
    /// валидацией Data Annotations и логированием подозрительных запросов (Лабораторная работа № 9).
    /// </summary>
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    [EnableRateLimiting("fixed")]
    public class CustomersController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly ILogger<CustomersController> _logger;

        public CustomersController(AppDbContext context, ILogger<CustomersController> logger)
        {
            _context = context;
            _logger = logger;
        }

        /// <summary>
        /// Получить список всех клиентов
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var customers = await _context.Customers.AsNoTracking().ToListAsync();
            return Ok(customers);
        }

        /// <summary>
        /// Безопасный поиск клиента по имени с параметризацией в EF Core (защита от SQL-инъекций)
        /// </summary>
        /// <param name="name">Имя клиента (даже при вводе '; DROP TABLE Customers; -- передаётся как параметр)</param>
        [HttpGet("search")]
        public async Task<IActionResult> Search([FromQuery] string name)
        {
            if (InputSanitizer.IsSuspicious(name, out var threatType))
            {
                await LogSuspiciousInputAsync(threatType, $"Подозрительный поисковый запрос name={name}");
            }

            var customers = await _context.Customers
                .Where(c => c.Name == name) // параметризация LINQ — защита от SQL-инъекций
                .ToListAsync();

            return Ok(customers);
        }

        /// <summary>
        /// Безопасный поиск клиента через FromSqlInterpolated (параметризованный SQL)
        /// </summary>
        [HttpGet("search-sql")]
        public async Task<IActionResult> SearchInterpolated([FromQuery] string name)
        {
            if (InputSanitizer.IsSuspicious(name, out var threatType))
            {
                await LogSuspiciousInputAsync(threatType, $"Подозрительный SQL-поиск name={name}");
            }

            // FromSqlInterpolated автоматически создаёт SqlParameter (@p0)
            var customers = await _context.Customers
                .FromSqlInterpolated($"SELECT * FROM Customers WHERE Name = {name}")
                .ToListAsync();

            return Ok(customers);
        }

        /// <summary>
        /// Получить клиента по ID
        /// </summary>
        [HttpGet("{id:int:min(1)}")]
        public async Task<IActionResult> GetById(int id)
        {
            var customer = await _context.Customers.FindAsync(id);
            return customer == null ? NotFound() : Ok(customer);
        }

        /// <summary>
        /// Создать нового клиента (проверка Data Annotations + логирование подозрительных запросов + санация XSS)
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> Create([FromBody] Customer customer)
        {
            // Логирование подозрительных запросов по методичке (SQL-инъекции / XSS)
            if (customer.Name.Contains("'") || customer.Name.Contains("--") ||
                InputSanitizer.IsSuspicious(customer.Name, out _))
            {
                Console.WriteLine("Подозрительный ввод: {0}", customer.Name);
                _logger.LogWarning("Подозрительный ввод при создании клиента: {CustomerName}", customer.Name);
                await LogSuspiciousInputAsync("Suspicious Customer Input", $"Подозрительное имя клиента: {customer.Name}");
            }

            // Сбрасываем Id в 0, чтобы SQL Server сам сгенерировал IDENTITY (даже если из Swagger пришло id: 1)
            customer.Id = 0;

            // Экранирование HTML-тегов для защиты от Stored XSS
            customer.Name = InputSanitizer.SanitizeHtml(customer.Name);

            _context.Customers.Add(customer);
            await _context.SaveChangesAsync();

            return CreatedAtAction(nameof(GetById), new { id = customer.Id }, customer);
        }

        /// <summary>
        /// Обновить данные клиента
        /// </summary>
        [HttpPut("{id:int:min(1)}")]
        public async Task<IActionResult> Update(int id, [FromBody] Customer updated)
        {
            var customer = await _context.Customers.FindAsync(id);
            if (customer == null) return NotFound();

            if (updated.Name.Contains("'") || updated.Name.Contains("--") ||
                InputSanitizer.IsSuspicious(updated.Name, out _))
            {
                Console.WriteLine("Подозрительный ввод при обновлении: {0}", updated.Name);
                await LogSuspiciousInputAsync("Suspicious Customer Update", $"Подозрительное имя: {updated.Name}");
            }

            customer.Name = InputSanitizer.SanitizeHtml(updated.Name);
            customer.Email = updated.Email;

            await _context.SaveChangesAsync();
            return Ok(customer);
        }

        /// <summary>
        /// Удалить клиента по ID
        /// </summary>
        [HttpDelete("{id:int:min(1)}")]
        public async Task<IActionResult> Delete(int id)
        {
            var customer = await _context.Customers.FindAsync(id);
            if (customer == null) return NotFound();

            _context.Customers.Remove(customer);
            await _context.SaveChangesAsync();
            return NoContent();
        }

        private async Task LogSuspiciousInputAsync(string eventType, string details)
        {
            var log = new SecurityAuditLog
            {
                EventType = eventType,
                Endpoint = $"{HttpContext.Request.Method} {HttpContext.Request.Path}",
                Details = details.Length > 1000 ? details[..1000] : details,
                ClientIp = HttpContext.Connection.RemoteIpAddress?.ToString(),
                UserEmail = User.FindFirstValue(ClaimTypes.Email),
                CreatedAt = DateTime.UtcNow
            };

            _context.SecurityAuditLogs.Add(log);
            await _context.SaveChangesAsync();
        }
    }
}
