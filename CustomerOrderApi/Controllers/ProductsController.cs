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
    /// Контроллер управления товарами (работает с таблицей dbo.Products из вашей базы ProductDb).
    /// </summary>
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    [EnableRateLimiting("fixed")]
    public class ProductsController : ControllerBase
    {
        private readonly AppDbContext _context;

        public ProductsController(AppDbContext context)
        {
            _context = context;
        }

        /// <summary>
        /// Получить все товары с пагинацией
        /// </summary>
        [HttpGet]
        public async Task<ActionResult<IEnumerable<Product>>> GetAll(int page = 1, int pageSize = 10)
        {
            page = Math.Max(1, page);
            pageSize = Math.Clamp(pageSize, 1, 100);

            var items = await _context.Products
                .AsNoTracking()
                .OrderBy(p => p.Id)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return Ok(items);
        }

        /// <summary>
        /// Безопасный поиск товаров по категории (параметризованный LINQ)
        /// </summary>
        [HttpGet("category/{name}")]
        public async Task<ActionResult<IEnumerable<Product>>> GetByCategory(string name)
        {
            var products = await _context.Products
                .Where(p => p.Category == name)
                .ToListAsync();

            if (!products.Any()) return NotFound();
            return Ok(products);
        }

        /// <summary>
        /// Получить товар по ID
        /// </summary>
        [HttpGet("{id:int:min(1)}")]
        public async Task<ActionResult<Product>> GetById(int id)
        {
            var product = await _context.Products.FindAsync(id);
            return product == null ? NotFound() : Ok(product);
        }

        /// <summary>
        /// Добавить новый товар
        /// </summary>
        [HttpPost]
        public async Task<ActionResult<Product>> Create([FromBody] Product product)
        {
            product.Id = 0;
            product.Name = InputSanitizer.SanitizeHtml(product.Name);
            product.Category = InputSanitizer.SanitizeHtml(product.Category);

            _context.Products.Add(product);
            await _context.SaveChangesAsync();

            return CreatedAtAction(nameof(GetById), new { id = product.Id }, product);
        }

        /// <summary>
        /// Обновить данные товара
        /// </summary>
        [HttpPut("{id:int:min(1)}")]
        public async Task<IActionResult> Update(int id, [FromBody] Product updatedProduct)
        {
            var product = await _context.Products.FindAsync(id);
            if (product == null) return NotFound();

            product.Name = InputSanitizer.SanitizeHtml(updatedProduct.Name);
            product.Price = updatedProduct.Price;
            product.Category = InputSanitizer.SanitizeHtml(updatedProduct.Category);

            await _context.SaveChangesAsync();
            return Ok(product);
        }

        /// <summary>
        /// Удалить товар
        /// </summary>
        [HttpDelete("{id:int:min(1)}")]
        public async Task<IActionResult> Delete(int id)
        {
            var product = await _context.Products.FindAsync(id);
            if (product == null) return NotFound();

            _context.Products.Remove(product);
            await _context.SaveChangesAsync();
            return NoContent();
        }
    }
}
