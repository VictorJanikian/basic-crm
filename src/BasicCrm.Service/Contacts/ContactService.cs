using System.Net.Mail;
using System.Text.Json;
using System.Text.RegularExpressions;
using BasicCrm.Entities;
using BasicCrm.Service.Abstractions;
using BasicCrm.Service.Common;
using BasicCrm.Service.CustomFields;
using BasicCrm.Service.Interactions;
using Microsoft.EntityFrameworkCore;

namespace BasicCrm.Service.Contacts;

public partial class ContactService(ICrmDbContext db, IClock clock)
{
    private const int MaxSearchResults = 100;
    private const int MinPhoneDigits = 4;

    public async Task<IReadOnlyList<ContactDto>> ListAsync(int projectId, CancellationToken cancellationToken = default)
    {
        await EnsureProjectExistsAsync(projectId, cancellationToken);
        var contacts = await db.Contacts
            .Where(c => c.ProjectId == projectId)
            .OrderByDescending(c => c.CreatedAt)
            .ThenByDescending(c => c.Id)
            .ToListAsync(cancellationToken);
        var interactionCounts = await db.Interactions
            .Where(i => i.Contact!.ProjectId == projectId)
            .GroupBy(i => i.ContactId)
            .Select(group => new { ContactId = group.Key, Count = group.Count() })
            .ToDictionaryAsync(group => group.ContactId, group => group.Count, cancellationToken);
        return contacts.Select(c => ContactDto.From(c, interactionCounts.GetValueOrDefault(c.Id))).ToList();
    }

    public async Task<ContactDto> GetAsync(int projectId, int contactId, CancellationToken cancellationToken = default) =>
        await ToDtoAsync(await FindAsync(projectId, contactId, cancellationToken), cancellationToken);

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

