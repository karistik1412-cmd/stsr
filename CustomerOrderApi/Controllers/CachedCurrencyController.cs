using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Caching.Memory;

namespace CustomerOrderApi.Controllers
{
    /// <summary>
    /// Контроллер для работы с кэшированными курсами валют из фонового сервиса (Лабораторная работа № 7 + [Authorize] в № 9).
    /// </summary>
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    [EnableRateLimiting("fixed")]
    public class CachedCurrencyController : ControllerBase
    {
        private readonly IMemoryCache _cache;

        public CachedCurrencyController(IMemoryCache cache)
        {
            _cache = cache;
        }

        /// <summary>
        /// Получить актуальные курсы валют из кэша (загружаются фоновым сервисом CurrencyBackgroundService)
        /// </summary>
        [HttpGet]
        public IActionResult GetLatestRates()
        {
            if (_cache.TryGetValue("LatestRates", out Dictionary<string, decimal>? rates) && rates != null)
            {
                return Ok(rates);
            }

            return NotFound(new { message = "Данные о курсах валют ещё не загружены" });
        }
    }
}
