using BasicCrm.Service.Abstractions;
using Microsoft.EntityFrameworkCore;

namespace BasicCrm.Service.ChatParsing;

public class ParserProfileService(ICrmDbContext db)
{
    public async Task EnsureDefaultsAsync(CancellationToken cancellationToken = default)
    {
        if (await db.ParserProfiles.AnyAsync(cancellationToken)) return;

        db.ParserProfiles.AddRange(DefaultParserProfiles.Create());
        await db.SaveChangesAsync(cancellationToken);
    }
}
