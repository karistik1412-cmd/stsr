using System.ComponentModel.DataAnnotations;

namespace CustomerOrderApi.Models
{
    /// <summary>
    /// Журнал подозрительных запросов и попыток атак (SQL-инъекции, XSS, CSRF) в базе данных.
    /// </summary>
    public class SecurityAuditLog
    {
        public int Id { get; set; }

        [Required]
        [MaxLength(100)]
        public string EventType { get; set; } = string.Empty;

        [Required]
        [MaxLength(255)]
        public string Endpoint { get; set; } = string.Empty;

        [MaxLength(1000)]
        public string Details { get; set; } = string.Empty;

        [MaxLength(64)]
        public string? ClientIp { get; set; }

        [MaxLength(256)]
        public string? UserEmail { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
