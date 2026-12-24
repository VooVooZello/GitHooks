namespace GitHooks;

using System.Reflection;

internal static class App
{
    internal static void Version()
    {
        var assembly = Assembly.GetEntryAssembly();
        var assemblyName = assembly.GetName();
        var version = assemblyName.Version;

        Console.WriteLine($"{assemblyName.Name} {version.Major}.{version.Minor}.{version.Build}");
    }

    internal static void Info()
    {
        // Общий хук, который мы запускаем для всех репозиториев
        var exeFileFullPath = Path.GetFullPath(Environment.ProcessPath);

        // Git-hook оболочка, из которой мы запускаем общий хук exeFile
        // ./hooks/pre-receive.d/pre-receive
        var lastCommandPath = Environment.GetEnvironmentVariable("_");
#if DEBUG
        if (OperatingSystem.IsWindows())
        {
            lastCommandPath = "DEBUG";
        }
#endif
        var repoPath = Environment.CurrentDirectory;
        var shellFullPathString = Path.Combine(repoPath, lastCommandPath?.Replace("./", "") ?? "?");

        Global.RepoName = GetRepoName();
        Global.GitHookType = GetGitHookType();
#if DEBUG
        Console.WriteLine($"    Executing file: [{exeFileFullPath}]");
        Console.WriteLine($"    From shell: [{shellFullPathString}]");
        Console.WriteLine($"    Repo: [{Global.RepoName}]");
        Console.WriteLine($"    Git hook: [{Global.GitHookType}]");
#endif
        return;

        string GetRepoName()
        {
            var repoName = new FileInfo(repoPath).Name;

            if (repoName.EndsWith(".git"))
            {
                repoName = repoName.Replace(".git", string.Empty);
            }

            return repoName;
        }

        HookBase.HookTypes GetGitHookType()
        {
            var gitHook = new FileInfo(lastCommandPath).Directory.Name;

            if (gitHook.EndsWith(".d"))
            {
                gitHook = gitHook.Replace(".d", string.Empty);
            }

            return gitHook switch
            {
                "pre-receive" => HookBase.HookTypes.PreReceive,
                "post-receive" => HookBase.HookTypes.PostReceive,
                _ => throw new Exception("Unable to determine hook type")
            };
        }
    }
}