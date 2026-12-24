namespace GitHooks;

using System.ComponentModel;

[Description("проверяет описание (Description) коммита. Пуш разрешается, если описание содержит ключ существующей задачи в Jira (ищет в Jira) или принятые слова.")]
internal class HookDescription : HookPreBase
{
    protected override string MessageErrorCause =>
        "The commit description must contain only one issue key existing in Jira";

    protected override string MessageErrorExplain => $"Commit description is [{Commit.Message}]";

    protected override bool InternalCheck() =>
        Settings.HookDescription.DescriptionSkips.Contains(Commit.Message)
        || Jira.GetIssue(Commit.Message) != null;
}