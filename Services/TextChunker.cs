using System.Text;

namespace RagServer.Services;

/// <summary>
/// Splits long text into overlapping windows, preferring paragraph and sentence boundaries.
/// </summary>
public static class TextChunker
{
    public static IEnumerable<string> Split(string text, int size, int overlap)
    {
        if (size <= 0)
            throw new ArgumentOutOfRangeException(nameof(size));

        overlap = Math.Clamp(overlap, 0, size / 2);
        var normalized = Normalize(text);

        var position = 0;
        while (position < normalized.Length)
        {
            var remaining = normalized.Length - position;
            if (remaining <= size)
            {
                yield return normalized[position..].Trim();
                yield break;
            }

            var end = FindBoundary(normalized, position, size);
            var piece = normalized[position..end].Trim();
            if (piece.Length > 0)
                yield return piece;

            var next = end - overlap;
            position = next > position ? next : end;
        }
    }

    private static int FindBoundary(string text, int start, int size)
    {
        var limit = Math.Min(start + size, text.Length);
        var floor = start + (size / 2);

        foreach (var separator in (ReadOnlySpan<string>)["\n\n", "\n", ". ", "! ", "? ", "; ", " "])
        {
            var index = text.LastIndexOf(separator, limit - 1, limit - floor, StringComparison.Ordinal);
            if (index > floor)
                return index + separator.Length;
        }

        return limit;
    }

    private static string Normalize(string text)
    {
        var builder = new StringBuilder(text.Length);
        var lastWasSpace = false;

        foreach (var ch in text.Replace("\r\n", "\n").Replace('\r', '\n'))
        {
            if (ch == '\n')
            {
                if (builder.Length > 0 && !lastWasSpace)
                {
                    builder.Append('\n');
                    lastWasSpace = true;
                }
                continue;
            }

            if (char.IsWhiteSpace(ch))
            {
                if (!lastWasSpace)
                {
                    builder.Append(' ');
                    lastWasSpace = true;
                }
                continue;
            }

            builder.Append(ch);
            lastWasSpace = false;
        }

        return builder.ToString().Trim();
    }
}