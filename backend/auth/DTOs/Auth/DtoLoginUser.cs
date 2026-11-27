using System.ComponentModel.DataAnnotations;

namespace auth.DTOs.Auth;

public class DtoLoginUser
{
    [Required(ErrorMessage = "Email обязателен")]
    [EmailAddress(ErrorMessage = "Некорректный email")]
    public string email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Пароль обязателен")]
    public string password { get; set; } = string.Empty;
}
