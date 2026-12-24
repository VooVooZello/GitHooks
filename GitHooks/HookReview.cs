namespace GitHooks;

using System.ComponentModel;

[Description("проверяет количество не закрытых ревью у коммитера. Если их больше 15 (проверяет в Jira), то пуш запрещается.")]
internal class HookReview : HookPreBase
{
    private const string IssuesJql =
        "'Дата проведения ревью' IS EMPTY AND Ревьювер = {0} AND status in (Closed, Resolved)";

    private string _issuesForReviewString;
    private int _issuesForReviewCount;

    protected override string MessageErrorCause =>
        $"Pushing with more than {Settings.HookReview.MaxReviews} issues for review is prohibited";

    protected override string MessageErrorExplain =>
        $"{_issuesForReviewCount} Jira issues for review found: {_issuesForReviewString}";

    protected override bool InternalCheck()
    {
        var issues = Jira.GetIssues(string.Format(IssuesJql, Commit.AuthorName));
        _issuesForReviewString = string.Join(" ", issues.Select(it => it.Key));
        _issuesForReviewCount = issues.Count;

        return _issuesForReviewCount <= Settings.HookReview.MaxReviews;
    }
}