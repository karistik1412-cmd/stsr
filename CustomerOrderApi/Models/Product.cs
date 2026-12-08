using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CustomerOrderApi.Models
{
    /// <summary>
    /// Модель товара (соответствует существующей таблице dbo.Products в базе ProductDb).
    /// </summary>
    public class Product
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Название товара обязательно")]
        [StringLength(150, ErrorMessage = "Название товара не должно превышать 150 символов")]
        public string Name { get; set; } = string.Empty;

        [Column(TypeName = "decimal(18,2)")]
        [Range(typeof(decimal), "0.01", "999999999", ErrorMessage = "Цена товара должна быть больше нуля")]
        public decimal Price { get; set; }

        [Required(ErrorMessage = "Категория товара обязательна")]
        [StringLength(100, ErrorMessage = "Категория не должна превышать 100 символов")]
        public string Category { get; set; } = string.Empty;
    }
}
