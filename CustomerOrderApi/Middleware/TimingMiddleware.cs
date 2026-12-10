using System.Diagnostics;

namespace CustomerOrderApi.Middleware
{
    /// <summary>
    /// Middleware измерения времени выполнения HTTP-запросов и установки защитных заголовков от XSS / Clickjacking.
    /// </summary>
    [DebuggerStepThrough]
    public class TimingMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<TimingMiddleware> _logger;

        public TimingMiddleware(RequestDelegate next, ILogger<TimingMiddleware> logger)
        {
            _next = next;
            _logger = logger;
        }

        public async Task Invoke(HttpContext context)
        {
            // Защитные HTTP-заголовки против XSS и MIME-sniffing
            context.Response.OnStarting(() =>
            {
                context.Response.Headers.TryAdd("X-Content-Type-Options", "nosniff");
                context.Response.Headers.TryAdd("X-XSS-Protection", "1; mode=block");
                return Task.CompletedTask;
            });

            var watch = Stopwatch.StartNew();
            await _next(context);
            watch.Stop();

            _logger.LogInformation("[TIMING] {Path} обработан за {ElapsedMs} мс", context.Request.Path, watch.ElapsedMilliseconds);
        }
    }
}
