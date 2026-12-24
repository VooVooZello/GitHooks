// RepoIgnoreHooks.json
// [
//   {
//      "Repo": "Repo1",
//      "Hooks": [
//      "Hook1",
//      "Hook2"
//      ]
//   }, - для Repo1 отключены хуки Hook1 и Hook2
//   {
//      "Repo": "Repo3"
//   }, - для Repo3 отключены все хуки
//   {
//      "Hooks": [
//      "Hook3",
//      "Hook4"
//      ]
//   }, - хуки  Hook3 и Hook4 отключены для всех репозиториев
// ]

// ssh razrab@GitTeam "/opt/giteaHooks/GitHooks --item Repo1:Hook1"
// /opt/giteaHooks/GitHooks -i Repo2:

namespace GitHooks;

using System.Text.Json;
using System.Text.Json.Serialization;

internal static class Configuration
{
    internal static readonly string ConfigsPath = OperatingSystem.IsWindows() ? "D:/" : "/opt/giteaHooks/";
    internal static readonly string ConfigNameRepoIgnoreHooks = ConfigsPath + "RepoIgnoreHooks.json";
    private static List<RepoIgnoreHooks> _ignores;

    internal static IEnumerable<T> WithoutIgnored<T>(this IEnumerable<T> hookBases) where T : HookBase
    {
        if (_ignores.Any(it =>
                string.Equals(it.Repo, Global.RepoName, StringComparison.CurrentCultureIgnoreCase) && it.Hooks == null))
        {
            return [];
        }

        var ignore = _ignores
            .Where(it =>
                it.Repo == null ||
                string.Equals(it.Repo, Global.RepoName, StringComparison.CurrentCultureIgnoreCase))
            .SelectMany(it => it.Hooks.Select(s => s.ToLower()));

        return hookBases.Where(it => !ignore.Contains(it.Name.ToLower()));
    }

    internal static string Read()
    {
        if (!File.Exists(ConfigNameRepoIgnoreHooks))
        {
            _ignores = [];
            return null;
        }

        var json = File.ReadAllText(ConfigNameRepoIgnoreHooks);
        _ignores = JsonSerializer.Deserialize<List<RepoIgnoreHooks>>(json);
        return json;
    }

    internal static void Print()
    {
        var config = Read();

        Console.WriteLine("JSON");
        Console.WriteLine(config);

        Console.WriteLine("HUMAN");
        foreach (var ignore in _ignores)
        {
            Console.WriteLine(
                $"{ignore.Repo ?? "all"}: {(ignore.Hooks != null ? string.Join(", ", ignore.Hooks) : "all")}");
        }
    }

    internal static void Edit(string item, Arguments.Actions action)
    {
        var itemArray = item.Split(':');
        var repo = itemArray[0];
        var hooks = itemArray[1].Split(',').Select(it => it.Trim()).ToList();

        var editType = GetEditType();

        Console.WriteLine("Config before edit:");
        Print();

        var isChanged = false;

        switch (action)
        {
            case Arguments.Actions.Add:
            {
                isChanged = ConfigAddItem(editType, repo, hooks);
                break;
            }
            case Arguments.Actions.Remove:
            {
                isChanged = ConfigRemoveItem(editType, repo, hooks);
                break;
            }
            default:
            {
                throw new ArgumentOutOfRangeException();
            }
        }

        if (isChanged)
        {
            Save();
            Console.WriteLine("Config after edit:");
            Print();
        }
        else
        {
            Console.WriteLine("Config has not changed");
        }

        return;

        EditTypes GetEditType() =>
            repo == string.Empty
                ? EditTypes.GlobalHooks
                : hooks.First() == string.Empty
                    ? EditTypes.GlobalRepo
                    : EditTypes.Local;
    }

    private static void Save()
    {
        _ignores = Order();
        var configJsonString =
            JsonSerializer.Serialize(CompleteOnly(), new JsonSerializerOptions { WriteIndented = true });
        File.Delete(ConfigNameRepoIgnoreHooks);
        File.WriteAllText(ConfigNameRepoIgnoreHooks, configJsonString);

        return;

        List<RepoIgnoreHooks> Order() => _ignores
            .OrderByDescending(it => it.Repo == null)
            .ThenByDescending(it => it.Hooks == null)
            .ToList();

        IEnumerable<RepoIgnoreHooks> CompleteOnly() => _ignores.Where(it => it.IsComplete());
    }

