using BasicCrm.Entities;
using BasicCrm.Service.ChatParsing;

namespace BasicCrm.Service.Tests.ChatParsing;

public class ConversationParserTests
{
    private static readonly DateTime SundayNoon = new(2026, 12, 13, 12, 0, 0);

    private const string WhatsAppSample = """
        [18:15, 13/12/2026] Victor: kkk que ótimo

        Vou mandar um pedido no getNinjas aqui
        [18:15, 13/12/2026] Tha Vida: Vamos no mercado?
        [18:16, 13/12/2026] Tha Vida: Aqui mais uns 20
        [18:16, 13/12/2026] Tha Vida: No máximo
        [18:16, 13/12/2026] Victor: me avisa quando vc sair
        [18:16, 13/12/2026] Victor: Aqui mais uns 20
        Hj demorou heim
        """;

    private const string InstagramSample = """
        Nãããão 😭
        Mulher do céu kkkk, scr

        Não percebi esse detalhe

        Mas estranhei vc postar isso mó de boa hahah
        Sáb, 12:53
        Hauahahsh
        Acho que tem muita gente no mundo 🤣
        Sáb, 16:30
        Na minha opinião tem muita gente ruim kkk
        """;

    private static ParsedConversation Parse(string text, params string[] myNames) =>
        ConversationParser.Parse(text, DefaultParserProfiles.Create(), myNames, SundayNoon);

    [Fact]
    public void WhatsApp_sample_becomes_one_bubble_per_message_with_both_sides_identified()
    {
        var conversation = Parse(WhatsAppSample, "Victor");

        Assert.Equal(ConversationFormat.WhatsApp, conversation.Format);
        Assert.Equal(["Victor", "Tha Vida"], conversation.SenderNames);
        Assert.Empty(conversation.Warnings);
        Assert.Equal<ParsedMessage>(
            [
                new(MessageSender.Me, "Victor", new DateTime(2026, 12, 13, 18, 15, 0), "kkk que ótimo\n\nVou mandar um pedido no getNinjas aqui"),
                new(MessageSender.Contact, "Tha Vida", new DateTime(2026, 12, 13, 18, 15, 0), "Vamos no mercado?"),
                new(MessageSender.Contact, "Tha Vida", new DateTime(2026, 12, 13, 18, 16, 0), "Aqui mais uns 20"),
                new(MessageSender.Contact, "Tha Vida", new DateTime(2026, 12, 13, 18, 16, 0), "No máximo"),
                new(MessageSender.Me, "Victor", new DateTime(2026, 12, 13, 18, 16, 0), "me avisa quando vc sair"),
                new(MessageSender.Me, "Victor", new DateTime(2026, 12, 13, 18, 16, 0), "Aqui mais uns 20\nHj demorou heim"),
            ],
            conversation.Messages);
    }

    [Fact]
    public void Instagram_sample_becomes_one_unassigned_bubble_per_line_dated_by_the_time_lines()
    {
        var conversation = Parse(InstagramSample, "Victor");

        Assert.Equal(ConversationFormat.InstagramWeb, conversation.Format);
        Assert.Empty(conversation.SenderNames);
        Assert.Equal<ParsedMessage>(
            [
                new(null, null, null, "Nãããão 😭"),
                new(null, null, null, "Mulher do céu kkkk, scr"),
                new(null, null, null, "Não percebi esse detalhe"),
                new(null, null, null, "Mas estranhei vc postar isso mó de boa hahah"),
                new(null, null, new DateTime(2026, 12, 12, 12, 53, 0), "Hauahahsh"),
                new(null, null, new DateTime(2026, 12, 12, 12, 53, 0), "Acho que tem muita gente no mundo 🤣"),
                new(null, null, new DateTime(2026, 12, 12, 16, 30, 0), "Na minha opinião tem muita gente ruim kkk"),
            ],
            conversation.Messages);
    }

