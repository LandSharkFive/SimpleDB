using System.Text;

namespace SimpleDB;

public static class FileUtil
{
    /// <summary>Appends a single record line to an unsorted file.</summary>
    public static void AppendLine(string path, string line)
    {
        using var writer = new StreamWriter(path, append: true, Encoding.UTF8);
        writer.WriteLine(line);
    }

    /// <summary>Appends a record if its ID is not already present (unless duplicates are allowed).</summary>
    public static bool InsertById(string path, string id, string line, bool allowDuplicate = false, string headerLine = "")
    {
        if (!File.Exists(path))
        {
            using var writer = new StreamWriter(path, append: false, Encoding.UTF8);
            writer.WriteLine(headerLine);
            writer.WriteLine(line);
            return true;
        }

        if (!allowDuplicate && FindById(path, id))
        {
            return false;
        }

        AppendLine(path, line);
        return true;
    }

    /// <summary>Updates matching rows in place or appends the record if no match exists.</summary>
    public static void ReplaceById(string path, string id, string line)
    {
        if (!File.Exists(path))
        {
            AppendLine(path, line);
            return;
        }

        bool found = false;
        RewriteFile(
            path,
            (currentLine, writer) =>
            {
                if (string.Equals(GetId(currentLine), id, StringComparison.Ordinal))
                {
                    writer.WriteLine(line);
                    found = true;
                }
                else
                {
                    writer.WriteLine(currentLine);
                }
            },
            onComplete: writer =>
            {
                if (!found)
                {
                    writer.WriteLine(line);
                }
            });
    }

    /// <summary>Updates specified pipe-delimited columns for all rows matching ID.</summary>
    public static void UpdateById(string path, string id, int[] columns, string[] values)
    {
        if (!File.Exists(path))
        {
            return;
        }

        RewriteFile(path, (currentLine, writer) =>
        {
            if (string.Equals(GetId(currentLine), id, StringComparison.Ordinal))
            {
                writer.WriteLine(ReplaceFields(currentLine, columns, values));
            }
            else
            {
                writer.WriteLine(currentLine);
            }
        });
    }

    /// <summary>Deletes all rows matching ID.</summary>
    public static void DeleteById(string path, string id)
    {
        if (!File.Exists(path))
        {
            return;
        }

        RewriteFile(path, (currentLine, writer) =>
        {
            if (!string.Equals(GetId(currentLine), id, StringComparison.Ordinal))
            {
                writer.WriteLine(currentLine);
            }
        });
    }

    /// <summary>Replaces specified column values in a pipe-delimited row.</summary>
    public static string ReplaceFields(string input, int[] columns, string[] values)
    {
        if (columns.Length != values.Length)
        {
            throw new ArgumentException("Columns and values arrays must have matching lengths.");
        }

        string[] f = input.Split('|');
        for (int i = 0; i < columns.Length; i++)
        {
            int col = columns[i];
            if (col < 0 || col >= f.Length)
            {
                throw new ArgumentOutOfRangeException(nameof(columns), $"Column {col} is out of range.");
            }

            f[col] = values[i];
        }

        return string.Join('|', f);
    }

    /// <summary>Returns the total number of lines in a file.</summary>
    public static int GetCount(string path)
    {
        if (!File.Exists(path))
        {
            return 0;
        }

        using var reader = new StreamReader(path, Encoding.UTF8);
        if (reader.ReadLine() is null)
        {
            return 0; // Empty file
        }

        int count = 0;
        while (reader.ReadLine() is not null)
        {
            count++;
        }

        return count;
    }

    /// <summary>Returns true if any row has a matching ID.</summary>
    public static bool FindById(string path, string id) =>
        FindLineById(path, id) != null;

    /// <summary>Returns the first full row matching ID, or null if not found.</summary>
    public static string? FindLineById(string path, string id)
    {
        if (!File.Exists(path))
        {
            return null;
        }

        using var reader = new StreamReader(path, Encoding.UTF8);
        reader.ReadLine();  // Skip Header Line
        while (reader.ReadLine() is { } line)
        {
            if (string.Equals(GetId(line), id, StringComparison.Ordinal))
            {
                return line;
            }
        }

        return null;
    }

    /// <summary>Extracts the leading ID before the first pipe delimiter.</summary>
    public static string GetId(string input)
    {
        int sep = input.IndexOf('|');
        return sep >= 0 ? input[..sep] : input;
    }

