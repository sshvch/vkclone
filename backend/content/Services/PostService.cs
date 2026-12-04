using Content.Models;
using Content.Repositories;
using Shared.Errors;

namespace Content.Services;

// Бизнес-логика постов: создание, лента, удаление и лайки.
public class PostService
{
    // Максимальная длина текста поста.
    private const int MaxTextLength = 5000;

    private readonly PostRepository _postRepository;
    private readonly CommentRepository _commentRepository;

    // Получаем репозитории постов и комментариев через DI.
    public PostService(PostRepository postRepository, CommentRepository commentRepository)
    {
        _postRepository = postRepository;
        _commentRepository = commentRepository;
    }

    // Создаёт пост после проверки текста.
    public async Task<Post> CreatePostAsync(string authorId, string text, string? imageUrl)
    {
        if (string.IsNullOrWhiteSpace(text))
            throw new ValidationException("Текст поста пустой");

        if (text.Length > MaxTextLength)
            throw new ValidationException($"Пост длиннее {MaxTextLength} символов");

        var post = new Post
        {
            AuthorId = authorId,
            Text = text.Trim(),
            // Пустую ссылку на картинку сохраняем как null.
            ImageUrl = string.IsNullOrWhiteSpace(imageUrl) ? null : imageUrl.Trim()
        };

        await _postRepository.InsertAsync(post);
        return post;
    }

    // Возвращает страницу ленты вместе с общим количеством постов.
    public async Task<(List<Post> Items, long Total)> GetFeedAsync(int page, int pageSize)
    {
        var posts = await _postRepository.GetFeedAsync(page, pageSize);
        var total = await _postRepository.CountAsync();
        return (posts, total);
    }

    // Удаляет пост, но только если его удаляет автор; комментарии чистим следом.
    public async Task DeletePostAsync(string postId, string userId)
    {
        var post = await _postRepository.FindByIdAsync(postId)
            ?? throw new NotFoundException("Пост не найден");

        // Проверка прав: чужой пост удалять нельзя.
        if (post.AuthorId != userId)
            throw new ForbiddenException("Это не ваш пост");

        await _postRepository.DeleteAsync(postId);
        // Удаляем комментарии, чтобы не оставлять «сирот».
        await _commentRepository.DeleteByPostIdAsync(postId);
    }

    // Ставит лайк, если пользователь ещё не лайкал этот пост.
    public async Task<Post> LikeAsync(string postId, string userId)
    {
        var post = await _postRepository.FindByIdAsync(postId)
            ?? throw new NotFoundException("Пост не найден");

        // Повторный лайк не добавляем, чтобы не было дублей.
        if (!post.Likes.Contains(userId))
        {
            post.Likes.Add(userId);
            post.LikesCount = post.Likes.Count;
            await _postRepository.ReplaceAsync(post);
        }

        return post;
    }

    // Убирает лайк пользователя, если он был.
    public async Task<Post> UnlikeAsync(string postId, string userId)
    {
        var post = await _postRepository.FindByIdAsync(postId)
            ?? throw new NotFoundException("Пост не найден");

        // Remove возвращает true, только если лайк действительно был.
        if (post.Likes.Remove(userId))
        {
            post.LikesCount = post.Likes.Count;
            await _postRepository.ReplaceAsync(post);
        }

        return post;
    }
}
