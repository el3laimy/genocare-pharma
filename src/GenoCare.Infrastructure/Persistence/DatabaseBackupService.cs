namespace GenoCare.Infrastructure.Persistence;

public sealed class DatabaseBackupService
{
    public static string GetPendingRestorePath(string databasePath) => $"{Path.GetFullPath(databasePath)}.restore-pending";

    public static Task CreateBackupAsync(string databasePath, string backupPath, CancellationToken cancellationToken = default)
        => CopyAsync(databasePath, backupPath, cancellationToken);

    public static Task RestoreAsync(string backupPath, string databasePath, CancellationToken cancellationToken = default)
        => CopyAsync(backupPath, databasePath, cancellationToken);

    public static async Task ApplyPendingRestoreAsync(string databasePath, CancellationToken cancellationToken = default)
    {
        var pendingPath = GetPendingRestorePath(databasePath);
        if (!File.Exists(pendingPath)) return;
        await CopyAsync(pendingPath, databasePath, cancellationToken);
        File.Delete(pendingPath);
    }

    private static async Task CopyAsync(string sourcePath, string destinationPath, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sourcePath);
        ArgumentException.ThrowIfNullOrWhiteSpace(destinationPath);
        var source = Path.GetFullPath(sourcePath);
        var destination = Path.GetFullPath(destinationPath);
        if (string.Equals(source, destination, StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("Source and destination must be different.", nameof(destinationPath));
        if (!File.Exists(source))
            throw new FileNotFoundException("The database file was not found.", source);
        Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
        await using var input = new FileStream(source, FileMode.Open, FileAccess.Read, FileShare.Read,
            64 * 1024, FileOptions.Asynchronous | FileOptions.SequentialScan);
        await using var output = new FileStream(destination, FileMode.Create, FileAccess.Write, FileShare.None,
            64 * 1024, FileOptions.Asynchronous | FileOptions.SequentialScan);
        await input.CopyToAsync(output, cancellationToken);
        await output.FlushAsync(cancellationToken);
    }
}
