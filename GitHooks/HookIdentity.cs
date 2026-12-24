namespace GitHooks;

using System.ComponentModel;

[Description("проверяет соответствие имени и email автора коммита учётной записи пользователя, выполняющего пуш. Если данные не совпадают с профилем в Gitea/LDAP, то пуш запрещается.")]
internal class HookIdentity : HookPreBase
{
    // Значения из профиля текущего авторизованного пользователя в Gitea (синхронизированы с AD/LDAP)
    private string _pusherName;
    private string _pusherEmail;

    protected override string MessageErrorCause =>
        "Commit author name or email does not match your Gitea/LDAP account";

    protected override string MessageErrorExplain =>
        $"Expected: '{_pusherName} <{_pusherEmail}>', but commit has: '{Commit.AuthorName} <{Commit.AuthorEmail}>'. " +
        $"Run: git config --global user.name \"{_pusherName}\" && git config --global user.email \"{_pusherEmail}\"";

    protected override bool InternalCheck()
    {
        // Gitea перед запуском процесса хука сама записывает в переменные окружения
        // логин и основной email того пользователя, который выполняет git push.
        // Эти данные Gitea берет из своей БД (куда они попадают из AD при входе/синхронизации по LDAP).
        _pusherName = Environment.GetEnvironmentVariable("GITEA_PUSHER_NAME");
        _pusherEmail = Environment.GetEnvironmentVariable("GITEA_PUSHER_EMAIL");

        // Если переменные окружения Gitea не заданы (например, при локальной отладке хука вне Gitea),
        // пропускаем проверку, чтобы не ломать тестовые прогоны.
        if (string.IsNullOrWhiteSpace(_pusherName) || string.IsNullOrWhiteSpace(_pusherEmail))
            return true;

        // Commit.AuthorName и Commit.AuthorEmail извлекаются на сервере из заголовка самого объекта коммита,
        // который прилетел в git push. В сам коммит эти значения были записаны на машине разработчика
        // в момент выполнения git commit (из его локального .git/config или глобального ~/.gitconfig).
        var isNameValid = string.Equals(_pusherName, Commit.AuthorName, StringComparison.OrdinalIgnoreCase);
        var isEmailValid = string.Equals(_pusherEmail, Commit.AuthorEmail, StringComparison.OrdinalIgnoreCase);

        return isNameValid && isEmailValid;
    }
}
