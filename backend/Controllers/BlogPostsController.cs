using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PortfolioApi.Dtos.BlogPosts;
using PortfolioApi.Security;
using PortfolioApi.Services;

namespace PortfolioApi.Controllers;

[ApiController]
[Route("api/blogposts")]
public class BlogPostsController : ControllerBase
{
    private readonly IBlogPostService _blogPostService;

    public BlogPostsController(IBlogPostService blogPostService)
    {
        _blogPostService = blogPostService;
    }

    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<ActionResult<BlogPostDto[]>> GetAll(CancellationToken cancellationToken)
    {
        return Ok(await _blogPostService.GetAllAsync(cancellationToken));
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<BlogPostDto>> GetById(int id, CancellationToken cancellationToken)
    {
        var blogPost = await _blogPostService.GetByIdAsync(id, cancellationToken);

        if (blogPost is null)
        {
            return Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Blog post not found.",
                detail: $"No blog post exists with id {id}.");
        }

        return Ok(blogPost);
    }

    [HttpPost]
    [Authorize(Policy = PortfolioRoles.CanEditPortfolio)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<BlogPostDto>> Create([FromBody] CreateBlogPostDto dto, CancellationToken cancellationToken)
    {
        var blogPost = await _blogPostService.CreateAsync(dto, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = blogPost.Id }, blogPost);
    }

    [HttpPut("{id:int}")]
    [Authorize(Policy = PortfolioRoles.CanEditPortfolio)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateBlogPostDto dto, CancellationToken cancellationToken)
    {
        var updated = await _blogPostService.UpdateAsync(id, dto, cancellationToken);

        if (!updated)
        {
            return Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Blog post not found.",
                detail: $"No blog post exists with id {id}.");
        }

        return NoContent();
    }

    [HttpDelete("{id:int}")]
    [Authorize(Policy = PortfolioRoles.CanEditPortfolio)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var deleted = await _blogPostService.DeleteAsync(id, cancellationToken);

        if (!deleted)
        {
            return Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Blog post not found.",
                detail: $"No blog post exists with id {id}.");
        }

        return NoContent();
    }
}