    [Theory]
    [InlineData("[18:15:22, 13/12/2026] Ana: Oi", 22)]
    [InlineData("[13/12/2026, 18:15:22] Ana: Oi", 22)]
    [InlineData("[13/12/26 18:15] Ana: Oi", 0)]
    [InlineData("13/12/2026 18:15 - Ana: Oi", 0)]
    [InlineData("13/12/2026, 18:15 - Ana: Oi", 0)]
    [InlineData("[6:15 PM, 12/13/2026] Ana: Oi", 0)]
    [InlineData("\u200e[6:15\u202fpm, 13/12/2026]\u00a0\u200eAna: \u200eOi", 0)]
    public void WhatsApp_variants_are_recognized(string line, int seconds)
    {
        var conversation = Parse(line, "Victor");

        Assert.Equal(ConversationFormat.WhatsApp, conversation.Format);
        Assert.Equal<ParsedMessage>([new(MessageSender.Contact, "Ana", new DateTime(2026, 12, 13, 18, 15, seconds), "Oi")], conversation.Messages);
    }

    [Fact]
    public void Month_first_dates_are_applied_to_the_whole_conversation()
    {
        var conversation = Parse("[6:15 PM, 10/12/2026] Ana: Oi\n[6:16 PM, 10/13/2026] Ana: Tudo bem?");

        Assert.Equal<DateTime?>([new DateTime(2026, 10, 12, 18, 15, 0), new DateTime(2026, 10, 13, 18, 16, 0)], conversation.Messages.Select(m => m.SentAt));
    }

    [Fact]
    public void WhatsApp_system_notices_and_empty_messages_are_ignored()
    {
        var conversation = Parse("""
            13/12/2026 18:14 - As mensagens são protegidas com a criptografia de ponta a ponta.
            13/12/2026 18:15 - Ana: Oi
            13/12/2026 18:16 - Ana:
            13/12/2026 18:17 - Ana: Veja: https://lila.com.br
            """);

        Assert.Equal(["Oi", "Veja: https://lila.com.br"], conversation.Messages.Select(m => m.Text));
    }

    [Fact]
    public void Text_before_the_first_WhatsApp_header_is_kept_unassigned()
    {
        var conversation = Parse("final da mensagem anterior\n[18:15, 13/12/2026] Ana: Oi", "Victor");

        Assert.Equal<ParsedMessage>(
            [new(null, null, null, "final da mensagem anterior"), new(MessageSender.Contact, "Ana", new DateTime(2026, 12, 13, 18, 15, 0), "Oi")],
            conversation.Messages);
    }

    [Fact]
    public void Time_lines_inside_a_long_WhatsApp_message_do_not_turn_it_into_Instagram()
    {
        var conversation = Parse("[18:15, 13/12/2026] Ana: Tenho estes horários\n10:00\n11:00\n14:00");

        Assert.Equal(ConversationFormat.WhatsApp, conversation.Format);
        Assert.Equal("Tenho estes horários\n10:00\n11:00\n14:00", Assert.Single(conversation.Messages).Text);
    }

    [Theory]
    [InlineData("Hoje 09:10", "2026-12-13T09:10")]
    [InlineData("Ontem 09:10", "2026-12-12T09:10")]
    [InlineData("Ontem às 09:10", "2026-12-12T09:10")]
    [InlineData("09:10", "2026-12-13T09:10")]
    [InlineData("18:00", "2026-12-12T18:00")]
    [InlineData("Seg, 08:00", "2026-12-07T08:00")]
    [InlineData("Dom, 18:00", "2026-12-06T18:00")]
    [InlineData("5 de dez. 18:00", "2026-12-05T18:00")]
    [InlineData("20 de dez. 18:00", "2025-12-20T18:00")]
    [InlineData("5 de março de 2024, 18:00", "2024-03-05T18:00")]
    [InlineData("29 de fev. 18:00", "2024-02-29T18:00")]
    [InlineData("05/12/2026 18:00", "2026-12-05T18:00")]
    public void Instagram_time_lines_resolve_to_the_latest_matching_past_date(string timeLine, string expected)
    {
        var conversation = Parse($"{timeLine}\nOi");

        Assert.Equal(ConversationFormat.InstagramWeb, conversation.Format);
        Assert.Equal<ParsedMessage>([new(null, null, DateTime.Parse(expected), "Oi")], conversation.Messages);
    }

    [Theory]
    [InlineData("99:99")]
    [InlineData("31 de fev. 10:00")]
    [InlineData("Pode ser sáb, 12:53")]
    public void Lines_that_are_not_valid_times_stay_as_messages(string line)
    {
        var conversation = Parse($"Hoje 09:00\n{line}");

        Assert.Equal(line, Assert.Single(conversation.Messages).Text);
    }

