using Microsoft.Data.SqlClient;

namespace CustomerOrderApi.Data
{
    /// <summary>
    /// Конфигурация подключения к SQL Server (localhost\SQLEXPRESS, БД ProductDb).
    /// </summary>
    public static class SqlConnectionConfig
    {
        /// <summary>
        /// Основная строка подключения к существующей базе данных ProductDb на SQL Server Express.
        /// Если потребуется переключиться на другую БД, измените параметр Database=... здесь и в appsettings.json.
        /// </summary>
        public const string DefaultConnectionString =
            @"Server=localhost\SQLEXPRESS;Database=ProductDb;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=True";

        /// <summary>
        /// Возвращает актуальную строку подключения из конфигурации или явную константу по умолчанию.
        /// </summary>
        public static string GetConnectionString(IConfiguration configuration)
        {
            var fromConfig = configuration.GetConnectionString("DefaultConnection");
            return string.IsNullOrWhiteSpace(fromConfig) ? DefaultConnectionString : fromConfig;
        }

        /// <summary>
        /// Возвращает безопасное описание подключения (сервер и имя БД) без вывода учётных данных/секретов в логи.
        /// </summary>
        public static string DescribeSafe(string connectionString)
        {
            try
            {
                var builder = new SqlConnectionStringBuilder(connectionString);
                return $"{builder.DataSource} / {builder.InitialCatalog}";
            }
            catch
            {
                return "SQL Server (не удалось разобрать строку подключения)";
            }
        }
    }
}
