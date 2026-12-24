namespace GitHooks;

internal static class Commit
{
    internal static bool TrySetData()
    {
        var reader = new StreamReader(Console.OpenStandardInput(), System.Text.Encoding.UTF8);
        string line;

        while ((line = reader.ReadLine()) != null)
        {
#if DEBUG
            Console.Error.WriteLine($"Input line: {line}");
#endif
            var parts = line.Split(' ');

            // Первая проверка на то, что во входной строке 3 части
            if (parts.Length != 3)
            {
                Console.Error.WriteLine($"  Skipping invalid line format: {line}");
                continue;
            }

            var oldHash = parts[0];
            var newHash = parts[1];
            var refName = parts[2];

            // Вторая проверка на то, что хеши имеют корректную длину SHA-1
            if (oldHash.Length != 40 || newHash.Length != 40)
            {
                Console.Error.WriteLine($"  Skipping line: Invalid SHA1 hash length in line: {line}");
                continue;
            }

            // Третья проверка на то, что refName имеет ожидаемый формат (ветка или тег)
            if (!refName.StartsWith("refs/heads/") && !refName.StartsWith("refs/tags/"))
            {
                Console.Error.WriteLine($"  Skipping line: Not a branch or tag reference: {line}");
                continue;
            }

            OldHash = oldHash;
            NewHash = newHash;
            RefName = refName;

            return true;
        }

        return false;
    }

    internal static void PrintData()
    {
        Console.WriteLine("Input data:");
        Console.WriteLine($"    old hash: [{OldHash}]");
        Console.WriteLine($"    new hash: [{NewHash}]");
        Console.WriteLine($"    ref name: [{RefName}]");
    }

    internal static void SetDataAdd()
    {
        AuthorName = Git.GetAuthorName();
        AuthorEmail = Git.GetAuthorEmail();
        Message = Git.GetMessage();
        ChangedFiles = Git.GetChangedFiles();
        ChangedFilesInfos = ChangedFiles.Select(it => new FileInfo(it));
        ChangedFilesString = string.Join(" ", ChangedFiles);
    }

    #region Data

    internal static string OldHash { get; set; }
    internal static string NewHash { get; set; }
    internal static string RefName { get; set; }

    #endregion Data

    #region Additional data

    internal static List<string> ChangedFiles { get; set; }
    internal static IEnumerable<FileInfo> ChangedFilesInfos { get; set; }
    internal static string ChangedFilesString { get; set; }
    internal static string Message { get; set; }
    internal static string AuthorName { get; set; }
    internal static string AuthorEmail { get; set; }

    #endregion Additional data
}