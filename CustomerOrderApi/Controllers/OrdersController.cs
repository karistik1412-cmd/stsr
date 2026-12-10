using CustomerOrderApi.Data;
using CustomerOrderApi.Models;
using CustomerOrderApi.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

namespace CustomerOrderApi.Controllers
{
    /// <summary>
    /// Контроллер управления заказами клиентов с защитой [Authorize] и валидацией моделей.
    /// </summary>
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    [EnableRateLimiting("fixed")]
    public class OrdersController : ControllerBase
    {
        private readonly AppDbContext _context;

        public OrdersController(AppDbContext context)
        {
            _context = context;
        }

        /// <summary>
        /// Получить список всех заказов
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var orders = await _context.Orders.AsNoTracking().ToListAsync();
            return Ok(orders);
        }

        /// <summary>
        /// Получить заказ по ID
        /// </summary>
        [HttpGet("{id:int:min(1)}")]
        public async Task<IActionResult> GetById(int id)
        {
            var order = await _context.Orders.FindAsync(id);
            return order == null ? NotFound() : Ok(order);
        }

        /// <summary>
        /// Получить заказы конкретного клиента по ID клиента
        /// </summary>
        [HttpGet("customer/{customerId:int:min(1)}")]
        public async Task<IActionResult> GetByCustomer(int customerId)
        {
            var customerOrders = await _context.Orders
                .Where(o => o.CustomerId == customerId)
                .ToListAsync();

            return Ok(customerOrders);
        }

        /// <summary>
        /// Создать новый заказ клиента
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> Create([FromBody] Order order)
        {
            var customerExists = await _context.Customers.AnyAsync(c => c.Id == order.CustomerId);
            if (!customerExists)
            {
                return BadRequest(new { message = $"Клиент с Id={order.CustomerId} не найден в БД." });
            }

            order.Id = 0;
            order.Product = InputSanitizer.SanitizeHtml(order.Product);
            order.CreatedAt = DateTime.UtcNow;

            _context.Orders.Add(order);
            await _context.SaveChangesAsync();

            return CreatedAtAction(nameof(GetById), new { id = order.Id }, order);
        }

        /// <summary>
        /// Удалить заказ по ID
        /// </summary>
        [HttpDelete("{id:int:min(1)}")]
        public async Task<IActionResult> Delete(int id)
        {
            var order = await _context.Orders.FindAsync(id);
            if (order == null) return NotFound();

            _context.Orders.Remove(order);
            await _context.SaveChangesAsync();
            return NoContent();
        }
    }
}
