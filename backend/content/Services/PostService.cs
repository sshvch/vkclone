using Content.Models;
using Content.Repositories;
using Shared.Errors;

namespace Content.Services;

public class PostService
{
    private const int MaxTextLength = 5000;

    private readonly PostRepository _postRepository;
    private readonly CommentRepository _commentRepository;

    public PostService(PostRepository postRepository, CommentRepository commentRepository)
    {
        _postRepository = postRepository;
        _commentRepository = commentRepository;
    }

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
            ImageUrl = string.IsNullOrWhiteSpace(imageUrl) ? null : imageUrl.Trim()
        };

        await _postRepository.InsertAsync(post);
        return post;
    }

    public async Task<(List<Post> Items, long Total)> GetFeedAsync(int page, int pageSize)
    {
        var posts = await _postRepository.GetFeedAsync(page, pageSize);
        var total = await _postRepository.CountAsync();
        return (posts, total);
    }

    public async Task DeletePostAsync(string postId, string userId)
    {
        var post = await _postRepository.FindByIdAsync(postId)
            ?? throw new NotFoundException("Пост не найден");

        if (post.AuthorId != userId)
            throw new ForbiddenException("Это не ваш пост");

        await _postRepository.DeleteAsync(postId);
        await _commentRepository.DeleteByPostIdAsync(postId);
    }

    public async Task<Post> LikeAsync(string postId, string userId)
    {
        var post = await _postRepository.FindByIdAsync(postId)
            ?? throw new NotFoundException("Пост не найден");

        if (!post.Likes.Contains(userId))
        {
            post.Likes.Add(userId);
            post.LikesCount = post.Likes.Count;
            await _postRepository.ReplaceAsync(post);
        }

        return post;
    }

    public async Task<Post> UnlikeAsync(string postId, string userId)
    {
        var post = await _postRepository.FindByIdAsync(postId)
            ?? throw new NotFoundException("Пост не найден");

        if (post.Likes.Remove(userId))
        {
            post.LikesCount = post.Likes.Count;
            await _postRepository.ReplaceAsync(post);
        }

        return post;
    }
}
