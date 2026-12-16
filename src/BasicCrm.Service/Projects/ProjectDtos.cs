using BasicCrm.Service.CustomFields;
using BasicCrm.Service.Stages;

namespace BasicCrm.Service.Projects;

public record ProjectSummaryDto(int Id, string Name, string Color, bool IsArchived, int ContactCount, DateTime CreatedAt);

public record ProjectDetailDto(
    int Id,
    string Name,
    string Color,
    bool IsArchived,
    int ContactCount,
    DateTime CreatedAt,
    IReadOnlyList<StageDto> Stages,
    IReadOnlyList<CustomFieldDto> CustomFields);

public record CreateProjectRequest(string Name, string Color);

public record UpdateProjectRequest(string Name, string Color);