    private static bool ConfigAddItem(EditTypes editType, string repo, List<string> hooks)
    {
        switch (editType)
        {
            // repo:[hook]
            case EditTypes.Local:
            {
                var itemRepo = _ignores.SingleOrDefault(it => it.Repo == repo);

                if (itemRepo == null)
                {
                    Console.WriteLine($"Hooks {string.Join(" ", hooks)} will be added as ignored for repo {repo}");
                    _ignores.Add(new RepoIgnoreHooks
                    {
                        Repo = repo,
                        Hooks = hooks
                    });

                    return true;
                }

                if (itemRepo.Hooks == null)
                {
                    Console.WriteLine($"For repo {repo} all hooks are already ignored");
                    return false;
                }

                var globalHooksIgnores = _ignores
                    .Where(it => it.Repo == null)
                    .SelectMany(it => it.Hooks)
                    .ToList();

                var areAlreadyIgnoredForAll = hooks
                    .Where(it => globalHooksIgnores.Contains(it))
                    .ToList();

                if (areAlreadyIgnoredForAll.Count != 0)
                {
                    Console.WriteLine($"Hooks {areAlreadyIgnoredForAll} are already ignored for all repo");
                }

                var newHooks = new List<string>();
                foreach (var hook in hooks.Where(it => !globalHooksIgnores.Contains(it)))
                {
                    if (itemRepo.Hooks.Contains(hook))
                    {
                        Console.WriteLine($"Hook {hook} is already ignored for repo {repo}");
                        continue;
                    }

                    Console.WriteLine($"Hook {hook} will be added as ignored for repo {repo}");
                    newHooks.Add(hook);
                }

                _ignores.Single(it => it.Repo == repo).Hooks.AddRange(hooks);

                return newHooks.Count != 0;
            }
            // repo:
            case EditTypes.GlobalRepo:
            {
                var itemRepo = _ignores.SingleOrDefault(it => it.Repo == repo);

                if (itemRepo == null)
                {
                    Console.WriteLine($"Repo {repo} will be added to ignored");
                    _ignores.Add(new RepoIgnoreHooks { Repo = repo });

                    return true;
                }

                if (itemRepo.Hooks == null)
                {
                    Console.WriteLine($"For repo {repo} all hooks are already ignored");
                    return false;
                }

                Console.WriteLine(
                    $"Instead of ignoring hooks {string.Join(" ", itemRepo.Hooks)}, repo {repo} will be added to ignored");

                _ignores.Single(it => it.Repo == repo).Hooks = null;

                return true;
            }
            // :[hook]
            case EditTypes.GlobalHooks:
            {
                var itemGlobalHooks = _ignores.Where(it => it.Repo == null).ToList();

                if (itemGlobalHooks.Count == 0)
                {
                    Console.WriteLine($"Hooks {string.Join(", ", hooks)} will be added as ignored for all repo");
                    _ignores.Add(new RepoIgnoreHooks
                    {
                        Hooks = hooks.ToList()
                    });

                    return true;
                }

                var globalHooksIgnores = _ignores
                    .Where(it => it.Repo == null)
                    .SelectMany(it => it.Hooks)
                    .ToList();

                var wereThereChanges = false;
                foreach (var hook in hooks)
                {
                    if (globalHooksIgnores.Contains(hook))
                    {
                        Console.WriteLine($"Hook {hook} is already ignored for all repo");
                        continue;
                    }

                    Console.WriteLine($"Hook {hook} will be added as ignored for all repo");

                    var globalHooksItem = _ignores.Where(it => it.Repo == null).ToList();

                    if (globalHooksItem.Count != 0)
                    {
                        globalHooksItem.First().Hooks.Add(hook);
                    }
                    else
                    {
                        _ignores.Add(new RepoIgnoreHooks
                        {
                            Hooks = [hook]
                        });

                        wereThereChanges = true;
                    }
                }

                return wereThereChanges;
            }
            default:
            {
                throw new ArgumentOutOfRangeException(nameof(editType), editType, null);
            }
        }
    }

