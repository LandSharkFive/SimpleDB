using System.Text;

namespace SimpleDB;

public static class SortUtil
{
    private const int DefaultChunkRows = 100_000;
    private const int DefaultQueueBatchSize = 256;

    /// <summary>
    /// External chunked merge sort for large files that should not be sorted in memory.
    /// Splits data into temporary chunk files (controlled by chunkRows), preserves all rows
    /// including duplicates, and writes headerLine plus sorted rows.
    /// Uses numeric order when all IDs parse as integers; otherwise uses ordinal string order.
    /// </summary>
    public static void MergeSortAuto(string inputFile, string outputFile, string headerLine, int chunkRows = DefaultChunkRows)
    {
        if (!File.Exists(inputFile))
        {
            return;
        }

        bool allIntIds = HasOnlyIntegerIds(inputFile);

        if (allIntIds)
        {
            MergeSortInt(inputFile, outputFile, headerLine, chunkRows);
        }
        else
        {
            MergeSort(inputFile, outputFile, headerLine, chunkRows);
        }
    }


    /// <summary>
    /// Checks whether a UTF-8 file contains at least one data row after the header and every row's
    /// leading ID parses as a 64-bit integer.
    /// </summary>
    private static bool HasOnlyIntegerIds(string path)
    {
        bool sawRow = false;
        using var reader = new StreamReader(path, Encoding.UTF8);
        reader.ReadLine();  // Skip Header Line
        while (reader.ReadLine() is { } line)
        {
            sawRow = true;
            if (!TryParseLongId(GetId(line), out _))
            {
                return false;
            }
        }

        return sawRow;
    }

    /// <summary>External merge sort by leading string ID (ordinal).</summary>
    private static void MergeSort(string inputFile, string outputFile, string headerLine, int chunkRows = DefaultChunkRows)
    {
        MergeSortCore(
            inputFile,
            outputFile,
            headerLine,
            chunkRows,
            static line => GetId(line),
            Comparer<string>.Create(static (a, b) => string.CompareOrdinal(a, b)));
    }


    private static bool TryParseLongId(string rawId, out long id) =>
        long.TryParse(rawId.Trim(), out id);

    /// <summary>External merge sort by leading integer ID.</summary>
    private static void MergeSortInt(string inputFile, string outputFile, string headerLine, int chunkRows = DefaultChunkRows)
    {
        MergeSortCore(
            inputFile,
            outputFile,
            headerLine,
            chunkRows,
            static line => TryParseLongId(GetId(line), out long id) ? id : 0,
            Comparer<long>.Default);
    }

    /// <summary>
    /// Sorts a large UTF-8 file by a extracted key using temporary sorted chunks in the output
    /// file's directory, then merges them into outputFile and cleans up temporary
    /// chunk files.
    /// </summary>
    private static void MergeSortCore<TKey>(
        string inputFile,
        string outputFile,
        string headerLine,
        int chunkRows,
        Func<string, TKey> keySelector,
        IComparer<TKey> comparer) where TKey : notnull
    {
        if (!File.Exists(inputFile))
        {
            return;
        }

        ArgumentOutOfRangeException.ThrowIfLessThan(chunkRows, 1);

        string runId = Guid.NewGuid().ToString("N");
        string workDir = Path.GetDirectoryName(Path.GetFullPath(outputFile))!;
        var chunkFiles = new List<string>();

        try
        {
            SplitIntoSortedChunks(inputFile, workDir, runId, chunkRows, keySelector, comparer, chunkFiles);
            MergeChunks(chunkFiles, outputFile, headerLine, keySelector, comparer);
        }
        finally
        {
            DeleteChunkFiles(chunkFiles);
        }
    }

    /// <summary>
    /// Reads data rows after the header from <paramref name="inputFile"/>, sorts batches of up to
    /// chunkRows" rows by key, and writes each sorted run to a temporary file.
    /// </summary>
    private static void SplitIntoSortedChunks<TKey>(
        string inputFile,
        string workDir,
        string runId,
        int chunkRows,
        Func<string, TKey> keySelector,
        IComparer<TKey> comparer,
        List<string> chunkFiles) where TKey : notnull
    {
        var buffer = new List<(TKey Key, string Line)>(chunkRows);
        int chunkIndex = 0;

        using var reader = new StreamReader(inputFile, Encoding.UTF8);
        reader.ReadLine();  // Skip Header Line
        while (reader.ReadLine() is { } line)
        {
            buffer.Add((keySelector(line), line));
            if (buffer.Count >= chunkRows)
            {
                chunkFiles.Add(WriteSortedChunk(buffer, workDir, runId, ++chunkIndex, comparer));
                buffer.Clear();
            }
        }

        if (buffer.Count > 0)
        {
            chunkFiles.Add(WriteSortedChunk(buffer, workDir, runId, ++chunkIndex, comparer));
            buffer.Clear();
        }
    }

