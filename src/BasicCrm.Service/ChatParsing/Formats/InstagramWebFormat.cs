using System.Text.RegularExpressions;

namespace BasicCrm.Service.ChatParsing.Formats;

/// <summary>
/// O texto copiado do Instagram Web não diz quem escreveu cada mensagem:
/// traz só os textos e, entre eles, linhas de horário que valem para o que vem abaixo.
/// </summary>
internal static class InstagramWebFormat
{
    private static readonly string[] Weekdays = ["dom", "seg", "ter", "qua", "qui", "sex", "sab"];
    private static readonly string[] Months = ["jan", "fev", "mar", "abr", "mai", "jun", "jul", "ago", "set", "out", "nov", "dez"];

    private const int MaxYearsBetweenLeapDays = 8;

    public static FormatReading Read(string[] lines, Regex timeLinePattern, string[] dateFormats, DateTime localNow)
    {
        var now = DateTime.SpecifyKind(localNow, DateTimeKind.Unspecified);
        var messages = new List<RawMessage>();
        var timeLines = 0;
        DateTime? currentTime = null;
        LooseTime? looseTime = null;

        foreach (var line in lines.Select(line => line.Trim()).Where(line => line.Length > 0))
        {
            var match = timeLinePattern.Match(line);
            if (match.Success && ResolveTimeLine(match, dateFormats, now) is { } resolved)
            {
                KeepLooseTimeAsMessage();
                looseTime = IsTimeOnly(match) ? new LooseTime(line, currentTime) : null;
                currentTime = resolved;
                timeLines++;
            }
            else
            {
                messages.Add(new RawMessage(null, currentTime, line));
                looseTime = null;
            }
        }

        KeepLooseTimeAsMessage();
        return new FormatReading(messages, timeLines);

        // Um horário sem nada abaixo não marca mensagem nenhuma: é alguém respondendo, por exemplo, "14:00".
        void KeepLooseTimeAsMessage()
        {
            if (looseTime is null) return;
            messages.Add(new RawMessage(null, looseTime.TimeBefore, looseTime.Line));
            timeLines--;
            looseTime = null;
        }
    }

    private sealed record LooseTime(string Line, DateTime? TimeBefore);

    private static bool IsTimeOnly(Match match) =>
        !match.Groups["date"].Success && !match.Groups["day"].Success &&
        !match.Groups["weekday"].Success && !match.Groups["relative"].Success;

    private static DateTime? ResolveTimeLine(Match match, string[] dateFormats, DateTime now)
    {
        if (ChatDateTime.ParseTime(match.Groups["time"].Value) is not { } time) return null;

        if (match.Groups["date"].Success) return ChatDateTime.ParseDate(match.Groups["date"].Value, dateFormats) + time;
        if (match.Groups["day"].Success) return ResolveDayAndMonth(match, time, now);
        if (match.Groups["weekday"].Success) return ResolveWeekday(match.Groups["weekday"].Value, time, now);
        if (match.Groups["relative"].Success)
        {
            var isYesterday = match.Groups["relative"].Value.Equals("ontem", StringComparison.OrdinalIgnoreCase);
            return now.Date.AddDays(isYesterday ? -1 : 0) + time;
        }

        return LatestPast(now.Date + time, now, stepInDays: 1);
    }

    private static DateTime? ResolveWeekday(string text, TimeSpan time, DateTime now)
    {
        var weekday = Array.IndexOf(Weekdays, text.ToLowerInvariant().Replace('á', 'a'));
        if (weekday < 0) return null;

        var daysAgo = ((int)now.DayOfWeek - weekday + 7) % 7;
        return LatestPast(now.Date.AddDays(-daysAgo) + time, now, stepInDays: 7);
    }

    private static DateTime? ResolveDayAndMonth(Match match, TimeSpan time, DateTime now)
    {
        var day = int.Parse(match.Groups["day"].Value);
        var month = Array.FindIndex(Months, name => match.Groups["month"].Value.StartsWith(name, StringComparison.OrdinalIgnoreCase)) + 1;
        if (month == 0) return null;

        if (match.Groups["year"].Success) return CreateDate(int.Parse(match.Groups["year"].Value), month, day) + time;

        return Enumerable.Range(0, MaxYearsBetweenLeapDays + 1)
            .Select(yearsAgo => CreateDate(now.Year - yearsAgo, month, day) + time)
            .FirstOrDefault(candidate => candidate <= now);
    }

    private static DateTime? CreateDate(int year, int month, int day) =>
        year >= 1 && day >= 1 && day <= DateTime.DaysInMonth(year, month) ? new DateTime(year, month, day) : null;

    private static DateTime LatestPast(DateTime candidate, DateTime now, int stepInDays) =>
        candidate <= now ? candidate : candidate.AddDays(-stepInDays);
}
