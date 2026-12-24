namespace GitHooks;

using System.ComponentModel;

[Description("проверяет роль коммитера в задаче. Если он является автором, исполнителем, вторым разработчиком или ревьювером, то пуш разрешён")]
internal class HookAuthor : HookPreBase
{
    protected override string MessageErrorCause =>
        "Push is only possible if the committer is an author, assigner, reviewer, or second developer";

    protected override bool InternalCheck()
    {
        var issue = Jira.GetIssue(Commit.Message);

#if DEBUG
        Debug();
#endif

        return issue == null
               || IsEquals(issue.Reporter, Commit.AuthorName)
               || issue.Assignee == null
               || IsEquals(issue.Assignee, Commit.AuthorName)
               || IsEquals(issue.GetReviewer(), Commit.AuthorName)
               || IsEquals(issue.GetSecondDeveloper(), Commit.AuthorName);

        bool IsEquals(string s1, string s2) => string.Equals(s1, s2, StringComparison.CurrentCultureIgnoreCase);

        void Debug()
        {
            Message($"issue {issue?.Key ?? "NULL"}");
            Message($"Reporter {issue?.Reporter ?? "NULL"}");
            Message($"Assignee {issue?.Assignee ?? "NULL"}");
            Message($"Reviewer {issue.GetReviewer() ?? "NULL"}");
            Message($"SecondDeveloper {issue.GetSecondDeveloper() ?? "NULL"}");
            Message("");
            Message($"Author {Commit.AuthorName}");
        }
    }
}