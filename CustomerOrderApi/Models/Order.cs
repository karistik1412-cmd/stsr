using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CustomerOrderApi.Models
{
    /// <summary>
    /// Модель заказа клиента с валидацией входных данных.
    /// </summary>
    public class Order
    {
        public int Id { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Некорректный идентификатор клиента")]
        public int CustomerId { get; set; }

        [Required(ErrorMessage = "Название товара обязательно")]
        [StringLength(200, ErrorMessage = "Название товара не должно превышать 200 символов")]
        public string Product { get; set; } = string.Empty;

        [Column(TypeName = "decimal(18,2)")]
        [Range(typeof(decimal), "0.01", "999999999", ErrorMessage = "Сумма заказа должна быть больше нуля")]
        public decimal Amount { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
