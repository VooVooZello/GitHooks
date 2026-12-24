namespace GitHooks;

using System.ComponentModel;

[Description("проверяет файлы, в которые вносятся изменения. Если это app.config, web.config или файлы с расширениями .yaml, .yml, то пуш запрещён.")]
internal class HookConfigs : HookPreBase
{
    protected override string MessageErrorCause =>
        $"Config files cannot be modified: {string.Join(" ", Settings.HookConfigs.UnmodifiableFiles)} {string.Join(" ", Settings.HookConfigs.UnmodifiableExtensions.Select(it => $"*{it}"))}";

    protected override string MessageErrorExplain => $"Files in changes: {Commit.ChangedFilesString}";

    protected override bool InternalCheck() =>
        !Commit.ChangedFilesInfos
            .Select(it => it.Name)
            .Any(it => Settings.HookConfigs.UnmodifiableFiles.Any(a =>
                a.Equals(it, StringComparison.CurrentCultureIgnoreCase)))
        &&
        !Commit.ChangedFilesInfos
            .Select(it => it.Extension)
            .Any(it => Settings.HookConfigs.UnmodifiableExtensions.Any(a =>
                a.Equals(it, StringComparison.CurrentCultureIgnoreCase)));
}