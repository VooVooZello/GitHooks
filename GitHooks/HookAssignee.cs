namespace GitHooks;

using System.ComponentModel;

[Description("назначает коммитера исполнителем задачи в Jira, по которой происходит пуш.")]
internal class HookAssignee : HookPostBase
{
    protected override string InternalProcess()
    {
        var issue = Jira.GetIssue(Commit.Message);
        if (issue == null)
        {
            return $"Issue not found by message [{Commit.Message}]";
        }

        if (issue.Assignee != null)
        {
            return $"Issue {issue.Key} already assignee to {issue.Assignee}";
        }

        issue.Assignee = Commit.AuthorName;
        issue.Update();

        return $"Issue {issue.Key} was assigned to {issue.Assignee}";
    }
}