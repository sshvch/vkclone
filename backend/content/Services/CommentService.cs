using Content.Models;
using Content.Repositories;
using Shared.Errors;

namespace Content.Services;

public class CommentService
{
    private const int MaxTextLength = 2000;

    private readonly CommentRepository _commentRepository;

    public CommentService(CommentRepository commentRepository)
    {
        _commentRepository = commentRepository;
    }

    public async Task<Comment> AddCommentAsync(string postId, string authorId, string text)
    {
        if (string.IsNullOrWhiteSpace(postId))
            throw new ValidationException("Не указан пост");

        if (string.IsNullOrWhiteSpace(text))
            throw new ValidationException("Текст комментария пустой");

        if (text.Length > MaxTextLength)
            throw new ValidationException($"Комментарий длиннее {MaxTextLength} символов");

        var comment = new Comment
        {
            PostId = postId,
            AuthorId = authorId,
            Text = text.Trim()
        };

        await _commentRepository.InsertAsync(comment);
        return comment;
    }

    public async Task<List<Comment>> GetCommentsAsync(string postId)
    {
        return await _commentRepository.GetByPostIdAsync(postId);
    }

    public async Task DeleteCommentAsync(string commentId, string userId)
    {
        var comment = await _commentRepository.FindByIdAsync(commentId)
            ?? throw new NotFoundException("Комментарий не найден");

        if (comment.AuthorId != userId)
            throw new ForbiddenException("Это не ваш комментарий");

        await _commentRepository.DeleteAsync(commentId);
    }
}
