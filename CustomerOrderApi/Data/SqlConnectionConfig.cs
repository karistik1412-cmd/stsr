using Microsoft.Data.SqlClient;

namespace CustomerOrderApi.Data
{
    /// <summary>
    /// Конфигурация подключения к SQL Server:
    /// - Локально в Visual Studio: localhost\SQLEXPRESS, БД ProductDb (Windows-аутентификация).
    /// - В Docker Compose (Лабораторная работа № 10): переопределяется через переменные окружения
    ///   ConnectionStrings__DefaultConnection или ConnectionStrings__DefaultConnection2.
    /// </summary>
    public static class SqlConnectionConfig
    {
        /// <summary>
        /// Основная строка подключения к локальной базе данных ProductDb на SQL Server Express.
        /// </summary>
        public const string DefaultConnectionString =
            @"Server=localhost\SQLEXPRESS;Database=ProductDb;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=True";

        /// <summary>
        /// Возвращает актуальную строку подключения (поддерживает и DefaultConnection2 из docker-compose.yml методички, и DefaultConnection).
        /// </summary>
        public static string GetConnectionString(IConfiguration configuration)
        {
            var dockerConn2 = configuration.GetConnectionString("DefaultConnection2");
            if (!string.IsNullOrWhiteSpace(dockerConn2))
            {
                return dockerConn2;
            }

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
