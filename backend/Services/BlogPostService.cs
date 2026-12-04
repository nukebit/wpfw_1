using PortfolioApi.Dtos.BlogPosts;
using PortfolioApi.Models;
using PortfolioApi.Repositories;

namespace PortfolioApi.Services;

public class BlogPostService : IBlogPostService
{
    private readonly IBlogPostRepository _blogPostRepository;

    public BlogPostService(IBlogPostRepository blogPostRepository)
    {
        _blogPostRepository = blogPostRepository;
    }

    public async Task<BlogPostDto[]> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var items = await _blogPostRepository.GetAllAsync(cancellationToken);
        return items.Select(ToDto).ToArray();
    }

    public async Task<BlogPostDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        if (id <= 0)
        {
            return null;
        }

        var blogPost = await _blogPostRepository.GetByIdAsync(id, cancellationToken);

        if (blogPost is null)
        {
            return null;
        }

        return ToDto(blogPost);
    }

    public async Task<BlogPostDto> CreateAsync(CreateBlogPostDto dto, CancellationToken cancellationToken = default)
    {
        var publishedOn = dto.PublishedOn
            ?? throw new ArgumentException("Publication date is required.", nameof(dto));

        var blogPost = new BlogPost
        {
            Title = dto.Title.Trim(),
            Category = dto.Category.Trim(),
            Content = dto.Content.Trim(),
            PublishedOn = publishedOn
        };

        await _blogPostRepository.CreateAsync(blogPost, cancellationToken);
        return ToDto(blogPost);
    }

    public async Task<bool> UpdateAsync(int id, UpdateBlogPostDto dto, CancellationToken cancellationToken = default)
    {
        if (id <= 0)
        {
            return false;
        }

        var blogPost = await _blogPostRepository.GetByIdAsync(id, cancellationToken);

        if (blogPost is null)
        {
            return false;
        }

        var publishedOn = dto.PublishedOn
            ?? throw new ArgumentException("Publication date is required.", nameof(dto));

        blogPost.Title = dto.Title.Trim();
        blogPost.Category = dto.Category.Trim();
        blogPost.Content = dto.Content.Trim();
        blogPost.PublishedOn = publishedOn;

        await _blogPostRepository.UpdateAsync(blogPost, cancellationToken);
        return true;
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        if (id <= 0)
        {
            return false;
        }

        var blogPost = await _blogPostRepository.GetByIdAsync(id, cancellationToken);

        if (blogPost is null)
        {
            return false;
        }

        await _blogPostRepository.DeleteAsync(blogPost, cancellationToken);
        return true;
    }

    private static BlogPostDto ToDto(BlogPost blogPost)
    {
        return new BlogPostDto
        {
            Id = blogPost.Id,
            Title = blogPost.Title,
            Category = blogPost.Category,
            Content = blogPost.Content,
            PublishedOn = blogPost.PublishedOn
        };
    }
}
