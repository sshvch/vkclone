using Shared.Errors;
using user.DTOs;
using user.Models;
using user.Repositories;

namespace user.Services;

/// <summary>
/// Профили пользователей и социальные связи: друзья, заявки, аватарки.
/// </summary>
public class UserService
{
    private const int MaxNameLength = 50;
    private const int MaxStatusLength = 200;
    private const long MaxAvatarBytes = 2 * 1024 * 1024;

    private static readonly string[] AvatarExtensions = { ".jpg", ".jpeg", ".png", ".webp", ".gif" };

    private readonly UserRepository _userRepository;
    private readonly FriendshipRepository _friendshipRepository;
    private readonly IWebHostEnvironment _environment;

    public UserService(
        UserRepository userRepository,
        FriendshipRepository friendshipRepository,
        IWebHostEnvironment environment)
    {
        _userRepository = userRepository;
        _friendshipRepository = friendshipRepository;
        _environment = environment;
    }

    /// <summary>
    /// Создаёт профиль текущего пользователя, если его ещё нет.
    /// Вызывается фильтром EnsureProfileFilter до выполнения любого экшена.
    /// </summary>
    public async Task<DtoUser> EnsureProfileAsync(UserProfileClaims claims)
    {
        var user = await _userRepository.FindUserById(claims.Id);

        if (user is null)
        {
            var newUser = new User
            {
                Id = claims.Id,
                Email = claims.Email,
                FirstName = claims.FirstName,
                LastName = claims.LastName,
                CreatedAt = DateTime.UtcNow
            };

            await _userRepository.CreateIfNotExistsAsync(newUser);

            // Параллельный запрос мог создать профиль раньше нас,
            // поэтому перечитываем актуальную запись.
            user = await _userRepository.FindUserById(claims.Id);
        }

        if (user is null)
            throw new NotFoundException("Пользователь не найден");

        return await ToDtoUserAsync(user);
    }

    /// <summary>
    /// Возвращает профиль пользователя вместе с количеством друзей.
    /// </summary>
    public async Task<DtoUser> GetProfileAsync(string userId)
    {
        var user = await _userRepository.FindUserById(userId)
            ?? throw new NotFoundException("Пользователь не найден");

        return await ToDtoUserAsync(user);
    }

    /// <summary>
    /// Страница пользователей для вкладки «Все пользователи»:
    /// поиск, пагинация и признаки дружбы для кнопок на карточках.
    /// </summary>
    public async Task<(List<DtoUserListItem> Items, long Total)> GetUsersAsync(
        string currentUserId,
        int page,
        int pageSize,
        string? search)
    {
        // Одна страница пользователей.
        var users = await _userRepository.GetUsersAsync(currentUserId, page, pageSize, search);

        // Общее количество нужно фронту для «Страница X из Y».
        var total = await _userRepository.CountUsersAsync(currentUserId, search);

        var items = await BuildUserListItemsAsync(currentUserId, users);
        return (items, total);
    }

    /// <summary>
    /// Пользователи по конкретным id. Нужен ленте и комментариям,
    /// чтобы не делать отдельный запрос на каждого автора (N+1).
    /// </summary>
    public async Task<List<DtoUserListItem>> GetByIdsAsync(
        string currentUserId,
        IReadOnlyCollection<string> ids)
    {
        var users = await _userRepository.FindByIdsAsync(ids);
        return await BuildUserListItemsAsync(currentUserId, users);
    }

    /// <summary>
    /// Список друзей пользователя, отсортированный по имени.
    /// </summary>
    public async Task<List<DtoUserListItem>> GetFriendsAsync(string userId)
    {
        var friendIds = await _friendshipRepository.GetFriendIdsAsync(userId);
        if (friendIds.Count == 0) return new List<DtoUserListItem>();

        var friends = await _userRepository.FindByIdsAsync(friendIds);
        var counts = await _friendshipRepository.CountAcceptedForUsersAsync(friends.Select(f => f.Id));

        return friends
            .OrderBy(f => f.FirstName)
            .ThenBy(f => f.LastName)
            .Select(f => new DtoUserListItem(
                f,
                counts.GetValueOrDefault(f.Id),
                isFriend: true,          // это и есть список друзей
                hasOutgoingRequest: false))
            .ToList();
    }

    /// <summary>
    /// Публичный профиль другого пользователя: без email и телефона.
    /// </summary>
    public async Task<DtoPublicUser> GetPublicUserAsync(string currentUserId, string targetUserId)
    {
        var target = await _userRepository.FindUserById(targetUserId)
            ?? throw new NotFoundException("Пользователь не найден");

        var friendship = await _friendshipRepository.FindBetweenAsync(currentUserId, targetUserId);
        var isFriend = friendship?.Status == FriendshipStatus.Accepted;
        var friendsCount = (int)await _friendshipRepository.CountAcceptedAsync(targetUserId);

        return new DtoPublicUser(target, friendsCount, isFriend);
    }

    /// <summary>
    /// Удаляет дружбу между текущим пользователем и указанным.
    /// </summary>
    public Task RemoveFriendAsync(string userId, string friendId)
        => _friendshipRepository.DeleteBetweenAsync(userId, friendId);

