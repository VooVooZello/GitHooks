namespace GitHooks;

using System.Reflection;
using CommandLineParser.Arguments;

// --item Rep1:HookConfigs,HookDescription,HookReview,HookWork 

public class Arguments
{
    public Arguments(string[] args)
    {
        if (args.Contains("-h") || args.Contains("--help"))
        {
            if (args.Length > 1)
            {
                ThrowWithHelp("The 'Help' flag cannot be combined with other arguments.");
            }

            Action = Actions.Help;
            Console.WriteLine(HelpMessageEn());
            return;
        }

        var parser = new CommandLineParser.CommandLineParser
        {
            ShowUsageOnEmptyCommandline = false
        };
        parser.ExtractArgumentAttributes(this);

        try
        {
            parser.ParseCommandLine(args);
        }
        catch (Exception ex)
        {
            ThrowWithHelp(ex.Message);
        }

        if (HelpRu)
        {
            EnsureSingleFlag(nameof(HelpRu));
            Action = Actions.HelpRu;
            Console.WriteLine(HelpMessageRu());
            return;
        }

        if (Descriptions)
        {
            EnsureSingleFlag(nameof(Descriptions));
            Action = Actions.Descriptions;
            return;
        }

        if (ShowConfig)
        {
            EnsureSingleFlag(nameof(ShowConfig));
            Action = Actions.ShowConfig;
            return;
        }

        if (Version)
        {
            EnsureSingleFlag(nameof(Version));
            Action = Actions.Version;
            return;
        }

        CheckItemValid();

        Action = Remove ? Actions.Remove : Actions.Add;

        Console.WriteLine();
        Console.WriteLine(this);

        return;

        void EnsureSingleFlag(string activeFlagName)
        {
            var activeFlagsCount = new[] { Help, HelpRu, Descriptions, ShowConfig, Remove }.Count(it => it);

            if (activeFlagsCount > 1 || Item != null)
            {
                ThrowWithHelp($"The '{activeFlagName}' flag cannot be combined with other arguments.");
            }
        }

        void ThrowWithHelp(string errorMessage)
        {
            throw new Exception($"{errorMessage}{Environment.NewLine}{Environment.NewLine}{HelpMessageEn()}");
        }

        void CheckItemValid()
        {
            if (string.IsNullOrWhiteSpace(Item))
            {
                ThrowWithHelp("Missing required '--item' ('-i') parameter.");
            }

            if (Item.Count(it => it == ':') != 1)
            {
                ThrowWithHelp($"Invalid 'Item' parameter [{Item}].");
            }

            if (!CheckSplits(Item.Split(':')))
            {
                ThrowWithHelp($"Invalid 'Item' parameter [{Item}].");
            }

            return;

            bool CheckSplits(string[] splits)
            {
                var repo = splits[0];
                var hooksPart = splits[1];

                if (repo == string.Empty && hooksPart == string.Empty)
                {
                    return false;
                }

                if (repo != string.Empty && !IsValidIdentifier(repo))
                {
                    return false;
                }

                if (hooksPart != string.Empty)
                {
                    var hooks = hooksPart.Split(',');
                    if (hooks.Any(hook => !IsValidIdentifier(hook)))
                    {
                        return false;
                    }
                }

                return true;
            }

            bool IsValidIdentifier(string value) =>
                value.Length > 0
                && char.IsLetter(value[0])
                && value[^1] != '-'
                && value.All(ch => char.IsLetterOrDigit(ch) || ch == '-');
        }

        string HelpMessageEn() => """
            GitHooks — utility for managing ignored repository hooks (/opt/giteaHooks/RepoIgnoreHooks.json).

            Usage:
              GitHooks -i <pattern> [-r]
              GitHooks -d | --descriptions
              GitHooks -c | --config
              GitHooks -h | --help
              GitHooks -u | --help-ru

            Options:
              -i, --item <pattern>   Add repository/hook ignore rule to configuration (required unless info flags are used).
              -r, --remove           Remove the specified rule from configuration instead of adding it.
              -d, --descriptions     Show available hooks and their descriptions.
              -c, --config           Show current ignore configuration file (RepoIgnoreHooks.json).
              -h, --help             Show this help message in English.
              -u, --help-ru          Show this help message in Russian.

            Pattern format for '--item':
              '[Repo]:[Hook1][,Hook2,...]' (either Repo or Hook is required)

            Supported formats:
              * Repo-1:Hook1           Specific hook for a specific repo
              * Repo-1:Hook1,Hook2     Multiple hooks for a specific repo
              * Repo-1:                All hooks for a specific repo
              * :Hook1                 Specific hook for all repos
              * :Hook1,Hook2           Multiple hooks for all repos
            """;

        string HelpMessageRu() => """
            GitHooks — утилита для управления игнорированием хуков репозиториев (/opt/giteaHooks/RepoIgnoreHooks.json).

            Использование:
              GitHooks -i <шаблон> [-r]
              GitHooks -d | --descriptions
              GitHooks -c | --config
              GitHooks -h | --help
              GitHooks -u | --help-ru

            Параметры:
              -i, --item <шаблон>    Добавить правило игнорирования в конфигурацию (обязателен, если не указаны информационные флаги).
              -r, --remove           Удалить указанное правило из конфигурации вместо добавления.
              -d, --descriptions     Вывести список доступных хуков и их описания.
              -c, --config           Вывести содержимое текущего файла конфигурации (RepoIgnoreHooks.json).
              -h, --help             Показать справку на английском языке.
              -u, --help-ru          Показать справку на русском языке.

            Формат шаблона для '--item':
              '[Repo]:[Hook1][,Hook2,...]' (обязательно указать либо репозиторий, либо хотя бы один хук)

            Поддерживаемые форматы:
              * Repo-1:Hook1           Выключить один хук для одного репозитория
              * Repo-1:Hook1,Hook2     Выключить несколько хуков для одного репозитория
              * Repo-1:                Выключить все хуки для одного репозитория
              * :Hook1                 Выключить один хук для всех репозиториев
              * :Hook1,Hook2         Выключить несколько хуков для всех репозиториев
            """;
    }

    [ValueArgument(typeof(string), 'i', "item", Optional = true)]
    public string Item { get; set; }

    [SwitchArgument('r', "remove", false)]
    public bool Remove { get; set; }

    [SwitchArgument('d', "descriptions", false)]
    public bool Descriptions { get; set; }

    [SwitchArgument('c', "config", false)]
    public bool ShowConfig { get; set; }

    [SwitchArgument('v', "version", false)]
    public bool Version { get; set; }

    [SwitchArgument('h', "help", false)]
    public bool Help { get; set; }

    [SwitchArgument('u', "help-ru", false)]
    public bool HelpRu { get; set; }

    internal Actions Action { get; set; }

    public override string ToString()
    {
        var propertiesList = GetAllProperties()
            .Where(it => it.GetValue(this) != null)
            .Select(ToSingle);

        return string.Join(Environment.NewLine, propertiesList);

        IEnumerable<PropertyInfo> GetAllProperties() =>
            GetType().GetProperties(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

        string ToSingle(PropertyInfo it) => $"  {it.Name}: [{it.GetValue(this)}]{Environment.NewLine}";
    }

    internal enum Actions
    {
        Add,
        Remove,
        Help,
        HelpRu,
        Descriptions,
        ShowConfig,
        Version
    }
}
