using System.ComponentModel.DataAnnotations;

namespace auth.DTOs.Auth;

public class DtoCreateUser
{
    [Required(ErrorMessage = "Имя обязательно")]
    [StringLength(50, ErrorMessage = "Имя не длиннее 50 символов")]
    public string firstName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Фамилия обязательна")]
    [StringLength(50, ErrorMessage = "Фамилия не длиннее 50 символов")]
    public string lastName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Пароль обязателен")]
    [MinLength(6, ErrorMessage = "Пароль не короче 6 символов")]
    [MaxLength(100, ErrorMessage = "Пароль не длиннее 100 символов")]
    public string password { get; set; } = string.Empty;

    [Required(ErrorMessage = "Email обязателен")]
    [EmailAddress(ErrorMessage = "Некорректный email")]
    [MaxLength(200, ErrorMessage = "Email не длиннее 200 символов")]
    public string email { get; set; } = string.Empty;
}
