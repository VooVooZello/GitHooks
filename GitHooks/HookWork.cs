namespace GitHooks;

using System.ComponentModel;

[Description("проверяет количество задач в статусе «В работе» у коммитера. Если их больше 3 (проверяет в Jira), а текущий коммит с ключом четвёртой задачи, то пуш запрещается.")]
internal class HookWork : HookPreBase
{
    private const string IssuesInProgressJql = "assignee = {0} AND status = \"In Progress\"";

    private string _tasksInProgressString;
    private int _tasksInProgressCount;

    protected override string MessageErrorCause =>
        $"If there are more than {Settings.HookWork.TaskInProgressLimit} tasks in progress, then cannot push on another one";

    protected override string MessageErrorExplain => $"Tasks in progress - {_tasksInProgressString}";

    protected override bool InternalCheck()
    {
        var issues = Jira.GetIssues(string.Format(IssuesInProgressJql, Commit.AuthorName));
        var issuesKeys = issues.Select(it => it.Key).ToList();

        _tasksInProgressString = string.Join(" ", issuesKeys);
        _tasksInProgressCount = issues.Count;

        return Settings.HookDescription.DescriptionSkips.Contains(Commit.Message)
               || issuesKeys.Contains(Commit.Message)
               || _tasksInProgressCount < Settings.HookWork.TaskInProgressLimit;
    }
}