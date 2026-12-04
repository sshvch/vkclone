using Shared.Errors;
using user.DTOs;
using user.Models;
using user.Repositories;

namespace user.Services;

// Профили пользователей и всё, что с ними связано:
// друзья, заявки, аватарки.
public class UserService
{
    // Ограничения на длину полей и размер аватарки.
    private const int MaxNameLength = 50;
    private const int MaxStatusLength = 200;
    private const long MaxAvatarBytes = 2 * 1024 * 1024;

    // Какие расширения разрешено загружать как аватарку.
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

    // Создаёт профиль текущего пользователя, если его ещё нет.
    // Вызывается фильтром EnsureProfileFilter перед каждым экшеном.
    public async Task<DtoUser> EnsureProfileAsync(UserProfileClaims claims)
    {
        // Пробуем найти профиль по id из токена.
        var user = await _userRepository.FindUserById(claims.Id);

        // Профиля нет — создаём его из данных токена.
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

    // Возвращает профиль пользователя вместе с количеством друзей.
    public async Task<DtoUser> GetProfileAsync(string userId)
    {
        var user = await _userRepository.FindUserById(userId)
            ?? throw new NotFoundException("Пользователь не найден");

        return await ToDtoUserAsync(user);
    }

    // Страница пользователей для вкладки «Все пользователи»:
    // поиск, пагинация и признаки дружбы для кнопок на карточках.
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

    // Пользователи по конкретным id. Нужен ленте и комментариям,
    // чтобы не делать отдельный запрос на каждого автора (N+1).
    public async Task<List<DtoUserListItem>> GetByIdsAsync(
        string currentUserId,
        IReadOnlyCollection<string> ids)
    {
        var users = await _userRepository.FindByIdsAsync(ids);
        return await BuildUserListItemsAsync(currentUserId, users);
    }

    // Список друзей пользователя, отсортированный по имени.
    public async Task<List<DtoUserListItem>> GetFriendsAsync(string userId)
    {
        // Сначала берём id всех друзей.
        var friendIds = await _friendshipRepository.GetFriendIdsAsync(userId);
        if (friendIds.Count == 0) return new List<DtoUserListItem>();

        // Потом одним запросом достаём самих пользователей.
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

    // Публичный профиль другого пользователя: без email и телефона.
    public async Task<DtoPublicUser> GetPublicUserAsync(string currentUserId, string targetUserId)
    {
        var target = await _userRepository.FindUserById(targetUserId)
            ?? throw new NotFoundException("Пользователь не найден");

        // Проверяем, друзья ли мы с этим человеком.
        var friendship = await _friendshipRepository.FindBetweenAsync(currentUserId, targetUserId);
        var isFriend = friendship?.Status == FriendshipStatus.Accepted;
        var friendsCount = (int)await _friendshipRepository.CountAcceptedAsync(targetUserId);

        return new DtoPublicUser(target, friendsCount, isFriend);
    }

    // Удаляет дружбу между текущим пользователем и указанным.
    public Task RemoveFriendAsync(string userId, string friendId)
        => _friendshipRepository.DeleteBetweenAsync(userId, friendId);

    // Обновляет редактируемые поля профиля после проверок.
    public async Task<DtoUser> UpdateProfileAsync(string userId, DtoUpdateProfile request)
    {
        var firstName = request.FirstName.Trim();
        var lastName = request.LastName.Trim();

        // Имя и фамилия обязательны.
        if (string.IsNullOrEmpty(firstName) || string.IsNullOrEmpty(lastName))
            throw new ValidationException("Имя и фамилия обязательны");

        // Имя и фамилия не длиннее 50 символов.
        if (firstName.Length > MaxNameLength || lastName.Length > MaxNameLength)
            throw new ValidationException($"Имя и фамилия не длиннее {MaxNameLength} символов");

        // Статус не длиннее 200 символов.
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

    // Загружает аватарку: проверяет файл, сохраняет его
    // в wwwroot/avatars и записывает путь в профиль.
    public async Task<DtoUser> UpdateAvatarAsync(string userId, IFormFile file)
    {
        // 1. Проверяем файл и получаем расширение.
        var extension = ValidateAvatar(file);

        // 2. Находим пользователя в базе.
        var user = await _userRepository.FindUserById(userId)
            ?? throw new NotFoundException("Пользователь не найден");

        // 3. Сохраняем файл и получаем ссылку на него.
        user.AvatarUrl = await SaveAvatarAsync(userId, extension, file);

        // 4. Сохраняем ссылку в базе.
        await _userRepository.UpdateAsync(user);

        return await ToDtoUserAsync(user);
    }

    // Проверяет файл аватарки и возвращает его расширение.
    private static string ValidateAvatar(IFormFile file)
    {
        // Файл вообще не приложили или он пустой.
        if (file is null || file.Length == 0)
            throw new ValidationException("Файл не выбран");

        // Файл больше 2 МБ.
        if (file.Length > MaxAvatarBytes)
            throw new ValidationException("Аватар больше 2 МБ");

        // Берём расширение и приводим к нижнему регистру: .JPG → .jpg
        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!AvatarExtensions.Contains(extension))
            throw new ValidationException("Можно загрузить jpg, png, webp или gif");

        return extension;
    }

    // Сохраняет файл в wwwroot/avatars и возвращает URL для профиля.
    private async Task<string> SaveAvatarAsync(
        string userId,
        string extension,
        IFormFile file)
    {
        // Папка wwwroot/avatars, создаём её, если ещё нет.
        var folder = AvatarFolder();
        Directory.CreateDirectory(folder);

        // Старые файлы удаляем, чтобы не копились аватарки с разными расширениями.
        DeleteAvatarFiles(folder, userId);

        // Имя файла фиксировано по id пользователя — чужой путь подставить нельзя.
        var fileName = userId + extension;

        // Создаём файл и копируем в него загруженные данные.
        await using var stream = File.Create(Path.Combine(folder, fileName));
        await file.CopyToAsync(stream);

        return $"/avatars/{fileName}";
    }

    // Удаляет файл аватарки и очищает ссылку в профиле.
    public async Task<DtoUser> DeleteAvatarAsync(string userId)
    {
        var user = await _userRepository.FindUserById(userId)
            ?? throw new NotFoundException("Пользователь не найден");

        // Если папка существует — удаляем все файлы этого пользователя.
        var folder = AvatarFolder();
        if (Directory.Exists(folder)) DeleteAvatarFiles(folder, userId);

        // Очищаем ссылку в базе.
        user.AvatarUrl = null;
        await _userRepository.UpdateAsync(user);

        return await ToDtoUserAsync(user);
    }

    // Собирает DTO для списка пользователей: количество друзей
    // и признаки «друг» / «заявка отправлена».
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

    // Добавляет к профилю количество друзей.
    private async Task<DtoUser> ToDtoUserAsync(User user)
    {
        var friendsCount = (int)await _friendshipRepository.CountAcceptedAsync(user.Id);
        return new DtoUser(user, friendsCount);
    }

    // Возвращает путь к папке с аватарками: wwwroot/avatars.
    private string AvatarFolder()
    {
        var webRoot = _environment.WebRootPath
            ?? Path.Combine(_environment.ContentRootPath, "wwwroot");

        return Path.Combine(webRoot, "avatars");
    }

    // Удаляет все файлы пользователя независимо от расширения.
    private static void DeleteAvatarFiles(string folder, string userId)
    {
        foreach (var path in Directory.GetFiles(folder, userId + ".*"))
            File.Delete(path);
    }

    // Обрезает пробелы по краям; пустую строку превращает в null.
    private static string? Clean(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
