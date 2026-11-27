using auth.DTOs.Auth;
using auth.Models;
using auth.Repositories;
using Auth;
using Microsoft.AspNetCore.Identity;
using Shared.Errors;

namespace auth.Services;

public class AuthService
{
    private readonly AuthRepository _authRepository;
    private readonly ServiceToken _serviceToken;
    private readonly IPasswordHasher<User> _passwordHasher;

    public AuthService(
        AuthRepository authRepository,
        ServiceToken serviceToken,
        IPasswordHasher<User> passwordHasher)
    {
        _authRepository = authRepository;
        _serviceToken = serviceToken;
        _passwordHasher = passwordHasher;
    }

    public async Task<DtoUserResponse> GetUserByIdAsync(string userId)
    {
        var user = await _authRepository.FindByIdAsync(userId)
            ?? throw new NotFoundException("Пользователь не найден");

        return new DtoUserResponse(user);
    }

    public async Task<string> CreateTokenAsync(string email, string password)
    {
        var user = await _authRepository.FindByEmailAsync(NormalizeEmail(email));

        if (user is null || !VerifyPassword(user, password))
            throw new UnauthorizedException("Неверный email или пароль");

        // Пользователи, созданные до перехода на хеширование, обновляются
        // при первом успешном входе.
        if (!LooksHashed(user.PasswordHash))
        {
            user.PasswordHash = _passwordHasher.HashPassword(user, password);
            await _authRepository.UpdateAsync(user);
        }

        return _serviceToken.GenerateToken(
            user.Email,
            user.Id,
            user.FirstName,
            user.LastName);
    }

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

        user.PasswordHash = _passwordHasher.HashPassword(user, request.password);

        await _authRepository.InsertAsync(user);
        return new DtoUserResponse(user);
    }

    private bool VerifyPassword(User user, string password)
    {
        if (!LooksHashed(user.PasswordHash))
            return user.PasswordHash == password;

        return _passwordHasher.VerifyHashedPassword(user, user.PasswordHash, password)
            != PasswordVerificationResult.Failed;
    }

    private static bool LooksHashed(string value) =>
        value.StartsWith("AQAAAA", StringComparison.Ordinal);

    private static string NormalizeEmail(string email) =>
        email.Trim().ToLowerInvariant();
}
