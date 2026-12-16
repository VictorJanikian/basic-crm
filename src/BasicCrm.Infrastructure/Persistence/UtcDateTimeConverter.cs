using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace BasicCrm.Infrastructure.Persistence;

/// <summary>
/// O SQLite não guarda o "Kind" da data; sem isso, datas UTC voltam como Unspecified
/// e são serializadas sem o sufixo "Z", e o navegador as interpreta como horário local.
/// </summary>
public class UtcDateTimeConverter() : ValueConverter<DateTime, DateTime>(
    value => value.Kind == DateTimeKind.Local ? value.ToUniversalTime() : value,
    value => DateTime.SpecifyKind(value, DateTimeKind.Utc));
