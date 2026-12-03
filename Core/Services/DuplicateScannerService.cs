using System.Security.Cryptography;
using HiLandr.Ui;

namespace HiLandr.Core.Services;

/// <summary>
/// Progress snapshot reported while scanning a folder for duplicate files.
/// </summary>
/// <param name="CurrentFolder">Folder being processed in the current step.</param>
/// <param name="Step">Scan phase: 1 groups files by size, 2 compares SHA-256 hashes.</param>
/// <param name="ScannedFiles">Number of files whose size has been read.</param>
/// <param name="TotalFilesEstimate">Total number of files discovered under the root folder.</param>
/// <param name="DupsFound">Number of duplicate files detected so far.</param>
public sealed record ScanProgress(
    string CurrentFolder,
    int Step,
    int ScannedFiles,
    int TotalFilesEstimate,
    int DupsFound);

/// <summary>
/// Finds duplicate files by grouping them by size and then comparing SHA-256 hashes.
/// </summary>
public abstract class DuplicateScannerService
{
    /// <summary>
    /// Scans <paramref name="rootFolder"/> recursively and returns the duplicate groups found.
    /// Files that cannot be read are skipped.
    /// </summary>
    /// <param name="rootFolder">Directory to scan.</param>
    /// <param name="progress">Optional reporter for scan progress.</param>
    /// <param name="cancellationToken">Token used to cancel the scan.</param>
    /// <returns>
    /// A result carrying the groups ordered by size descending, or an error message
    /// when the folder is invalid or cannot be enumerated.
    /// </returns>
    /// <exception cref="OperationCanceledException">
    /// Thrown when <paramref name="cancellationToken"/> is cancelled.
    /// </exception>
    public static Result<IReadOnlyList<DuplicateGroup>> Scan(
        string rootFolder,
        IProgress<ScanProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(rootFolder))
            return Result<IReadOnlyList<DuplicateGroup>>.Fail("Invalid folder");

        if (!Directory.Exists(rootFolder))
            return Result<IReadOnlyList<DuplicateGroup>>.Fail($"Directory not found: '{rootFolder}'");

        List<string> allFiles;
        try
        {
            var options = new EnumerationOptions
            {
                RecurseSubdirectories = true,
                IgnoreInaccessible = true,
                AttributesToSkip = FileAttributes.Hidden | FileAttributes.System
            };

            allFiles = [.. Directory.EnumerateFiles(rootFolder, "*", options)];
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
        {
            return ScanFailure(ex, $"Could not scan '{rootFolder}'");
        }

        var total = allFiles.Count;
        var scanned = 0;

        // Group by size - fast filter
        var bySize = new Dictionary<long, List<string>>();
        foreach (var file in allFiles)
        {
            cancellationToken.ThrowIfCancellationRequested();
            scanned++;

            try
            {
                var len = new FileInfo(file).Length;
                if (!bySize.TryGetValue(len, out var list))
                {
                    list = [];
                    bySize[len] = list;
                }

                list.Add(file);
            }
            catch (UnauthorizedAccessException)
            {
            }
            catch (IOException)
            {
            }

            if (scanned % 7 == 0 || scanned == total)
            {
                progress?.Report(new ScanProgress(
                    Path.GetDirectoryName(file) ?? rootFolder,
                    1,
                    scanned / 2, // progress completes only when the 2nd step finishes
                    total,
                    0));
            }

            UiUtils.Delay(512);
        }

        // Calc SHA-256 only where dups found
        var groups = new List<DuplicateGroup>();
        var dupsCount = 0;

        foreach (var (size, candidates) in bySize)
        {
            if (scanned % 7 == 0 || scanned == total)
            {
                progress?.Report(new ScanProgress(
                    Path.GetDirectoryName(candidates[0]) ?? "Comparing files...",
                    2,
                    scanned / 2, // progress completes only when the 2nd step finishes
                    total,
                    0));
            }
            scanned++;

            if (candidates.Count < 2)
                continue;

            var byHash = new Dictionary<string, List<string>>();
            foreach (var path in candidates)
            {
                cancellationToken.ThrowIfCancellationRequested();
                try
                {
                    var hash = ComputeSha256(path, cancellationToken);
                    if (!byHash.TryGetValue(hash, out var sameHash))
                    {
                        sameHash = [];
                        byHash[hash] = sameHash;
                    }

                    sameHash.Add(path);
                }
                catch (UnauthorizedAccessException)
                {
                }
                catch (IOException)
                {
                }
            }

            foreach (var (hash, dupFiles) in byHash)
            {
                if (dupFiles.Count > 1)
                {
                    dupsCount += dupFiles.Count - 1;
                    var group = new DuplicateGroup(hash, size, dupFiles);
                    groups.Add(group);
                    progress?.Report(new ScanProgress(
                        Path.GetDirectoryName(group.Files[0]) ?? rootFolder,
                        2,
                        scanned,
                        total,
                        dupsCount));
                }

                UiUtils.Delay(512);
            }
        }

        return Result<IReadOnlyList<DuplicateGroup>>.Ok(
            [.. groups.OrderByDescending(g => g.SizeBytes)]);
    }

    private static Result<IReadOnlyList<DuplicateGroup>> ScanFailure(Exception ex, string fallback) =>
        Result<IReadOnlyList<DuplicateGroup>>.Fail(
            string.IsNullOrWhiteSpace(ex.Message) ? fallback : ex.Message);

    private static string ComputeSha256(string path, CancellationToken cancellationToken)
    {
        using var stream = File.OpenRead(path);
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        var buffer = new byte[81920];

        int read;
        while ((read = stream.Read(buffer, 0, buffer.Length)) > 0)
        {
            cancellationToken.ThrowIfCancellationRequested();
            hash.AppendData(buffer, 0, read);
        }

        cancellationToken.ThrowIfCancellationRequested();
        return Convert.ToHexString(hash.GetHashAndReset());
    }
}
