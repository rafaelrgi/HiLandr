namespace HiLandr.Core;

/// <summary>
/// A group of files with identical content. Paths are sorted shallowest first by
/// the constructor, so index 0 is the file suggested to keep when the group is resolved.
/// </summary>
public sealed record DuplicateGroup
{
    /// <summary>
    /// Creates a group after validating its invariants and sorting the paths.
    /// </summary>
    /// <param name="key">The SHA-256 hash shared by every file in the group.</param>
    /// <param name="sizeBytes">The size in bytes shared by every file in the group.</param>
    /// <param name="files">Paths in the group; they are copied and sorted shallowest first.</param>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="key"/> or <paramref name="files"/> is <see langword="null"/>.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// Thrown when <paramref name="key"/> is empty, <paramref name="files"/> has fewer than two
    /// entries, or any path is empty.
    /// </exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <paramref name="sizeBytes"/> is negative.
    /// </exception>
    public DuplicateGroup(string key, long sizeBytes, IReadOnlyList<string> files)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        ArgumentNullException.ThrowIfNull(files);

        if (sizeBytes < 0)
            throw new ArgumentOutOfRangeException(nameof(sizeBytes), sizeBytes, "Size cannot be negative");

        if (files.Count < 2)
            throw new ArgumentException("A duplicate group requires at least two files", nameof(files));

        if (files.Any(string.IsNullOrWhiteSpace))
            throw new ArgumentException("File paths cannot be empty", nameof(files));

        var orderedFiles = files.ToArray();
        Array.Sort(orderedFiles, PathComparer);

        Key = key;
        SizeBytes = sizeBytes;
        Files = orderedFiles;
    }

    /// <summary>The SHA-256 hash shared by every file in the group.</summary>
    public string Key { get; }

    /// <summary>The size in bytes shared by every file in the group.</summary>
    public long SizeBytes { get; }

    /// <summary>Paths sorted shallowest first; index 0 is the suggested file to keep.</summary>
    public IReadOnlyList<string> Files { get; }

    private static int CountDepthPath(ReadOnlySpan<char> path)
    {
        path = path.TrimEnd(Path.DirectorySeparatorChar).TrimEnd(Path.AltDirectorySeparatorChar);
        if (path.IsEmpty)
            return 0;

        var depth = 0;
        foreach (var c in path)
        {
            if (c == Path.DirectorySeparatorChar || c == Path.AltDirectorySeparatorChar)
                depth++;
        }

        return depth;
    }

    private static int PathComparer(string a, string b)
    {
        if (ReferenceEquals(a, b)) return 0;

        int depthCmp = CountDepthPath(a.AsSpan()).CompareTo(CountDepthPath(b.AsSpan()));
        return depthCmp != 0 ? depthCmp : string.CompareOrdinal(b, a);
    }
}
