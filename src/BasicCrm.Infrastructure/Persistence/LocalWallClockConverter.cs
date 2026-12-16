using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace BasicCrm.Infrastructure.Persistence;

/// <summary>
/// Horários de conversa são guardados como aparecem no chat (horário de parede, sem fuso),
/// por isso não passam pela conversão UTC aplicada às demais datas.
/// </summary>
public class LocalWallClockConverter() : ValueConverter<DateTime, DateTime>(
    value => DateTime.SpecifyKind(value, DateTimeKind.Unspecified),
    value => DateTime.SpecifyKind(value, DateTimeKind.Unspecified))
{
    public static readonly LocalWallClockConverter Instance = new();
}
