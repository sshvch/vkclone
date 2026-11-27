namespace user.Services;

/// <summary>
/// Данные текущего пользователя из проверенного JWT,
/// нужные для создания профиля при первом обращении.
/// </summary>
public sealed record UserProfileClaims(
    string Id,
    string Email,
    string FirstName,
    string LastName);
