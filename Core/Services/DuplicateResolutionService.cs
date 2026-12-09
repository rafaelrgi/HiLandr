using System.Diagnostics;

namespace HiLandr.Core.Services;

public sealed record KeepResult(int Deleted, int Failed);

public sealed record DeleteProgress(int Step, int Total, string FileName, int Deleted, int Failed);

/// <summary>
/// Validates and resolves a duplicate group by keeping one file and moving the others to Trash.
/// </summary>
public static class DuplicateResolutionService
{
    public static Result<string> ValidateKeepSelection(IReadOnlyList<string> files, string? keepPath)
    {
        if (files?.Count < 2)
            return Result<string>.Fail("At least two files are required.");

        if (string.IsNullOrWhiteSpace(keepPath))
            return Result<string>.Fail("Select the file you want to keep.");

        if (files != null && !files.Contains(keepPath))
            return Result<string>.Fail("The selected file is not part of this group.");

        return File.Exists(keepPath)
            ? Result<string>.Ok(keepPath)
            : Result<string>.Fail($"The selected file no longer exists: '{keepPath}'");
    }

    public static KeepResult DeleteOthers(
        IReadOnlyList<string> files,
        string keepPath,
        IProgress<DeleteProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(files);
        ArgumentException.ThrowIfNullOrWhiteSpace(keepPath);

        var targets = files.Where(path => path != keepPath).ToArray();
        var deleted = 0;
        var failed = 0;

        for (var i = 0; i < targets.Length; i++)
        {
            if (cancellationToken.IsCancellationRequested)
                return new KeepResult(deleted, failed);

            var path = targets[i];
            if (File.Exists(path))
            {
                var result = TrashService.MoveToTrash(path);
                if (result.Success)
                {
                    deleted++;
                }
                else
                {
                    failed++;
                    _ = Console.Error.WriteLineAsync($"Error deleting '{path}': {result.ErrorMessage}");
                }
            }

            progress?.Report(new DeleteProgress(i + 1, targets.Length, Path.GetFileName(path), deleted, failed));
            Utils.Delay(512);
        }

        return new KeepResult(deleted, failed);
    }
}
