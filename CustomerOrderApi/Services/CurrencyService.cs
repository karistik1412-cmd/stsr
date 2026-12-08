using System.Net.Http.Json;

namespace CustomerOrderApi.Services
{
    public class CurrencyService
    {
        private readonly HttpClient _httpClient;

        public CurrencyService(IHttpClientFactory httpClientFactory)
        {
            _httpClient = httpClientFactory.CreateClient("CurrencyClient");
        }

        public async Task<Dictionary<string, decimal>> GetRatesAsync(string baseCurrency)
        {
            var response = await _httpClient.GetFromJsonAsync<CurrencyResponse>(baseCurrency);
            return response?.Rates ?? new Dictionary<string, decimal>();
        }
    }

    public class CurrencyResponse
    {
        public Dictionary<string, decimal> Rates { get; set; } = new();
    }
}
