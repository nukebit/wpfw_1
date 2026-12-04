using Microsoft.EntityFrameworkCore;
using PortfolioApi.Data;
using PortfolioApi.Models;

namespace PortfolioApi.Repositories;

public class BlogPostRepository : IBlogPostRepository
{
    private readonly PortfolioDbContext _context;

    public BlogPostRepository(PortfolioDbContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyList<BlogPost>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await _context.BlogPosts.AsNoTracking().OrderBy(blogPost => blogPost.Id).ToListAsync(cancellationToken);
    }

    public async Task<BlogPost?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        return await _context.BlogPosts.AsNoTracking().FirstOrDefaultAsync(blogPost => blogPost.Id == id, cancellationToken);
    }

    public async Task CreateAsync(BlogPost blogPost, CancellationToken cancellationToken = default)
    {
        _context.BlogPosts.Add(blogPost);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(BlogPost blogPost, CancellationToken cancellationToken = default)
    {
        _context.BlogPosts.Update(blogPost);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(BlogPost blogPost, CancellationToken cancellationToken = default)
    {
        _context.BlogPosts.Remove(blogPost);
        await _context.SaveChangesAsync(cancellationToken);
    }
}
