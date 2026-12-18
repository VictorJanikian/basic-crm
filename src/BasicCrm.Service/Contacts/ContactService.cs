using System.Net.Mail;
using System.Text.RegularExpressions;
using BasicCrm.Entities;
using BasicCrm.Service.Abstractions;
using BasicCrm.Service.Common;
using BasicCrm.Service.CustomFields;
using Microsoft.EntityFrameworkCore;

namespace BasicCrm.Service.Contacts;

public partial class ContactService(ICrmDbContext db, IClock clock)
{
    public async Task<IReadOnlyList<ContactDto>> ListAsync(int projectId, CancellationToken cancellationToken = default)
    {
        await EnsureProjectExistsAsync(projectId, cancellationToken);
        var contacts = await db.Contacts
            .Where(c => c.ProjectId == projectId)
            .OrderByDescending(c => c.CreatedAt)
            .ThenByDescending(c => c.Id)
            .ToListAsync(cancellationToken);
        return contacts.Select(ContactDto.From).ToList();
    }

    public async Task<ContactDto> GetAsync(int projectId, int contactId, CancellationToken cancellationToken = default) =>
        ContactDto.From(await FindAsync(projectId, contactId, cancellationToken));

    public async Task<ContactDto> CreateAsync(int projectId, CreateContactRequest request, CancellationToken cancellationToken = default)
    {
        await EnsureProjectExistsAsync(projectId, cancellationToken);
        var stages = await LoadStagesAsync(projectId, cancellationToken);
        var stage = request.StageId is { } stageId
            ? stages.SingleOrDefault(s => s.Id == stageId) ?? throw new BusinessRuleException("A etapa informada não pertence a este projeto.")
            : stages.Where(s => !s.IsExit).OrderBy(s => s.Order).First();

        var now = clock.UtcNow;
        var contact = new Contact
        {
            ProjectId = projectId,
            StageId = stage.Id,
            Name = "",
            CreatedAt = now,
            UpdatedAt = now,
            StageChangedAt = now,
        };
        await ApplyInputAsync(contact, request.ToInput(), cancellationToken);

        contact.StageTransitions.Add(new StageTransition { ToStageId = stage.Id, ToStageName = stage.Name, At = now });
        db.Contacts.Add(contact);
        await db.SaveChangesAsync(cancellationToken);

        return ContactDto.From(contact);
    }

    public async Task<ContactDto> UpdateAsync(int projectId, int contactId, ContactInput input, CancellationToken cancellationToken = default)
    {
        var contact = await FindAsync(projectId, contactId, cancellationToken);
        await ApplyInputAsync(contact, input, cancellationToken);
        contact.UpdatedAt = clock.UtcNow;

        await db.SaveChangesAsync(cancellationToken);
        return ContactDto.From(contact);
    }

