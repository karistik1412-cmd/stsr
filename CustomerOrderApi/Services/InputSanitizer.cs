using System.Net;

namespace CustomerOrderApi.Services
{
    /// <summary>
    /// Утилита проверки подозрительного ввода (SQLi / XSS паттерны) и санации HTML-строк.
    /// </summary>
    public static class InputSanitizer
    {
        private static readonly string[] SqlSuspiciousPatterns =
        {
            "'", "--", "/*", "*/", "xp_", "drop table", "union select", "or 1=1", "exec("
        };

        private static readonly string[] XssSuspiciousPatterns =
        {
            "<script", "javascript:", "onerror=", "onload=", "<iframe", "<svg"
        };

        public static bool ContainsSqlInjectionPattern(string? input)
        {
            if (string.IsNullOrEmpty(input)) return false;
            return SqlSuspiciousPatterns.Any(p => input.Contains(p, StringComparison.OrdinalIgnoreCase));
        }

        public static bool ContainsXssPattern(string? input)
        {
            if (string.IsNullOrEmpty(input)) return false;
            return XssSuspiciousPatterns.Any(p => input.Contains(p, StringComparison.OrdinalIgnoreCase));
        }

        public static bool IsSuspicious(string? input, out string threatType)
        {
            if (ContainsSqlInjectionPattern(input))
            {
                threatType = "Potential SQL Injection";
                return true;
            }

            if (ContainsXssPattern(input))
            {
                threatType = "Potential XSS";
                return true;
            }

            threatType = string.Empty;
            return false;
        }

        /// <summary>
        /// Серверное экранирование опасных HTML-символов для защиты от Stored XSS.
        /// </summary>
        public static string SanitizeHtml(string? input)
        {
            if (string.IsNullOrEmpty(input)) return string.Empty;
            return WebUtility.HtmlEncode(input);
        }
    }
}
