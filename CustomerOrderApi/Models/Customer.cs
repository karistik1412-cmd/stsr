using System.ComponentModel.DataAnnotations;

namespace CustomerOrderApi.Models
{
    /// <summary>
    /// Модель клиента с валидацией входных данных (Data Annotations — Лабораторная работа № 9).
    /// </summary>
    public class Customer
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Имя обязательно")]
        [StringLength(100, ErrorMessage = "Имя не должно превышать 100 символов")]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "Email обязателен")]
        [EmailAddress(ErrorMessage = "Некорректный email")]
        [StringLength(150, ErrorMessage = "Email не должен превышать 150 символов")]
        public string Email { get; set; } = string.Empty;
    }
}
