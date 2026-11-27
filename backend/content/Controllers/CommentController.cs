using Content.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Security;

namespace Content.Controllers;

[ApiController]
[Authorize]
[Route("api/comments")]
public class CommentController : ControllerBase
{
    private readonly CommentService _commentService;

    public CommentController(CommentService commentService)
    {
        _commentService = commentService;
    }

    // Добавить комментарий
    [HttpPost]
    public async Task<IActionResult> AddComment([FromBody] AddCommentRequest request)
    {
        var comment = await _commentService.AddCommentAsync(
            request.PostId, User.GetUserId(), request.Text);
        return Ok(comment);
    }

    // Комментарии к посту
    [HttpGet("{postId}")]
    public async Task<IActionResult> GetComments(string postId)
    {
        var comments = await _commentService.GetCommentsAsync(postId);
        return Ok(comments);
    }

    // Удалить комментарий
    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteComment(string id)
    {
        await _commentService.DeleteCommentAsync(id, User.GetUserId());
        return NoContent();
    }
}

public class AddCommentRequest
{
    public string PostId { get; set; } = string.Empty;
    public string Text { get; set; } = string.Empty;
}
