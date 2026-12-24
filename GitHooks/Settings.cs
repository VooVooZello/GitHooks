namespace GitHooks;

internal static class Settings
{
    internal static class Jira
    {
        internal const string ConfigName = "jira.config";
    }

    internal static class HookConfigs
    {
        internal static readonly List<string> UnmodifiableFiles =
        [
            "app.config",
            "web.config",
            ".gitignore"
        ];

        internal static readonly List<string> UnmodifiableExtensions =
        [
            ".yaml",
            ".yml"
        ];
    }

    internal static class HookReview
    {
        internal const int MaxReviews = 15;
    }

    internal static class HookDescription
    {
        internal static readonly List<string> DescriptionSkips =
        [
            "up",
            "translation",
            "backed out changeset",
            "merge",
            "release",
            "removed tag",
            "update packages",
            "added tag",
            "automerge",
            "start version",
            "close"
        ];
    }
    
    internal static class HookWork
    {
        internal const int TaskInProgressLimit = 3;
    }
}