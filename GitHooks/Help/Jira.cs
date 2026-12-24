namespace GitHooks;

using Atlassian.Jira;

internal static class Jira
{
    private static Atlassian.Jira.Jira _client;

    internal const string Url = "https://jira.sdk.lan/";

    static Jira() => SetJiraClient();

    internal static bool IsValid() => _client != null;

    internal static Issue GetIssue(string key)
    {
        Issue issue = null;
        try
        {
            issue = _client.Issues.GetIssueAsync(key).Result;
        }
        catch (AggregateException aggregateException)
        {
#if DEBUG
            Message(aggregateException.Message);
#endif
        }

        return issue;
    }

    internal static List<Issue> GetIssues(string jql) => _client.Issues.GetIssuesFromJqlAsync(jql, 100).Result.ToList();

    internal static string GetReviewer(this Issue issue) =>
        issue.GetCustomFieldValue(CustomFields.Reviewer);

    internal static string GetSecondDeveloper(this Issue issue) =>
        issue.GetCustomFieldValue(CustomFields.SecondDeveloper);

    private static string GetCustomFieldValue(this Issue issue, string customFieldName) =>
        issue?.CustomFields[customFieldName]?.Values[0];

    internal static void Update(this Issue issue) => _client.Issues.UpdateIssueAsync(issue).Wait();

    private static void SetJiraClient()
    {
        var jiraConfig = Path.Combine(Configuration.ConfigsPath, Settings.Jira.ConfigName);
        if (!File.Exists(jiraConfig))
        {
            Message($"{jiraConfig} not found");
        }

        var dict = File.ReadAllLines(jiraConfig)
            .ToDictionary(it => it.Split(':')[0], it => it.Split(':')[1]);

        var username = dict["username"];
        var password = dict["password"];
        _client = Atlassian.Jira.Jira.CreateRestClient(Url, username, password);
    }

    private static void Message(string message)
    {
        if (message != null)
        {
            Console.WriteLine($"[Jira] {message}");
        }
    }

    private static class CustomFields
    {
        internal const string Reviewer = "Ревьювер";
        internal const string SecondDeveloper = "Второй разработчик";
    }
}