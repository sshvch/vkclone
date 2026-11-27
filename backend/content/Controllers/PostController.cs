using Content.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Security;

namespace Content.Controllers;

[ApiController]
[Authorize]
[Route("api/posts")]
public class PostController : ControllerBase
{
    private readonly PostService _postService;

    public PostController(PostService postService)
    {
        _postService = postService;
    }

    // Создать пост
    [HttpPost]
    public async Task<IActionResult> CreatePost([FromBody] CreatePostRequest request)
    {
        var post = await _postService.CreatePostAsync(
            User.GetUserId(), request.Text, request.ImageUrl);
        return Ok(post);
    }

    // Лента постов
    [HttpGet("feed")]
    public async Task<IActionResult> GetFeed(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 50);

        var (items, total) = await _postService.GetFeedAsync(page, pageSize);
        return Ok(new { items, total, page, pageSize });
    }

    // Удалить пост
    [HttpDelete("{id}")]
    public async Task<IActionResult> DeletePost(string id)
    {
        await _postService.DeletePostAsync(id, User.GetUserId());
        return NoContent();
    }

    // Поставить лайк
    [HttpPost("{id}/like")]
    public async Task<IActionResult> Like(string id)
    {
        var post = await _postService.LikeAsync(id, User.GetUserId());
        return Ok(post);
    }

    // Убрать лайк
    [HttpDelete("{id}/like")]
    public async Task<IActionResult> Unlike(string id)
    {
        var post = await _postService.UnlikeAsync(id, User.GetUserId());
        return Ok(post);
    }
}

public class CreatePostRequest
{
    public string Text { get; set; } = string.Empty;
    public string? ImageUrl { get; set; }
}
