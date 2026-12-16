using BasicCrm.Entities;
using BasicCrm.Service.Abstractions;
using BasicCrm.Service.Common;
using BasicCrm.Service.CustomFields;
using BasicCrm.Service.Stages;
using Microsoft.EntityFrameworkCore;

namespace BasicCrm.Service.Projects;

public class ProjectService(ICrmDbContext db, IClock clock)
{
    public const int NameMaxLength = 120;

    public async Task<IReadOnlyList<ProjectSummaryDto>> ListAsync(bool includeArchived, CancellationToken cancellationToken = default)
    {
        return await db.Projects
            .Where(p => includeArchived || p.ArchivedAt == null)
            .OrderBy(p => p.Name)
            .Select(p => new ProjectSummaryDto(p.Id, p.Name, p.Color, p.ArchivedAt != null, p.Contacts.Count, p.CreatedAt))
            .ToListAsync(cancellationToken);
    }

    public async Task<ProjectDetailDto> GetAsync(int projectId, CancellationToken cancellationToken = default)
    {
        var project = await db.Projects
            .Where(p => p.Id == projectId)
            .Select(p => new
            {
                p.Id,
                p.Name,
                p.Color,
                p.ArchivedAt,
                p.CreatedAt,
                ContactCount = p.Contacts.Count,
                Stages = p.Stages
                    .OrderBy(s => s.Order)
                    .Select(s => new StageDto(
                        s.Id, s.Name, s.Order, s.Color, s.PromptInteraction, s.IsExit,
                        db.Contacts.Count(c => c.StageId == s.Id)))
                    .ToList(),
                CustomFields = p.CustomFields.OrderBy(f => f.Order).ToList(),
            })
            .SingleOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException("Projeto não encontrado.");

        return new ProjectDetailDto(
            project.Id, project.Name, project.Color, project.ArchivedAt != null,
            project.ContactCount, project.CreatedAt, project.Stages,
            project.CustomFields.Select(CustomFieldDto.From).ToList());
    }

    public async Task<ProjectDetailDto> CreateAsync(CreateProjectRequest request, CancellationToken cancellationToken = default)
    {
        var name = RequiredText.Normalize(request.Name, "Nome do projeto", NameMaxLength);
        await EnsureUniqueNameAsync(name, ignoredProjectId: null, cancellationToken);

        var project = new Project
        {
            Name = name,
            Color = HexColor.Normalize(request.Color),
            CreatedAt = clock.UtcNow,
            Stages = DefaultPipeline.Create(),
        };

        db.Projects.Add(project);
        await db.SaveChangesAsync(cancellationToken);

        return await GetAsync(project.Id, cancellationToken);
    }

    public async Task<ProjectDetailDto> UpdateAsync(int projectId, UpdateProjectRequest request, CancellationToken cancellationToken = default)
    {
        var project = await FindAsync(projectId, cancellationToken);
        var name = RequiredText.Normalize(request.Name, "Nome do projeto", NameMaxLength);
        await EnsureUniqueNameAsync(name, ignoredProjectId: projectId, cancellationToken);

        project.Name = name;
        project.Color = HexColor.Normalize(request.Color);
        await db.SaveChangesAsync(cancellationToken);

        return await GetAsync(projectId, cancellationToken);
    }

    public async Task ArchiveAsync(int projectId, CancellationToken cancellationToken = default)
    {
        var project = await FindAsync(projectId, cancellationToken);
        project.ArchivedAt ??= clock.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task UnarchiveAsync(int projectId, CancellationToken cancellationToken = default)
    {
        var project = await FindAsync(projectId, cancellationToken);
        project.ArchivedAt = null;
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(int projectId, CancellationToken cancellationToken = default)
    {
        var project = await FindAsync(projectId, cancellationToken);
        db.Projects.Remove(project);
        await db.SaveChangesAsync(cancellationToken);
    }

    private async Task<Project> FindAsync(int projectId, CancellationToken cancellationToken) =>
        await db.Projects.SingleOrDefaultAsync(p => p.Id == projectId, cancellationToken)
        ?? throw new NotFoundException("Projeto não encontrado.");

    private async Task EnsureUniqueNameAsync(string name, int? ignoredProjectId, CancellationToken cancellationToken)
    {
        var otherNames = await db.Projects
            .Where(p => p.Id != ignoredProjectId)
            .Select(p => p.Name)
            .ToListAsync(cancellationToken);
        var exists = otherNames.Any(existing => string.Equals(existing, name, StringComparison.CurrentCultureIgnoreCase));

        if (exists)
            throw new BusinessRuleException($"Já existe um projeto chamado \"{name}\".");
    }
}
