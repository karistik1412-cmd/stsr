using Microsoft.Extensions.Caching.Memory;

namespace CustomerOrderApi.Services
{
    public class CurrencyBackgroundService : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly IMemoryCache _cache;
        private readonly ILogger<CurrencyBackgroundService> _logger;

        public CurrencyBackgroundService(
            IServiceScopeFactory scopeFactory,
            IMemoryCache cache,
            ILogger<CurrencyBackgroundService> logger)
        {
            _scopeFactory = scopeFactory;
            _cache = cache;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    using var scope = _scopeFactory.CreateScope();
                    var currencyService = scope.ServiceProvider.GetRequiredService<CurrencyService>();
                    var rates = await currencyService.GetRatesAsync("USD");
                    _cache.Set("LatestRates", rates, TimeSpan.FromMinutes(10));
                    _logger.LogInformation("Курсы валют обновлены в фоновом сервисе: {Time}", DateTimeOffset.Now);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning("Не удалось обновить курсы валют с внешнего API: {Message}", ex.Message);
                }

                await Task.Delay(TimeSpan.FromMinutes(5), stoppingToken);
            }
        }
    }
}