    [Fact]
    public void A_bare_time_with_nothing_below_it_is_an_answer_and_not_a_time_line()
    {
        var conversation = Parse("Hoje 09:00\nQue horas?\n14:00\nHoje 10:00\nConfirmado?\n15:30");

        Assert.Equal(["Que horas?", "14:00", "Confirmado?", "15:30"], conversation.Messages.Select(m => m.Text));
        Assert.Equal(new DateTime(2026, 12, 13, 9, 0, 0), conversation.Messages[1].SentAt);
        Assert.Equal(new DateTime(2026, 12, 13, 10, 0, 0), conversation.Messages[3].SentAt);
    }

    [Fact]
    public void Unknown_text_falls_back_to_one_unassigned_bubble_per_line()
    {
        var conversation = Parse("Oi, tudo bem?\n\nTudo ótimo 👩‍💻\r\nBora!", "Victor");

        Assert.Equal(ConversationFormat.Generic, conversation.Format);
        Assert.Equal(["Oi, tudo bem?", "Tudo ótimo 👩‍💻", "Bora!"], conversation.Messages.Select(m => m.Text));
        Assert.All(conversation.Messages, m => Assert.Null(m.Sender));
    }

    [Theory]
    [InlineData("")]
    [InlineData(" \n\u200e\n")]
    public void Blank_text_produces_no_messages(string text) => Assert.Empty(Parse(text).Messages);

    [Fact]
    public void Without_configured_names_the_sides_are_left_for_the_user_to_choose()
    {
        var conversation = Parse(WhatsAppSample);

        Assert.All(conversation.Messages, m => Assert.Null(m.Sender));
        Assert.Equal(["Victor", "Tha Vida"], conversation.SenderNames);
        Assert.Single(conversation.Warnings);
    }

    [Fact]
    public void My_names_match_ignoring_case_accents_and_extra_spaces()
    {
        var conversation = Parse("[18:15, 13/12/2026] JOÃO  Silva: Oi", "joao silva ");

        Assert.Equal(MessageSender.Me, Assert.Single(conversation.Messages).Sender);
    }

    [Fact]
    public void Two_unknown_names_are_not_guessed()
    {
        var conversation = Parse(WhatsAppSample, "Outra Pessoa");

        Assert.All(conversation.Messages, m => Assert.Null(m.Sender));
        Assert.Single(conversation.Warnings);
    }

    [Fact]
    public void More_than_two_names_raise_a_warning_and_the_others_count_as_the_contact()
    {
        var conversation = Parse(WhatsAppSample + "\n[18:17, 13/12/2026] Bia: Oi gente", "Victor");

        Assert.Equal(MessageSender.Contact, conversation.Messages[^1].Sender);
        Assert.Contains("Bia", Assert.Single(conversation.Warnings));
    }

    [Fact]
    public void Disabled_profiles_are_not_used()
    {
        var profiles = DefaultParserProfiles.Create();
        foreach (var profile in profiles) profile.Enabled = false;

        var conversation = ConversationParser.Parse(WhatsAppSample, profiles, [], SundayNoon);

        Assert.Equal(ConversationFormat.Generic, conversation.Format);
    }

    [Fact]
    public void Equally_good_profiles_are_decided_by_priority()
    {
        var profiles = DefaultParserProfiles.Create();
        var original = profiles.Single(p => p.Name == "WhatsApp Web");
        profiles.Add(new ParserProfile { Name = "Meu WhatsApp", Format = original.Format, Pattern = original.Pattern, DateFormat = original.DateFormat, Priority = 0 });

        var conversation = ConversationParser.Parse(WhatsAppSample, profiles, [], SundayNoon);

        Assert.Equal("Meu WhatsApp", conversation.ProfileName);
    }

    [Fact]
    public void A_profile_whose_pattern_takes_too_long_is_skipped_with_a_warning()
    {
        var slow = new ParserProfile { Name = "Lento", Format = ConversationFormat.InstagramWeb, Pattern = @"^(?<time>(a+)+)$", Priority = 0 };
        var profiles = DefaultParserProfiles.Create().Append(slow);

        var parsed = ConversationParser.Parse(WhatsAppSample + "\n" + new string('a', 40) + "!", profiles, ["Victor"], SundayNoon);

        Assert.Equal("WhatsApp Web", parsed.ProfileName);
        Assert.Contains(parsed.Warnings, warning => warning.Contains("“Lento”"));
    }
}
