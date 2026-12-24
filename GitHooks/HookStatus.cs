namespace GitHooks;

using System.ComponentModel;

// [Description("переводит задачу Jira, по которой происходит коммит, в статус «В работе».")]
internal class HookStatus : HookPostBase
{
    private const string ActionToWorkId = "51";

    protected override string InternalProcess()
    {
        var issue = Jira.GetIssue(Commit.Message);
        if (issue == null)
        {
            return $"Issue not found by message [{Commit.Message}]";
        }
#if DEBUG
        Message($"Status {issue.Status}");
        Message($"Status Id {issue.Status.Id}");
        Message($"Status Name {issue.Status.Name}");
#endif
        if (string.Equals(issue.Status.Name, "В работе", StringComparison.CurrentCultureIgnoreCase))
        {
            return $"Issue status already is {issue.Status.Name}";
        }

        issue.WorkflowTransitionAsync(ActionToWorkId);
        issue.Update();

        issue = Jira.GetIssue(Commit.Message); // здесь необходимо переполучить задачу новым запросом, а то не видно изменений. И именно поэтому нельзя держать один раз полученную задачу для использования её всеми хуками
#if DEBUG
        Message($"Status {issue.Status}");
        Message($"Status Id {issue.Status.Id}");
        Message($"Status Name {issue.Status.Name}");
#endif
        return $"Status of issue {issue.Key} was set to {issue.Status.Name}";
    }
}