    /// <summary>
    /// Sorts buffer in place by Key and writes each row's Line to
    /// a temporary UTF-8 chunk file.
    /// </summary>
    private static string WriteSortedChunk<TKey>(
        List<(TKey Key, string Line)> buffer,
        string workDir,
        string runId,
        int chunkIndex,
        IComparer<TKey> comparer) where TKey : notnull
    {
        buffer.Sort((a, b) => comparer.Compare(a.Key, b.Key));

        string chunkPath = Path.Combine(workDir, $".sort_{runId}_{chunkIndex:D5}.tmp");
        using var writer = new StreamWriter(chunkPath, append: false, Encoding.UTF8);
        foreach (var item in buffer)
        {
            writer.WriteLine(item.Line);
        }

        return chunkPath;
    }


    /// <summary>
    /// Performs a k-way merge of pre-sorted UTF-8 chunk files into <paramref name="outputFile"/>
    /// using a min-heap keyed by chunk index and buffered per-chunk read queues.
    /// </summary>
    private static void MergeChunks<TKey>(
        List<string> chunkFiles,
        string outputFile,
        string headerLine,
        Func<string, TKey> keySelector,
        IComparer<TKey> comparer) where TKey : notnull
    {
        int n = chunkFiles.Count;
        var readers = new StreamReader?[n];
        var queues = new Queue<(TKey Key, string Line)>?[n];
        var heap = new PriorityQueue<int, TKey>(n, comparer);

        try
        {
            for (int i = 0; i < n; i++)
            {
                readers[i] = new StreamReader(chunkFiles[i], Encoding.UTF8);
                queues[i] = new Queue<(TKey Key, string Line)>(DefaultQueueBatchSize);
                RefillQueue(queues[i]!, readers[i]!, keySelector);

                if (queues[i]!.Count > 0)
                {
                    heap.Enqueue(i, queues[i]!.Peek().Key);
                }
                else
                {
                    queues[i] = null;
                }
            }

            using var writer = new StreamWriter(outputFile, append: false, Encoding.UTF8);
            if (!string.IsNullOrEmpty(headerLine))
            {
                writer.WriteLine(headerLine);
            }

            while (heap.TryDequeue(out int bestIndex, out _))
            {
                var chosenQueue = queues[bestIndex]!;
                writer.WriteLine(chosenQueue.Dequeue().Line);

                if (chosenQueue.Count == 0)
                {
                    RefillQueue(chosenQueue, readers[bestIndex]!, keySelector);
                }

                if (chosenQueue.Count > 0)
                {
                    heap.Enqueue(bestIndex, chosenQueue.Peek().Key);
                }
                else
                {
                    queues[bestIndex] = null;
                }
            }
        }
        finally
        {
            for (int i = 0; i < n; i++)
            {
                readers[i]?.Dispose();
            }
        }
    }


    /// <summary>
    /// Reads up to DefaultQueueBatchSize lines from reader and enqueues
    /// their extracted keys and raw lines into queue.
    /// </summary>
    private static void RefillQueue<TKey>(
        Queue<(TKey Key, string Line)> queue,
        StreamReader reader,
        Func<string, TKey> keySelector) where TKey : notnull
    {
        for (int i = 0; i < DefaultQueueBatchSize; i++)
        {
            string? line = reader.ReadLine();
            if (line is null)
            {
                break;
            }

            queue.Enqueue((keySelector(line), line));
        }
    }

    /// <summary>
    /// Deletes temporary chunk files created during external sorting, ignoring errors when a file
    /// cannot be removed.
    /// </summary>
    private static void DeleteChunkFiles(List<string> chunkFiles)
    {
        foreach (string path in chunkFiles)
        {
            try
            {
                if (File.Exists(path))
                {
                    File.Delete(path);
                }
            }
            catch
            {
                // Ignore cleanup errors on already-removed temp files.
            }
        }
    }


    private static string GetId(string line)
    {
        int sep = line.IndexOf('|');
        return sep >= 0 ? line[..sep] : line;
    }
}