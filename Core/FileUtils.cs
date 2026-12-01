using System.Globalization;

namespace HiLandr.Core;

/// <summary>
/// Helpers for formatting file sizes as human-readable strings.
/// </summary>
public static class FileUtils
{
    /// <summary>
    /// Formats a byte count using decimal (SI) units: B, KB, MB, GB or TB.
    /// The output uses invariant culture, and negative values are treated as zero.
    /// </summary>
    /// <param name="bytes">The byte count to format.</param>
    /// <returns>A human-readable size string, for example <c>1.5 MB</c>.</returns>
    public static string FormatSize(long bytes)
    {
        if (bytes < 0) return "0 B";

        double value = bytes;
        string[] units = ["B", "KB", "MB", "GB", "TB"];
        var i = 0;

        while (value >= 1000 && i < units.Length - 1)
        {
            value /= 1000;
            i++;
        }
        value = Math.Round(value, 2);
        if (value >= 1000 && i < units.Length - 1)
        {
            value /= 1000;
            i++;
        }

        return string.Create(CultureInfo.InvariantCulture, $"{value:0.##} {units[i]}");
    }

    /// <summary>
    /// Formats an exact byte count with thousands separators and invariant culture.
    /// </summary>
    /// <param name="bytes">The byte count to format.</param>
    /// <returns>A string such as <c>1,234 bytes</c>.</returns>
    public static string FormatSizeInBytes(long bytes)
    {
        return
            bytes < 0
                ? "0 bytes"
                : string.Create(CultureInfo.InvariantCulture, $"{bytes:N0} bytes");
    }
}
