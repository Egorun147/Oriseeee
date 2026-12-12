using Cerberus.Web.Services;
using MiniHttpServer.ORM.Validation;

namespace Cerberus.Web.Models;

public class User
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Введите логин")]
    [MaxLength(20)]
    [Regex(ValidationPatterns.Login, ErrorMessage = "Логин: 3–20 латинских букв, цифр или _")]
    public string Login { get; set; } = string.Empty;

    [Required(ErrorMessage = "Введите email")]
    [MaxLength(100)]
    [Regex(ValidationPatterns.Email, ErrorMessage = "Некорректный email")]
    public string Email { get; set; } = string.Empty;

    [Required]
    [MaxLength(200)]
    public string PasswordHash { get; set; } = string.Empty;

    [Required]
    [Regex("^(user|admin)$")]
    public string Role { get; set; } = Roles.User;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public static class Roles
{
    public const string User = "user";
    public const string Admin = "admin";
}

public class Expansion
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Введите название дополнения")]
    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    [Range(1900, 2100)]
    public int Year { get; set; }

    public string Description { get; set; } = string.Empty;
}

public class Card
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Введите название карты")]
    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Выберите тип карты")]
    [Regex("^(Поддержка|Коварство|Сокровище)$", ErrorMessage = "Неизвестный тип карты")]
    public string Kind { get; set; } = string.Empty;

    [Range(0, 20)]
    public int Copies { get; set; }

    [MaxLength(500)]
    public string SimpleEffect { get; set; } = string.Empty;

    [Required(ErrorMessage = "Укажите цену усиленного эффекта")]
    [MaxLength(500)]
    public string Cost { get; set; } = string.Empty;

    [Required(ErrorMessage = "Опишите усиленный эффект")]
    [MaxLength(500)]
    public string AdvancedEffect { get; set; } = string.Empty;

    [MaxLength(300)]
    [Regex(ValidationPatterns.ImageUrl, ErrorMessage = "Путь к картинке должен начинаться с / и содержать только латиницу, цифры, -, _, ., /")]
    public string ImageUrl { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    [Range(1, int.MaxValue)]
    public int ExpansionId { get; set; }

    [NotMapped]
    public Expansion? Expansion { get; set; }
}

public class RuleSection
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Введите заголовок")]
    [MaxLength(150)]
    public string Title { get; set; } = string.Empty;

    [Required(ErrorMessage = "Раздел не может быть пустым")]
    public string Content { get; set; } = string.Empty;

    [Range(0, 10000)]
    public int SortOrder { get; set; }
}
