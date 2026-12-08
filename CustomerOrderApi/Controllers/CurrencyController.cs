using CustomerOrderApi.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace CustomerOrderApi.Controllers
{
    /// <summary>
    /// Контроллер получения курсов валют с внешнего API (Лабораторная работа № 6 + защита [Authorize] в № 9).
    /// </summary>
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    [EnableRateLimiting("fixed")]
    public class CurrencyController : ControllerBase
    {
        private readonly CurrencyService _currencyService;

        public CurrencyController(CurrencyService currencyService)
        {
            _currencyService = currencyService;
        }

        /// <summary>
        /// Получить список курсов валют относительно заданной валюты (например, USD)
        /// </summary>
        [HttpGet("{baseCurrency}")]
        public async Task<IActionResult> GetRates(string baseCurrency = "USD")
        {
            var rates = await _currencyService.GetRatesAsync(baseCurrency);
            return Ok(rates);
        }
    }
}
