using PortfolioApi.Dtos.Projects;
using PortfolioApi.Models;
using PortfolioApi.Repositories;

namespace PortfolioApi.Services;

public class ProjectService : IProjectService
{
    private readonly IProjectRepository _projectRepository;

    public ProjectService(IProjectRepository projectRepository)
    {
        _projectRepository = projectRepository;
    }

    public async Task<ProjectDto[]> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var items = await _projectRepository.GetAllAsync(cancellationToken);
        return items.Select(ToDto).ToArray();
    }

    public async Task<ProjectDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        if (id <= 0)
        {
            return null;
        }

        var project = await _projectRepository.GetByIdAsync(id, cancellationToken);

        if (project is null)
        {
            return null;
        }

        return ToDto(project);
    }

    public async Task<ProjectDto> CreateAsync(CreateProjectDto dto, CancellationToken cancellationToken = default)
    {
        var project = new Project
        {
            Title = dto.Title.Trim(),
            Type = dto.Type.Trim(),
            Description = dto.Description.Trim()
        };

        await _projectRepository.CreateAsync(project, cancellationToken);
        return ToDto(project);
    }

    public async Task<bool> UpdateAsync(int id, UpdateProjectDto dto, CancellationToken cancellationToken = default)
    {
        if (id <= 0)
        {
            return false;
        }

        var project = await _projectRepository.GetByIdAsync(id, cancellationToken);

        if (project is null)
        {
            return false;
        }

        project.Title = dto.Title.Trim();
        project.Type = dto.Type.Trim();
        project.Description = dto.Description.Trim();

        await _projectRepository.UpdateAsync(project, cancellationToken);
        return true;
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        if (id <= 0)
        {
            return false;
        }

        var project = await _projectRepository.GetByIdAsync(id, cancellationToken);

        if (project is null)
        {
            return false;
        }

        await _projectRepository.DeleteAsync(project, cancellationToken);
        return true;
    }

    private static ProjectDto ToDto(Project project)
    {
        return new ProjectDto
        {
            Id = project.Id,
            Title = project.Title,
            Type = project.Type,
            Description = project.Description,
            ImageFileName = project.ImageFileName
        };
    }
}