        return await ToDtoAsync(contact, cancellationToken);
    }

    public async Task<ContactDto> UpdateAsync(int projectId, int contactId, ContactInput input, CancellationToken cancellationToken = default)
    {
        var contact = await FindAsync(projectId, contactId, cancellationToken);
        await ApplyInputAsync(contact, input, cancellationToken);
        contact.UpdatedAt = clock.UtcNow;

        await db.SaveChangesAsync(cancellationToken);
        return await ToDtoAsync(contact, cancellationToken);
    }

    public async Task<ContactDto> PatchAsync(int projectId, int contactId, ContactPatch patch, CancellationToken cancellationToken = default)
    {
        var contact = await FindAsync(projectId, contactId, cancellationToken);

        var customFields = new Dictionary<string, JsonElement>(contact.CustomFields);
        foreach (var (key, value) in patch.CustomFields ?? new Dictionary<string, JsonElement>())
        {
            if (value.ValueKind == JsonValueKind.Null) customFields.Remove(key);
            else customFields[key] = value;
        }

        var input = new ContactInput(
            patch.Name ?? contact.Name,
            patch.Company ?? contact.Company,
            patch.Phone ?? contact.Phone,
            patch.Email ?? contact.Email,
            patch.Instagram ?? contact.Instagram,
            patch.Source ?? contact.Source,
            patch.Notes ?? contact.Notes,
            customFields);
        return await UpdateAsync(projectId, contactId, input, cancellationToken);
    }

    public async Task<ContactDto> FindByIdAsync(int contactId, CancellationToken cancellationToken = default)
    {
        var contact = await db.Contacts.SingleOrDefaultAsync(c => c.Id == contactId, cancellationToken)
            ?? throw new NotFoundException("Contato não encontrado.");
        return await ToDtoAsync(contact, cancellationToken);
    }

    /// <summary>
    /// Busca sem diferenciar maiúsculas nem acentos. Telefones são comparados só pelos dígitos,
    /// para "+55 (11) 99999-0000" ser achado por "11999990000".
    /// </summary>
    public async Task<IReadOnlyList<ContactSearchResultDto>> SearchAsync(ContactSearchRequest request, CancellationToken cancellationToken = default)
    {
        var limit = Math.Clamp(request.Limit, 1, MaxSearchResults);
        var terms = SearchText.Normalize(request.Query ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var queryDigits = SearchText.Digits(request.Query ?? "");

        var candidates = await db.Contacts
            .AsNoTracking()
            .Where(c => request.ProjectId == null || c.ProjectId == request.ProjectId)
            .Where(c => request.StageId == null || c.StageId == request.StageId)
            .OrderByDescending(c => c.CreatedAt)
            .ThenByDescending(c => c.Id)
            .Select(c => new { Contact = c, ProjectName = c.Project!.Name, StageName = c.Stage!.Name })
            .ToListAsync(cancellationToken);

        var matches = candidates
            .Where(candidate => Matches(candidate.Contact, terms, queryDigits))
            .Take(limit)
            .ToList();

        var ids = matches.Select(m => m.Contact.Id).ToList();
        var interactionCounts = await db.Interactions
            .Where(i => ids.Contains(i.ContactId))
            .GroupBy(i => i.ContactId)
            .Select(group => new { ContactId = group.Key, Count = group.Count() })
            .ToDictionaryAsync(group => group.ContactId, group => group.Count, cancellationToken);

        return matches
            .Select(m => new ContactSearchResultDto(
                ContactDto.From(m.Contact, interactionCounts.GetValueOrDefault(m.Contact.Id)), m.ProjectName, m.StageName))
            .ToList();
    }

    private static bool Matches(Contact contact, string[] terms, string queryDigits)
    {
        if (terms.Length == 0)
            return true;

        var text = SearchText.Normalize(string.Join(' ',
            contact.Name, contact.Company, contact.Email, contact.Instagram, contact.Source, contact.Phone));
        if (terms.All(text.Contains))
            return true;

        return queryDigits.Length >= MinPhoneDigits
            && contact.Phone is not null
            && SearchText.Digits(contact.Phone).Contains(queryDigits);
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
        var interaction = request.Interaction is null
            ? null
            : InteractionContent.Create(contact.Id, request.Interaction, clock.UtcNow, clock.LocalNow);

        if (interaction is not null)
            db.Interactions.Add(interaction);
        if (contact.StageId != request.StageId)
            await ChangeStageAsync(contact, request.StageId, interaction, cancellationToken);

        await db.SaveChangesAsync(cancellationToken);
        return await ToDtoAsync(contact, cancellationToken);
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

    private async Task ChangeStageAsync(Contact contact, int stageId, Interaction? interaction, CancellationToken cancellationToken)
    {
        var stages = await LoadStagesAsync(contact.ProjectId, cancellationToken);
        var target = stages.SingleOrDefault(s => s.Id == stageId)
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
            Interaction = interaction,
        });
        contact.StageId = target.Id;
        contact.StageChangedAt = now;
        contact.UpdatedAt = now;
    }

    private async Task<ContactDto> ToDtoAsync(Contact contact, CancellationToken cancellationToken) =>
        ContactDto.From(contact, await db.Interactions.CountAsync(i => i.ContactId == contact.Id, cancellationToken));

    private async Task ApplyInputAsync(Contact contact, ContactInput input, CancellationToken cancellationToken)
    {
        var definitions = await db.CustomFieldDefinitions
            .Where(f => f.ProjectId == contact.ProjectId)
            .OrderBy(f => f.Order)
            .ToListAsync(cancellationToken);

        contact.Name = RequiredText.Normalize(input.Name, "Nome", 160);
        contact.Company = OptionalText.Normalize(input.Company, "Empresa", 160);
        contact.Phone = OptionalText.Normalize(input.Phone, "Telefone", 40);
        contact.Email = NormalizeEmail(input.Email);
        contact.Instagram = NormalizeInstagram(input.Instagram);
        contact.Source = OptionalText.Normalize(input.Source, "Origem", 120);
        contact.Notes = OptionalText.Normalize(input.Notes, "Observações", 4000);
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

    private static string? NormalizeEmail(string? value)
    {
        var email = OptionalText.Normalize(value, "E-mail", 200);
        if (email is null)
            return null;
        if (!MailAddress.TryCreate(email, out var address) || address.Address != email || !address.Host.Contains('.'))
            throw new BusinessRuleException($"E-mail inválido: \"{email}\".");
        return email.ToLowerInvariant();
    }

    private static string? NormalizeInstagram(string? value)
    {
        var handle = OptionalText.Normalize(value, "Instagram", 100);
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
