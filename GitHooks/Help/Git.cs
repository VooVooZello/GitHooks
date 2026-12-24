namespace GitHooks;

using System.Diagnostics;
using System.Text;

internal static class Git
{
    internal static string GetMessage() => GetMessage(Commit.NewHash);
    internal static string GetAuthorName() => GetAuthorName(Commit.NewHash);
    internal static string GetAuthorEmail() => GetAuthorEmail(Commit.NewHash);
    internal static List<string> GetChangedFiles() => GetChangedFiles(Commit.OldHash, Commit.NewHash);

    private static string GetMessage(string revHash) => RunGitCommand($"log -1 --pretty=%s {revHash}");
    private static string GetAuthorName(string revHash) => RunGitCommand($"log -1 --pretty=%an {revHash}");
    private static string GetAuthorEmail(string revHash) => RunGitCommand($"log -1 --pretty=%ae {revHash}");

    private static List<string> GetChangedFiles(string oldRevHash, string newRevHash) =>
        RunGitCommand($"diff --name-only {oldRevHash} {newRevHash}")
            .Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries)
            .ToList();

    private static string RunGitCommand(string arguments)
    {
        const string fileName = "git";

#if DEBUG
        Console.WriteLine($"[Debug] {fileName} {arguments}");
#endif

        var startInfo = new ProcessStartInfo
        {
            FileName = fileName,
            Arguments = arguments,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            CreateNoWindow = true,
            StandardOutputEncoding = Encoding.UTF8
        };

        using var process = Process.Start(startInfo);
        var result = process.StandardOutput.ReadToEnd();
        process.WaitForExit();

        if (process.ExitCode != 0)
        {
            Console.WriteLine($"ERROR: {process.ExitCode}");
        }

        return result.Trim();
    }
}