    /// <summary>
    /// Обновляет редактируемые поля профиля после валидации.
    /// </summary>
    public async Task<DtoUser> UpdateProfileAsync(string userId, DtoUpdateProfile request)
    {
        var firstName = request.FirstName.Trim();
        var lastName = request.LastName.Trim();

        if (string.IsNullOrEmpty(firstName) || string.IsNullOrEmpty(lastName))
            throw new ValidationException("Имя и фамилия обязательны");

        if (firstName.Length > MaxNameLength || lastName.Length > MaxNameLength)
            throw new ValidationException($"Имя и фамилия не длиннее {MaxNameLength} символов");

        if (request.Status?.Trim().Length > MaxStatusLength)
            throw new ValidationException($"Статус не длиннее {MaxStatusLength} символов");

        var user = await _userRepository.FindUserById(userId)
            ?? throw new NotFoundException("Пользователь не найден");

        user.FirstName = firstName;
        user.LastName = lastName;
        user.City = Clean(request.City);
        user.Phone = Clean(request.Phone);
        user.Status = Clean(request.Status);

        await _userRepository.UpdateAsync(user);
        return await ToDtoUserAsync(user);
    }

    /// <summary>
    /// Сохраняет аватар в wwwroot/avatars и обновляет ссылку в профиле.
    /// </summary>
    public async Task<DtoUser> UpdateAvatarAsync(string userId, IFormFile file)
    {
        var extension = ValidateAvatar(file);

        var user = await _userRepository.FindUserById(userId)
            ?? throw new NotFoundException("Пользователь не найден");

        user.AvatarUrl = await SaveAvatarAsync(userId, extension, file);
        await _userRepository.UpdateAsync(user);

        return await ToDtoUserAsync(user);
    }

    /// <summary>
    /// Проверяет файл и возвращает его расширение.
    /// </summary>
    private static string ValidateAvatar(IFormFile file)
    {
        if (file is null || file.Length == 0)
            throw new ValidationException("Файл не выбран");

        if (file.Length > MaxAvatarBytes)
            throw new ValidationException("Аватар больше 2 МБ");

        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!AvatarExtensions.Contains(extension))
            throw new ValidationException("Можно загрузить jpg, png, webp или gif");

        return extension;
    }

    /// <summary>
    /// Сохраняет файл в wwwroot/avatars и возвращает URL для профиля.
    /// </summary>
    private async Task<string> SaveAvatarAsync(
        string userId,
        string extension,
        IFormFile file)
    {
        var folder = AvatarFolder();
        Directory.CreateDirectory(folder);

        // Старые файлы удаляем, чтобы не копились аватарки с разными расширениями.
        DeleteAvatarFiles(folder, userId);

        // Имя файла фиксировано по id пользователя.
        var fileName = userId + extension;

        await using var stream = File.Create(Path.Combine(folder, fileName));
        await file.CopyToAsync(stream);

        return $"/avatars/{fileName}";
    }

    /// <summary>
    /// Удаляет файл аватара и очищает ссылку в профиле.
    /// </summary>
    public async Task<DtoUser> DeleteAvatarAsync(string userId)
    {
        var user = await _userRepository.FindUserById(userId)
            ?? throw new NotFoundException("Пользователь не найден");

        var folder = AvatarFolder();
        if (Directory.Exists(folder)) DeleteAvatarFiles(folder, userId);

        user.AvatarUrl = null;
        await _userRepository.UpdateAsync(user);

        return await ToDtoUserAsync(user);
    }

    /// <summary>
    /// Собирает DTO для списка пользователей: количество друзей
    /// и признаки «друг» / «заявка отправлена».
    /// </summary>
    private async Task<List<DtoUserListItem>> BuildUserListItemsAsync(
        string currentUserId,
        IEnumerable<User> users)
    {
        var userList = users.ToList();
        if (userList.Count == 0) return new List<DtoUserListItem>();

        // id друзей и тех, кому отправлена заявка, — для кнопок на карточке.
        var friendIds = (await _friendshipRepository.GetFriendIdsAsync(currentUserId)).ToHashSet();
        var outgoingIds = (await _friendshipRepository.GetOutgoingPendingIdsAsync(currentUserId))
            .ToHashSet();

        // Считаем друзей только для пользователей текущей страницы.
        var counts = await _friendshipRepository.CountAcceptedForUsersAsync(
            userList.Select(u => u.Id));

        return userList
            .Select(u => new DtoUserListItem(
                u,
                counts.GetValueOrDefault(u.Id),
                friendIds.Contains(u.Id),
                outgoingIds.Contains(u.Id)))
            .ToList();
    }

    /// <summary>
    /// Добавляет к профилю количество друзей.
    /// </summary>
    private async Task<DtoUser> ToDtoUserAsync(User user)
    {
        var friendsCount = (int)await _friendshipRepository.CountAcceptedAsync(user.Id);
        return new DtoUser(user, friendsCount);
    }

    /// <summary>
    /// Папка с аватарами: wwwroot/avatars.
    /// </summary>
    private string AvatarFolder()
    {
        var webRoot = _environment.WebRootPath
            ?? Path.Combine(_environment.ContentRootPath, "wwwroot");

        return Path.Combine(webRoot, "avatars");
    }

    /// <summary>
    /// Удаляет все файлы пользователя независимо от расширения.
    /// </summary>
    private static void DeleteAvatarFiles(string folder, string userId)
    {
        foreach (var path in Directory.GetFiles(folder, userId + ".*"))
            File.Delete(path);
    }

    /// <summary>
    /// Обрезает пробелы; пустую строку превращает в null.
    /// </summary>
    private static string? Clean(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
