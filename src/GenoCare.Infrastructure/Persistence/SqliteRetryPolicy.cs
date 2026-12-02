using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace GenoCare.Infrastructure.Persistence;

internal static class SqliteRetryPolicy
{
    public static async Task<int> SaveChangesAsync(GenoCareDbContext db, CancellationToken cancellationToken)
    {
        for (var attempt = 0; ; attempt++)
        {
            try
            {
                return await db.SaveChangesAsync(cancellationToken);
            }
            catch (Exception exception) when (IsTransient(exception) && attempt < 3)
            {
                await Task.Delay(TimeSpan.FromMilliseconds(50 * (attempt + 1)), cancellationToken);
            }
        }
    }

    private static bool IsTransient(Exception exception)
    {
        while (exception is DbUpdateException or AggregateException && exception.InnerException is not null)
            exception = exception.InnerException;
        return exception is SqliteException { SqliteErrorCode: 5 or 6 };
    }
}