    public async Task DeleteAsync(int projectId, int contactId, CancellationToken cancellationToken = default)
    {
        var contact = await FindAsync(projectId, contactId, cancellationToken);
        db.Contacts.Remove(contact);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<ContactDto> MoveToStageAsync(int projectId, int contactId, MoveContactStageRequest request, CancellationToken cancellationToken = default)
    {
        var contact = await FindAsync(projectId, contactId, cancellationToken);
        if (contact.StageId == request.StageId)
            return ContactDto.From(contact);

        var stages = await LoadStagesAsync(projectId, cancellationToken);
        var target = stages.SingleOrDefault(s => s.Id == request.StageId)
            ?? throw new BusinessRuleException("A etapa informada não pertence a este projeto.");
        var current = stages.Single(s => s.Id == contact.StageId);

        var now = clock.UtcNow;
        db.StageTransitions.Add(new StageTransition
        {
            ContactId = contact.Id,
            FromStageId = current.Id,
            FromStageName = current.Name,
            ToStageId = target.Id,
            ToStageName = target.Name,
            At = now,
        });
        contact.StageId = target.Id;
        contact.StageChangedAt = now;
        contact.UpdatedAt = now;

        await db.SaveChangesAsync(cancellationToken);
        return ContactDto.From(contact);
    }

    public async Task<ContactDto> AdvanceAsync(int projectId, int contactId, CancellationToken cancellationToken = default)
    {
        var contact = await FindAsync(projectId, contactId, cancellationToken);
        var stages = await LoadStagesAsync(projectId, cancellationToken);
        var next = NextStage(stages, contact.StageId)
            ?? throw new BusinessRuleException("Este contato já está na última etapa do funil.");

        return await MoveToStageAsync(projectId, contactId, new MoveContactStageRequest(next.Id), cancellationToken);
    }

    /// <summary>
    /// A próxima etapa é a normal seguinte na ordem. Contatos em etapas de saída
    /// ou na última etapa normal não têm próxima.
    /// </summary>
    public static PipelineStage? NextStage(IReadOnlyList<PipelineStage> stages, int currentStageId)
    {
        var current = stages.Single(s => s.Id == currentStageId);
        if (current.IsExit)
            return null;

        return stages
            .Where(s => !s.IsExit && s.Order > current.Order)
            .OrderBy(s => s.Order)
            .FirstOrDefault();
    }

    private async Task ApplyInputAsync(Contact contact, ContactInput input, CancellationToken cancellationToken)
    {
        var definitions = await db.CustomFieldDefinitions
            .Where(f => f.ProjectId == contact.ProjectId)
            .OrderBy(f => f.Order)
            .ToListAsync(cancellationToken);

        contact.Name = RequiredText.Normalize(input.Name, "Nome", 160);
        contact.Company = OptionalText(input.Company, "Empresa", 160);
        contact.Phone = OptionalText(input.Phone, "Telefone", 40);
        contact.Email = NormalizeEmail(input.Email);
        contact.Instagram = NormalizeInstagram(input.Instagram);
        contact.Source = OptionalText(input.Source, "Origem", 120);
        contact.Notes = OptionalText(input.Notes, "Observações", 4000);
        contact.CustomFields = CustomFieldValues.Normalize(input.CustomFields, definitions);
    }

    private async Task<Contact> FindAsync(int projectId, int contactId, CancellationToken cancellationToken) =>
        await db.Contacts.SingleOrDefaultAsync(c => c.Id == contactId && c.ProjectId == projectId, cancellationToken)
        ?? throw new NotFoundException("Contato não encontrado.");

    private async Task EnsureProjectExistsAsync(int projectId, CancellationToken cancellationToken)
    {
        if (!await db.Projects.AnyAsync(p => p.Id == projectId, cancellationToken))
            throw new NotFoundException("Projeto não encontrado.");
    }

    private Task<List<PipelineStage>> LoadStagesAsync(int projectId, CancellationToken cancellationToken) =>
        db.PipelineStages.Where(s => s.ProjectId == projectId).OrderBy(s => s.Order).ToListAsync(cancellationToken);

    private static string? OptionalText(string? value, string fieldLabel, int maxLength)
    {
        var trimmed = value?.Trim();
        if (string.IsNullOrEmpty(trimmed))
            return null;
        if (trimmed.Length > maxLength)
            throw new BusinessRuleException($"{fieldLabel} deve ter no máximo {maxLength} caracteres.");
        return trimmed;
    }

    private static string? NormalizeEmail(string? value)
    {
        var email = OptionalText(value, "E-mail", 200);
        if (email is null)
            return null;
        if (!MailAddress.TryCreate(email, out var address) || address.Address != email || !address.Host.Contains('.'))
            throw new BusinessRuleException($"E-mail inválido: \"{email}\".");
        return email.ToLowerInvariant();
    }

    private static string? NormalizeInstagram(string? value)
    {
        var handle = OptionalText(value, "Instagram", 100);
        if (handle is null)
            return null;

        var profileLink = InstagramProfileLink().Match(handle);
        if (profileLink.Success)
            handle = profileLink.Groups["handle"].Value;

        handle = handle.TrimStart('@');
        return handle.Length == 0 ? null : handle;
    }

    [GeneratedRegex(@"instagram\.com/(?<handle>[^/?#\s]+)", RegexOptions.IgnoreCase)]
    private static partial Regex InstagramProfileLink();
}
