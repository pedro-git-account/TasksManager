using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Tasks.Infrastructure;

public sealed class DbHealth(ILogger<DbHealth> logger, AppDbContext db)
{
    public async Task MigrateOrDieAsync()
    {
        if (db.Database.HasPendingModelChanges())
        {
            logger.LogCritical("Model atualizado sem gerar a migration.");

            throw new InvalidOperationException("Model atualizado sem gerar a migration.");
        }
        
        // maior tempo pra gerar a migration
        db.Database.SetCommandTimeout(TimeSpan.FromMinutes(2));
        
        await db.Database.MigrateAsync();
    }
}