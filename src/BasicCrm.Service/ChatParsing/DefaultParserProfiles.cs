using BasicCrm.Entities;

namespace BasicCrm.Service.ChatParsing;

public static class DefaultParserProfiles
{
    private const string Time = @"(?<time>\d{1,2}:\d{2}(?::\d{2})?(?:\s?[ap]m)?)";
    private const string Date = @"(?<date>\d{1,2}/\d{1,2}/\d{2,4})";
    private const string SenderAndText = @"(?:(?<sender>[^:]+):(?:\s|$))?(?<text>.*)$";

    // Dia/mês tem preferência; mês/dia só vale quando as datas da conversa não cabem no primeiro.
    private const string DateFormats = "d/M/yyyy;d/M/yy;M/d/yyyy;M/d/yy";

    private const string InstagramTimeLine =
        @"^(?:(?:(?<relative>hoje|ontem)|(?<weekday>dom|seg|ter|qua|qui|sex|s[áa]b)\.?|" + Date +
        @"|(?<day>\d{1,2})\sde\s(?<month>\p{L}{3,})\.?(?:\s(?:de\s)?(?<year>\d{4}))?)(?:,|\sàs)?\s)?" + Time + "$";

    public static ParserProfile? Find(string? defaultKey) =>
        defaultKey is null ? null : Create().SingleOrDefault(profile => profile.DefaultKey == defaultKey);

    public static List<ParserProfile> Create() =>
    [
        new()
        {
            DefaultKey = "whatsapp-web",
            Name = "WhatsApp Web",
            Format = ConversationFormat.WhatsApp,
            Pattern = $@"^\[{Time},?\s{Date}\]\s{SenderAndText}",
            DateFormat = DateFormats,
            Priority = 1,
        },
        new()
        {
            DefaultKey = "whatsapp-iphone",
            Name = "WhatsApp exportado (iPhone)",
            Format = ConversationFormat.WhatsApp,
            Pattern = $@"^\[{Date},?\s{Time}\]\s{SenderAndText}",
            DateFormat = DateFormats,
            Priority = 2,
        },
        new()
        {
            DefaultKey = "whatsapp-android",
            Name = "WhatsApp exportado (Android)",
            Format = ConversationFormat.WhatsApp,
            Pattern = $@"^{Date},?\s{Time}\s-\s{SenderAndText}",
            DateFormat = DateFormats,
            Priority = 3,
        },
        new()
        {
            DefaultKey = "instagram-web",
            Name = "Instagram Web",
            Format = ConversationFormat.InstagramWeb,
            Pattern = InstagramTimeLine,
            DateFormat = DateFormats,
            Priority = 4,
        },
    ];
}
