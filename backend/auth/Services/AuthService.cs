using auth.DTOs.Auth;
using auth.Models;
using auth.Repositories;
using Auth;
using Microsoft.AspNetCore.Identity;
using Shared.Errors;

namespace auth.Services;

// Бизнес-логика авторизации: регистрация, вход и получение профиля.
public class AuthService
{
    private readonly AuthRepository _authRepository;
    private readonly ServiceToken _serviceToken;
    private readonly IPasswordHasher<User> _passwordHasher;

    // Получает репозиторий, генератор токенов и хешер паролей через DI.
    public AuthService(
        AuthRepository authRepository,
        ServiceToken serviceToken,
        IPasswordHasher<User> passwordHasher)
    {
        _authRepository = authRepository;
        _serviceToken = serviceToken;
        _passwordHasher = passwordHasher;
    }

    // Возвращает профиль по id или кидает 404, если пользователя нет.
    public async Task<DtoUserResponse> GetUserByIdAsync(string userId)
    {
        var user = await _authRepository.FindByIdAsync(userId)
            ?? throw new NotFoundException("Пользователь не найден");

        return new DtoUserResponse(user);
    }

    // Проверяет email и пароль и выдаёт JWT при успехе.
    public async Task<string> CreateTokenAsync(string email, string password)
    {
        var user = await _authRepository.FindByEmailAsync(NormalizeEmail(email));

        // Одинаковый ответ для несуществующего email и неверного пароля,
        // чтобы не раскрывать, какие email зарегистрированы.
        if (user is null || !VerifyPassword(user, password))
            throw new UnauthorizedException("Неверный email или пароль");

        return _serviceToken.GenerateToken(
            user.Email,
            user.Id,
            user.FirstName,
            user.LastName);
    }

    // Регистрирует нового пользователя, если email ещё не занят.
    public async Task<DtoUserResponse> CreateUserAsync(DtoCreateUser request)
    {
        var email = NormalizeEmail(request.email);

        if (await _authRepository.FindByEmailAsync(email) is not null)
            throw new ConflictException("Пользователь с таким email уже существует");

        var user = new User
        {
            FirstName = request.firstName.Trim(),
            LastName = request.lastName.Trim(),
            Email = email
        };

        // Пароль сохраняем только в виде хеша.
        user.PasswordHash = _passwordHasher.HashPassword(user, request.password);

        await _authRepository.InsertAsync(user);
        return new DtoUserResponse(user);
    }

    // Сверяет пароль с сохранённым хешем; любой неуспех считается ошибкой.
    private bool VerifyPassword(User user, string password) =>
        _passwordHasher.VerifyHashedPassword(user, user.PasswordHash, password)
            != PasswordVerificationResult.Failed;

    // Приводит email к единому виду: без пробелов и в нижнем регистре.
    private static string NormalizeEmail(string email) =>
        email.Trim().ToLowerInvariant();
}
