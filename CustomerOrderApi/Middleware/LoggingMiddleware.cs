using System.Diagnostics;
using System.Text.RegularExpressions;

namespace CustomerOrderApi.Middleware
{
    /// <summary>
    /// Middleware логирования запросов с исключением конфиденциальных данных (паролей, токенов, ключей) из логов (Лабораторная работа № 9).
    /// </summary>
    [DebuggerStepThrough]
    public class LoggingMiddleware
    {
        private static readonly HashSet<string> SensitiveHeaders = new(StringComparer.OrdinalIgnoreCase)
        {
            "Authorization",
            "Cookie",
            "Set-Cookie",
            "X-CSRF-TOKEN"
        };

        private static readonly Regex SensitiveQueryRegex = new(
            @"(password|pwd|token|secret|access_token|key)=([^&]*)",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private readonly RequestDelegate _next;
        private readonly ILogger<LoggingMiddleware> _logger;

        public LoggingMiddleware(RequestDelegate next, ILogger<LoggingMiddleware> logger)
        {
            _next = next;
            _logger = logger;
        }

        public async Task Invoke(HttpContext context)
        {
            var safeQuery = MaskSensitiveQuery(context.Request.QueryString.Value);
            var maskedAuth = SensitiveHeaders.Any(h => context.Request.Headers.ContainsKey(h))
                ? "[MASKED]"
                : "none";

            _logger.LogInformation(
                "[REQUEST] {Method} {Path}{Query} | AuthHeaders={AuthStatus}",
                context.Request.Method,
                context.Request.Path,
                safeQuery,
                maskedAuth);

            await _next(context);

            _logger.LogInformation(
                "[RESPONSE] {Method} {Path} -> {StatusCode}",
                context.Request.Method,
                context.Request.Path,
                context.Response.StatusCode);
        }

        public static string MaskSensitiveQuery(string? query)
        {
            if (string.IsNullOrEmpty(query))
            {
                return string.Empty;
            }

            return SensitiveQueryRegex.Replace(query, "$1=***REDACTED***");
        }
    }
}
