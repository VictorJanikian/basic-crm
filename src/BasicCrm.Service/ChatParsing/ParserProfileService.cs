using System.Text.RegularExpressions;
using BasicCrm.Entities;
using BasicCrm.Service.Abstractions;
using BasicCrm.Service.Common;
using BasicCrm.Service.Settings;
using Microsoft.EntityFrameworkCore;

namespace BasicCrm.Service.ChatParsing;

public class ParserProfileService(ICrmDbContext db, SettingsService settings, IClock clock)
{
    private const int MaxTestTextLength = 200_000;

    /// <summary>Cria os formatos que vêm com o sistema e ainda não existem no banco, sem mexer nos que já existem.</summary>
    public async Task EnsureDefaultsAsync(CancellationToken cancellationToken = default)
    {
        var existing = await db.ParserProfiles.ToListAsync(cancellationToken);
        var existingKeys = existing.Select(profile => profile.DefaultKey).OfType<string>().ToHashSet();
        var missing = DefaultParserProfiles.Create().Where(profile => !existingKeys.Contains(profile.DefaultKey!)).ToList();
        if (missing.Count == 0) return;

        if (existing.Count > 0)
        {
            var nextPriority = existing.Max(profile => profile.Priority) + 1;
            foreach (var profile in missing) profile.Priority = nextPriority++;
        }

        db.ParserProfiles.AddRange(missing);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ParserProfileDto>> ListAsync(CancellationToken cancellationToken = default)
    {
        var profiles = await LoadOrderedAsync(cancellationToken);
        return profiles.Select(ParserProfileDto.From).ToList();
    }

    public async Task<ParserProfileDto> CreateAsync(ParserProfileInput input, CancellationToken cancellationToken = default)
    {
        var profiles = await LoadOrderedAsync(cancellationToken);
        var profile = new ParserProfile
        {
            Name = "",
            Pattern = "",
            Priority = profiles.Count == 0 ? 1 : profiles.Max(p => p.Priority) + 1,
        };
        Apply(profile, input, profiles);

        db.ParserProfiles.Add(profile);
        await db.SaveChangesAsync(cancellationToken);
        return ParserProfileDto.From(profile);
    }

    public async Task<ParserProfileDto> UpdateAsync(int profileId, ParserProfileInput input, CancellationToken cancellationToken = default)
    {
        var profiles = await LoadOrderedAsync(cancellationToken);
        var profile = Find(profiles, profileId);
        Apply(profile, input, profiles);

        await db.SaveChangesAsync(cancellationToken);
        return ParserProfileDto.From(profile);
    }

    public async Task<ParserProfileDto> RestoreDefaultAsync(int profileId, CancellationToken cancellationToken = default)
    {
        var profile = Find(await LoadOrderedAsync(cancellationToken), profileId);
        var original = DefaultParserProfiles.Find(profile.DefaultKey)
            ?? throw new BusinessRuleException("Só os formatos que vêm com o sistema podem ser restaurados.");

        profile.Name = original.Name;
        profile.Format = original.Format;
        profile.Pattern = original.Pattern;
        profile.DateFormat = original.DateFormat;

        await db.SaveChangesAsync(cancellationToken);
        return ParserProfileDto.From(profile);
    }

    public async Task DeleteAsync(int profileId, CancellationToken cancellationToken = default)
    {
        var profile = Find(await LoadOrderedAsync(cancellationToken), profileId);
        if (profile.DefaultKey is not null)
            throw new BusinessRuleException("Os formatos que vêm com o sistema não podem ser excluídos. Desative-o se não quiser usá-lo.");

        db.ParserProfiles.Remove(profile);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ParserProfileDto>> ReorderAsync(ReorderParserProfilesRequest request, CancellationToken cancellationToken = default)
    {
        var profiles = await LoadOrderedAsync(cancellationToken);
        var requestedIds = request.ProfileIds.ToList();
        var sameProfiles = requestedIds.Count == profiles.Count
            && requestedIds.Distinct().Count() == requestedIds.Count
            && profiles.All(p => requestedIds.Contains(p.Id));
        if (!sameProfiles)
            throw new BusinessRuleException("A nova ordem precisa conter todos os formatos, uma única vez.");

        var priority = 1;
        foreach (var id in requestedIds) profiles.Single(p => p.Id == id).Priority = priority++;

        await db.SaveChangesAsync(cancellationToken);
        return await ListAsync(cancellationToken);
    }

    public async Task<ParserProfileTestDto> TestAsync(TestParserProfileRequest request, CancellationToken cancellationToken = default)
    {
        var text = RequiredText.Normalize(request.Text, "Texto de exemplo", MaxTestTextLength);
        var profile = new ParserProfile
        {
            Name = "Teste",
            Format = ParserProfileRules.ValidateFormat(request.Format),
            Pattern = ParserProfileRules.ValidatePattern(request.Pattern, request.Format),
            DateFormat = ParserProfileRules.NormalizeDateFormats(request.DateFormat),
        };
        var myNames = await settings.GetMyNamesAsync(cancellationToken);

        try
        {
            var result = ConversationParser.Test(text, profile, myNames.Names, clock.LocalNow);
            return new ParserProfileTestDto(
                result.RecognizedLines, result.TotalLines,
                result.Conversation.Messages, result.Conversation.SenderNames, result.Conversation.Warnings);
        }
        catch (RegexMatchTimeoutException)
        {
            throw new BusinessRuleException("O padrão demorou demais para analisar o texto. Simplifique a expressão e tente de novo.");
        }
    }

    private static void Apply(ParserProfile profile, ParserProfileInput input, IEnumerable<ParserProfile> allProfiles)
    {
        var name = RequiredText.Normalize(input.Name, "Nome", ParserProfileRules.MaxNameLength);
        if (allProfiles.Any(other => other.Id != profile.Id && other.Name.Equals(name, StringComparison.CurrentCultureIgnoreCase)))
            throw new BusinessRuleException($"Já existe um formato chamado “{name}”.");

        profile.Name = name;
        profile.Format = ParserProfileRules.ValidateFormat(input.Format);
        profile.Pattern = ParserProfileRules.ValidatePattern(input.Pattern, input.Format);
        profile.DateFormat = ParserProfileRules.NormalizeDateFormats(input.DateFormat);
        profile.Enabled = input.Enabled;
    }

    private static ParserProfile Find(IEnumerable<ParserProfile> profiles, int profileId) =>
        profiles.SingleOrDefault(p => p.Id == profileId) ?? throw new NotFoundException("Formato não encontrado.");

    private Task<List<ParserProfile>> LoadOrderedAsync(CancellationToken cancellationToken) =>
        db.ParserProfiles.OrderBy(p => p.Priority).ThenBy(p => p.Id).ToListAsync(cancellationToken);
}