    /// <summary>Returns the value at a zero-based column index, or empty string if out of range.</summary>
    public static string GetColumn(string input, int column)
    {
        if (column < 0)
        {
            return string.Empty;
        }

        string[] f = input.Split('|');
        return column < f.Length ? f[column] : string.Empty;
    }

    /// <summary>Returns true if any row has a trimmed column value equal to target.</summary>
    public static bool SearchByColumn(string path, string target, int column)
    {
        if (!File.Exists(path) || column < 0)
        {
            return false;
        }

        using var reader = new StreamReader(path, Encoding.UTF8);
        reader.ReadLine();  // Skip Header Line
        while (reader.ReadLine() is { } line)
        {
            string[] f = line.Split('|');
            if (column < f.Length && string.Equals(f[column].Trim(), target, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Writes all rows matching ID to outputFile.</summary>
    public static void SelectById(string inputFile, string outputFile, string id)
    {
        if (!File.Exists(inputFile))
        {
            return;
        }

        using var reader = new StreamReader(inputFile, Encoding.UTF8);
        using var writer = new StreamWriter(outputFile, append: false, Encoding.UTF8);
        reader.ReadLine();  // Skip Header Line
        while (reader.ReadLine() is { } line)
        {
            if (string.Equals(GetId(line), id, StringComparison.Ordinal))
            {
                writer.WriteLine(line);
            }
        }
    }

    /// <summary>Writes all rows with a matching trimmed column value to outputFile.</summary>
    public static void SelectByColumn(string inputFile, string outputFile, string target, int column)
    {
        if (!File.Exists(inputFile) || column < 0)
        {
            return;
        }

        using var reader = new StreamReader(inputFile, Encoding.UTF8);
        using var writer = new StreamWriter(outputFile, append: false, Encoding.UTF8);
        reader.ReadLine();  // Skip Header Line
        while (reader.ReadLine() is { } line)
        {
            string[] f = line.Split('|');
            if (column < f.Length && string.Equals(f[column].Trim(), target, StringComparison.Ordinal))
            {
                writer.WriteLine(line);
            }
        }
    }

    /// <summary>Projects selected columns into outputFile.</summary>
    public static void ExtractColumns(string inputFile, string outputFile, int[] columns)
    {
        if (!File.Exists(inputFile))
        {
            return;
        }

        using var reader = new StreamReader(inputFile, Encoding.UTF8);
        using var writer = new StreamWriter(outputFile, append: false, Encoding.UTF8);
        var sb = new StringBuilder();
        reader.ReadLine();  // Skip Header Line
        while (reader.ReadLine() is { } line)
        {
            sb.Clear();
            for (int i = 0; i < columns.Length; i++)
            {
                if (i > 0)
                {
                    sb.Append('|');
                }

                sb.Append(GetColumn(line, columns[i]));
            }

            writer.WriteLine(sb.ToString());
        }
    }

    /// <summary>Writes sorted distinct string values from a column to outputFile.</summary>
    public static void DistinctByColumn(string inputFile, string outputFile, int column)
    {
        if (!File.Exists(inputFile) || column < 0)
        {
            return;
        }

        var set = new HashSet<string>(StringComparer.Ordinal);
        using var reader = new StreamReader(inputFile, Encoding.UTF8);
        reader.ReadLine();  // Skip Header Line
        while (reader.ReadLine() is { } line)
        {
            string[] f = line.Split('|');
            if (column < f.Length)
            {
                set.Add(f[column]);
            }
        }

        File.WriteAllLines(outputFile, set.Order(StringComparer.Ordinal), Encoding.UTF8);
    }

    /// <summary>Writes sorted distinct integer values from a column to outputFile.</summary>
    public static void DistinctByColumnInt(string inputFile, string outputFile, int column)
    {
        if (!File.Exists(inputFile) || column < 0)
        {
            return;
        }

        var set = new HashSet<int>();
        using var reader = new StreamReader(inputFile, Encoding.UTF8);
        reader.ReadLine();  // Skip Header Line
        while (reader.ReadLine() is { } line)
        {
            string[] f = line.Split('|');
            if (column < f.Length && int.TryParse(f[column].Trim(), out int value))
            {
                set.Add(value);
            }
        }

        File.WriteAllLines(outputFile, set.Order().Select(static n => n.ToString()), Encoding.UTF8);
    }

    /// <summary>Returns the maximum integer value in a column, or 0 if none found.</summary>
    public static int GetMaxInt(string path, int column)
    {
        if (!File.Exists(path) || column < 0)
        {
            return 0;
        }

        int max = 0;
        bool hasValue = false;
        using var reader = new StreamReader(path, Encoding.UTF8);
        reader.ReadLine();  // Skip Header Line
        while (reader.ReadLine() is { } line)
        {
            string[] f = line.Split('|');
            if (column < f.Length && int.TryParse(f[column].Trim(), out int value))
            {
                if (!hasValue || value > max)
                {
                    max = value;
                    hasValue = true;
                }
            }
        }

        return hasValue ? max : 0;
    }

    /// <summary>Returns the maximum 64-bit integer value in a column, or 0 if none found.</summary>
    public static long GetMaxLong(string path, int column)
    {
        if (!File.Exists(path) || column < 0)
        {
            return 0;
        }

        long max = 0;
        bool hasValue = false;
        using var reader = new StreamReader(path, Encoding.UTF8);
        reader.ReadLine();
        while (reader.ReadLine() is { } line)
        {
            string[] f = line.Split('|');
            if (column < f.Length && long.TryParse(f[column].Trim(), out long value))
            {
                if (!hasValue || value > max)
                {
                    max = value;
                    hasValue = true;
                }
            }
        }

        return hasValue ? max : 0;
    }


    /// <summary>
    /// Rewrites a UTF-8 text file safely by streaming its contents into a temporary file in the same
    /// directory and replacing the target file atomically once writing succeeds.
    /// </summary>
    private static void RewriteFile(
        string targetFile,
        Action<string, StreamWriter> processLine,
        Action<StreamWriter>? onComplete = null)
    {
        string dir = Path.GetDirectoryName(Path.GetFullPath(targetFile))!;
        string tempFile = Path.Combine(dir, $".tmp_{Guid.NewGuid():N}.txt");

        StreamReader? reader = null;
        StreamWriter? writer = null;

        try
        {
            reader = new StreamReader(targetFile, Encoding.UTF8);
            writer = new StreamWriter(tempFile, append: false, Encoding.UTF8);

            if (reader.ReadLine() is { } header)
            {
                writer.WriteLine(header);
            }

            while (reader.ReadLine() is { } line)
            {
                processLine(line, writer);
            }

            onComplete?.Invoke(writer);
            writer.Flush();
        }
        finally
        {
            reader?.Dispose();
            writer?.Dispose();
        }

        try
        {
            File.Replace(tempFile, targetFile, destinationBackupFileName: null);
        }
        finally
        {
            if (File.Exists(tempFile))
            {
                File.Delete(tempFile);
            }
        }
    }


    /// <summary>
    /// Simple in-memory sort by leading ID for small/moderate files.
    /// Loads rows into memory, deduplicates matching IDs, and writes headerLine plus sorted rows.
    /// Uses numeric order when all non-empty IDs parse as integers; otherwise uses ordinal string order.
    /// </summary>
    public static void SortById(string inputFile, string outputFile, string headerLine)
    {
        if (!File.Exists(inputFile))
        {
            return;
        }

        var rows = new List<(string RawId, string Line)>();
        using var reader = new StreamReader(inputFile, Encoding.UTF8);
        reader.ReadLine();  // Skip Header Line
        while (reader.ReadLine() is { } line)
        {
            rows.Add((GetId(line), line));
        }

        bool allIntIds = rows.Count > 0 && rows.All(static x => int.TryParse(x.RawId.Trim(), out _));

        IEnumerable<string> sorted = allIntIds
            ? rows
                .Select(static x => (Key: int.Parse(x.RawId.Trim()), x.Line))
                .DistinctBy(static x => x.Key)
                .OrderBy(static x => x.Key)
                .Select(static x => x.Line)
            : rows
                .DistinctBy(static x => x.RawId, StringComparer.Ordinal)
                .OrderBy(static x => x.RawId, StringComparer.Ordinal)
                .Select(static x => x.Line);

        using var writer = new StreamWriter(outputFile, append: false, Encoding.UTF8);
        if (!string.IsNullOrEmpty(headerLine))
        {
            writer.WriteLine(headerLine);
        }

        foreach (string row in sorted)
        {
            writer.WriteLine(row);
        }
    }
}