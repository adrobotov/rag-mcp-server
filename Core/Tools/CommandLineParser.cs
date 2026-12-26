using System.Text;

namespace RagServer.Tools;

/// <summary>
/// Utility for parsing command line arguments with support for quoted strings.
/// </summary>
public static class CommandLineParser
{
    /// <summary>
    /// Parses a command line string into an array of arguments, handling quoted strings.
    /// </summary>
    public static string[] Parse(string commandLine)
    {
        if (string.IsNullOrWhiteSpace(commandLine))
            return [];

        var parts = new List<string>();
        var current = new StringBuilder();
        var inQuotes = false;
        var quoteChar = '"';

        foreach (var c in commandLine)
        {
            if (c == quoteChar)
            {
                inQuotes = !inQuotes;
            }
            else if (char.IsWhiteSpace(c) && !inQuotes)
            {
                if (current.Length > 0)
                {
                    parts.Add(current.ToString());
                    current.Clear();
                }
            }
            else
            {
                current.Append(c);
            }
        }

        if (current.Length > 0)
            parts.Add(current.ToString());

        return parts.ToArray();
    }
}