using Gio;

namespace HiLandr.Core.Services;

/// <summary>
/// Moves files to the desktop Trash through GIO instead of deleting them outright.
/// </summary>
public static class TrashService
{
    /// <summary>
    /// Moves the file at <paramref name="path"/> to the system Trash.
    /// </summary>
    /// <param name="path">Path of the file to trash.</param>
    /// <returns>A result carrying <paramref name="path"/> on success, or the error description on failure.</returns>
    public static Result<string> MoveToTrash(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
            return Result<string>.Fail("Invalid path");

        try
        {
            var file = Functions.FileNewForPath(path);
            return file.Trash(null)
                ? Result<string>.Ok(path)
                : Result<string>.Fail($"Could not delete '{path}'");
        }
        catch (Exception ex)
        {
            return Result<string>.Fail(
                string.IsNullOrWhiteSpace(ex.Message) ? $"Could not trash '{path}'" : ex.Message);
        }
    }
}