    private static bool ConfigRemoveItem(EditTypes editType, string repo, List<string> hooks)
    {
        var itemRepo = _ignores.SingleOrDefault(it => it.Repo == repo);

        switch (editType)
        {
            // repo:[hook]
            case EditTypes.Local: // удаление заданных хуков из списка игнорируемых
            {
                if (itemRepo != null)
                {
                    return itemRepo.Hooks == null
                        ? TryDeleteHooksFromRepoItemGlobal(itemRepo, hooks)
                        : TryDeleteHooksFromRepoItemSome(itemRepo, hooks);
                }

                // если нет записи Repo1 выходим
                Console.WriteLine($"Entry for repo [{repo}] in config {ConfigNameRepoIgnoreHooks} not found");

                return false;
            }
            // repo:
            case EditTypes.GlobalRepo: // удаление всех хуков из списка игнорируемых для заданного репо
            {
                return TryDeleteRepoItem(itemRepo);
            }
            // :[hook]
            case EditTypes.GlobalHooks: // удаление заданных хуков из всех списков игнорирования. Для всех репозиториев
            {
                var wereThereChanges = false;

                var targetItems = _ignores
                    .Where(it => hooks
                        .Any(a => it.Hooks.Contains(a)))
                    .ToList();

                if (targetItems.Count == 0)
                {
                    Console.WriteLine($"Entries for hooks {string.Join(" ", hooks)} not found");
                }

                // в записях, где присутствуют хуки из списка чистим
                foreach (var targetItem in targetItems)
                {
                    wereThereChanges = TryDeleteHooksFromRepoItemSome(targetItem, hooks);
                }

                var nullItems = _ignores
                    .Where(it => it.Hooks == null)
                    .ToList();

                if (nullItems.Count == 0)
                {
                    Console.WriteLine("Entries for ignore all hooks not found");
                }

                // в записях отключения всех хуков (Hooks = null)
                foreach (var targetItem in nullItems)
                {
                    wereThereChanges = TryDeleteHooksFromRepoItemGlobal(targetItem, hooks);
                }

                return wereThereChanges;
            }
            default:
            {
                throw new ArgumentOutOfRangeException(nameof(editType), editType, null);
            }
        }

        bool TryDeleteRepoItem(RepoIgnoreHooks repoIgnoreHooks)
        {
            if (itemRepo == null)
            {
                // если нет записи Repo1 выходим
                Console.WriteLine(
                    $"Entry for repo [{repoIgnoreHooks}] in config {ConfigNameRepoIgnoreHooks} not found");

                return false;
            }

            // если есть запись для Repo1. Любая. Удаляем
            Console.WriteLine($"Entry for repo {repoIgnoreHooks} will be deleted");
            _ignores = _ignores.Where(it => it.Repo != repoIgnoreHooks.Repo).ToList();

            return true;
        }

        bool TryDeleteHooksFromRepoItemGlobal(RepoIgnoreHooks repoIgnoreHooks, List<string> hooksForDelete)
        {
            // если есть запись Repo1 с отменой всех хуков,
            //   то получаем список всех хуков, из них вычитаем заданные и переписываем запись Repo1
            var allHooks = HookBase.AllHooksNames();
            var newHooks = allHooks.Except(hooksForDelete).ToList();

            if (newHooks.Count == 0)
            {
                // если после этого список пуст, то удаляем запись
                Console.WriteLine(
                    $"Ignored hooks list is empty. Entry for repo {repoIgnoreHooks.Repo} will be deleted");
                _ignores = _ignores.Where(it => it.Repo != repoIgnoreHooks.Repo).ToList();

                return true;
            }

            Console.WriteLine($"New ignored hooks list for repo {repoIgnoreHooks.Repo} - {string.Join(" ", newHooks)}");
            repoIgnoreHooks.Hooks = newHooks;

            return true;
        }

        bool TryDeleteHooksFromRepoItemSome(RepoIgnoreHooks repoIgnoreHooks, List<string> hooksForDelete)
        {
            // если есть запись Repo1 с отменой некоторых хуков
            //   то удаляем из списка заданные хуки
            hooksForDelete.ForEach(it => repoIgnoreHooks.Hooks.Remove(it));

            Console.WriteLine(
                $"New ignored hooks list for repo {repoIgnoreHooks.Repo} - [{string.Join(" ", repoIgnoreHooks.Hooks)}]");

            if (repoIgnoreHooks.Hooks.Count == 0)
            {
                // если после этого список пуст, то удаляем запись
                Console.WriteLine(
                    $"Ignored hooks list is empty. Entry for repo {repoIgnoreHooks.Repo} will be deleted");
                _ignores = _ignores.Where(it => it.Repo != repoIgnoreHooks.Repo).ToList();
            }

            return true;
        }
    }

    /// <summary> RepoIgnoreHooks.json </summary>
    internal class RepoIgnoreHooks
    {
        private List<string> _hooks;

        [JsonInclude]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        internal string Repo { get; set; }

        [JsonInclude]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        internal List<string> Hooks
        {
            get => _hooks;
            set
            {
                if (value == null || value.Count == 0)
                {
                    _hooks = null; // чтобы json serializer не записывал пустые массивы
                }
                else
                {
                    _hooks = value;
                }
            }
        }

        // Запись корректна, если значения есть в Repo или в Hooks
        internal bool IsComplete() => Repo != null ||
                                      (Hooks != null &&
                                       Hooks.Count != 0);
    }

    private enum EditTypes
    {
        Local,
        GlobalRepo,
        GlobalHooks
    }

    internal static void CreateTestRepoIgnoreHooksConfig()
    {
        _ignores =
        [
            new RepoIgnoreHooks
            {
                Repo = "Repo1",
                Hooks = ["Hook1", "Hook2"]
            },

            new RepoIgnoreHooks
            {
                Repo = "Repo2",
                Hooks = ["Hook3"]
            },

            new RepoIgnoreHooks
            {
                Repo = "Repo3"
            },

            new RepoIgnoreHooks
            {
                Hooks = ["Hook1", "Hook2"]
            },

            new RepoIgnoreHooks
            {
                Hooks = null
            },

            new RepoIgnoreHooks
            {
                Repo = "Repo5",
                Hooks = []
            }
        ];

        Save();
    }
}