namespace HiLandr.Core.Services;

/// <summary>
/// Accumulates the outcome of resolved duplicate groups.
/// </summary>
public sealed class TotalsService
{
    public int DeletedFiles { get; private set; }
    public long SavedBytes { get; private set; }

    public void Add(KeepResult result, long groupSizeBytes)
    {
        ArgumentNullException.ThrowIfNull(result);
        ArgumentOutOfRangeException.ThrowIfNegative(groupSizeBytes);

        if (result.Deleted <= 0)
            return;

        DeletedFiles += result.Deleted;
        SavedBytes += result.Deleted * groupSizeBytes;
    }
}
