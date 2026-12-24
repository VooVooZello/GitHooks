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
//   }, - хуки Hook3 и Hook4 отключены для всех репозиториев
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
    private static List<RepoIgnoreHooks> _ignores = [];

    internal static IEnumerable<T> WithoutIgnored<T>(this IEnumerable<T> hookBases) where T : HookBase
    {
        if (_ignores.Any(it =>
                string.Equals(it.Repo, Global.RepoName, StringComparison.OrdinalIgnoreCase) && it.Hooks == null))
        {
            return [];
        }

        var ignore = _ignores
            .Where(it =>
                it.Repo == null ||
                string.Equals(it.Repo, Global.RepoName, StringComparison.OrdinalIgnoreCase))
            .SelectMany(it => it.Hooks!)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        return hookBases.Where(it => !ignore.Contains(it.Name));
    }

    internal static string Read()
    {
        if (!File.Exists(ConfigNameRepoIgnoreHooks))
        {
            _ignores = [];
            return null;
        }

        var json = File.ReadAllText(ConfigNameRepoIgnoreHooks);
        _ignores = JsonSerializer.Deserialize<List<RepoIgnoreHooks>>(json) ?? [];
        return json;
    }

    internal static void Print()
    {
        var config = Read();

        Console.WriteLine("JSON");
        Console.WriteLine(string.IsNullOrWhiteSpace(config) ? "[]" : config);

        Console.WriteLine("HUMAN");
        if (_ignores.Count == 0)
        {
            Console.WriteLine("  (empty)");
            return;
        }

        foreach (var ignore in _ignores)
        {
            Console.WriteLine(
                $"{ignore.Repo ?? "all"}: {(ignore.Hooks != null ? string.Join(", ", ignore.Hooks) : "all")}");
        }
    }

    internal static void Edit(string item, Arguments.Actions action)
    {
        var itemArray = item.Split(':');
        var repo = itemArray[0].Trim();
        var hooks = itemArray[1]
            .Split(',', StringSplitOptions.RemoveEmptyEntries)
            .Select(it => it.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        var editType = GetEditType();

        Console.WriteLine("Config before edit:");
        Print();

        var isChanged = action switch
        {
            Arguments.Actions.Add => ConfigAddItem(editType, repo, hooks),
            Arguments.Actions.Remove => ConfigRemoveItem(editType, repo, hooks),
            _ => throw new ArgumentOutOfRangeException(nameof(action), action, null)
        };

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
                : hooks.Count == 0
                    ? EditTypes.GlobalRepo
                    : EditTypes.Local;
    }

    private static void Save()
    {
        _ignores = Order();
        var configJsonString =
            JsonSerializer.Serialize(CompleteOnly(), new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(ConfigNameRepoIgnoreHooks, configJsonString);

        return;

        List<RepoIgnoreHooks> Order() => _ignores
            .OrderByDescending(it => it.Repo == null)
            .ThenByDescending(it => it.Hooks == null)
            .ThenBy(it => it.Repo, StringComparer.OrdinalIgnoreCase)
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
                var itemRepo = FindRepoItem(repo);

                if (itemRepo is { Hooks: null })
                {
                    Console.WriteLine($"For repo {repo} all hooks are already ignored");
                    return false;
                }

                var globalHooksIgnores = _ignores
                    .Where(it => it.Repo == null && it.Hooks != null)
                    .SelectMany(it => it.Hooks)
                    .ToHashSet(StringComparer.OrdinalIgnoreCase);

                var areAlreadyIgnoredForAll = hooks
                    .Where(it => globalHooksIgnores.Contains(it))
                    .ToList();

                if (areAlreadyIgnoredForAll.Count != 0)
                {
                    Console.WriteLine($"Hooks [{string.Join(", ", areAlreadyIgnoredForAll)}] are already ignored for all repos");
                }

                var candidateHooks = hooks
                    .Where(it => !globalHooksIgnores.Contains(it))
                    .ToList();

                if (candidateHooks.Count == 0)
                {
                    return false;
                }

                if (itemRepo == null)
                {
                    Console.WriteLine($"Hooks [{string.Join(", ", candidateHooks)}] will be added as ignored for repo {repo}");
                    _ignores.Add(new RepoIgnoreHooks
                    {
                        Repo = repo,
                        Hooks = candidateHooks
                    });

                    return true;
                }

                var newHooks = new List<string>();
                foreach (var hook in candidateHooks)
                {
                    if (itemRepo.Hooks.Contains(hook, StringComparer.OrdinalIgnoreCase))
                    {
                        Console.WriteLine($"Hook {hook} is already ignored for repo {repo}");
                        continue;
                    }

                    Console.WriteLine($"Hook {hook} will be added as ignored for repo {repo}");
                    newHooks.Add(hook);
                }

                if (newHooks.Count == 0)
                {
                    return false;
                }

                itemRepo.Hooks.AddRange(newHooks);
                return true;
            }
            // repo:
            case EditTypes.GlobalRepo:
            {
                var itemRepo = FindRepoItem(repo);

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
                    $"Instead of ignoring hooks [{string.Join(", ", itemRepo.Hooks)}], repo {repo} will be added to ignored");

                itemRepo.Hooks = null;

                return true;
            }
            // :[hook]
            case EditTypes.GlobalHooks:
            {
                var globalHooksItem = _ignores.FirstOrDefault(it => it.Repo == null);

                if (globalHooksItem == null)
                {
                    Console.WriteLine($"Hooks [{string.Join(", ", hooks)}] will be added as ignored for all repos");
                    _ignores.Add(new RepoIgnoreHooks
                    {
                        Hooks = hooks.ToList()
                    });

                    return true;
                }

                var wereThereChanges = false;
                foreach (var hook in hooks)
                {
                    if (globalHooksItem.Hooks.Contains(hook, StringComparer.OrdinalIgnoreCase))
                    {
                        Console.WriteLine($"Hook {hook} is already ignored for all repos");
                        continue;
                    }

                    Console.WriteLine($"Hook {hook} will be added as ignored for all repos");
                    globalHooksItem.Hooks.Add(hook);
                    wereThereChanges = true;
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
        var itemRepo = FindRepoItem(repo);

        switch (editType)
        {
            // repo:[hook]
            case EditTypes.Local:
            {
                if (itemRepo != null)
                {
                    return itemRepo.Hooks == null
                        ? TryDeleteHooksFromRepoItemGlobal(itemRepo, hooks)
                        : TryDeleteHooksFromRepoItemSome(itemRepo, hooks);
                }

                Console.WriteLine($"Entry for repo [{repo}] in config {ConfigNameRepoIgnoreHooks} not found");
                return false;
            }
            // repo:
            case EditTypes.GlobalRepo:
            {
                return TryDeleteRepoItem(itemRepo, repo);
            }
            // :[hook]
            case EditTypes.GlobalHooks:
            {
                var wereThereChanges = false;

                var targetItems = _ignores
                    .Where(it => it.Hooks != null && hooks.Any(h => it.Hooks.Contains(h, StringComparer.OrdinalIgnoreCase)))
                    .ToList();

                if (targetItems.Count == 0)
                {
                    Console.WriteLine($"Entries for hooks [{string.Join(", ", hooks)}] not found");
                }

                foreach (var targetItem in targetItems)
                {
                    wereThereChanges |= TryDeleteHooksFromRepoItemSome(targetItem, hooks);
                }

                var nullItems = _ignores
                    .Where(it => it.Hooks == null)
                    .ToList();

                if (nullItems.Count == 0)
                {
                    Console.WriteLine("Entries for ignore all hooks not found");
                }

                foreach (var targetItem in nullItems)
                {
                    wereThereChanges |= TryDeleteHooksFromRepoItemGlobal(targetItem, hooks);
                }

                return wereThereChanges;
            }
            default:
            {
                throw new ArgumentOutOfRangeException(nameof(editType), editType, null);
            }
        }

        bool TryDeleteRepoItem(RepoIgnoreHooks repoIgnoreHooks, string repoName)
        {
            if (repoIgnoreHooks == null)
            {
                Console.WriteLine($"Entry for repo [{repoName}] in config {ConfigNameRepoIgnoreHooks} not found");
                return false;
            }

            Console.WriteLine($"Entry for repo [{repoIgnoreHooks.Repo}] will be deleted");
            _ignores.Remove(repoIgnoreHooks);

            return true;
        }

        bool TryDeleteHooksFromRepoItemGlobal(RepoIgnoreHooks repoIgnoreHooks, List<string> hooksForDelete)
        {
            var allHooks = HookBase.AllHooksNames();
            var newHooks = allHooks
                .Except(hooksForDelete, StringComparer.OrdinalIgnoreCase)
                .ToList();

            if (newHooks.Count == 0)
            {
                Console.WriteLine(
                    $"Ignored hooks list is empty. Entry for repo [{repoIgnoreHooks.Repo}] will be deleted");
                _ignores.Remove(repoIgnoreHooks);

                return true;
            }

            Console.WriteLine($"New ignored hooks list for repo [{repoIgnoreHooks.Repo}] - [{string.Join(", ", newHooks)}]");
            repoIgnoreHooks.Hooks = newHooks;

            return true;
        }

        bool TryDeleteHooksFromRepoItemSome(RepoIgnoreHooks repoIgnoreHooks, List<string> hooksForDelete)
        {
            var removedCount = repoIgnoreHooks.Hooks
                .RemoveAll(it => hooksForDelete.Contains(it, StringComparer.OrdinalIgnoreCase));

            if (removedCount == 0)
            {
                Console.WriteLine($"Hooks [{string.Join(", ", hooksForDelete)}] not found for repo [{repoIgnoreHooks.Repo ?? "all"}]");
                return false;
            }

            Console.WriteLine(
                $"New ignored hooks list for repo [{repoIgnoreHooks.Repo ?? "all"}] - [{string.Join(", ", repoIgnoreHooks.Hooks)}]");

            if (repoIgnoreHooks.Hooks.Count == 0)
            {
                Console.WriteLine(
                    $"Ignored hooks list is empty. Entry for repo [{repoIgnoreHooks.Repo ?? "all"}] will be deleted");
                _ignores.Remove(repoIgnoreHooks);
            }

            return true;
        }
    }

    private static RepoIgnoreHooks FindRepoItem(string repo) =>
        _ignores.SingleOrDefault(it => string.Equals(it.Repo, repo, StringComparison.OrdinalIgnoreCase));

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
            set => _hooks = value == null || value.Count == 0 ? null : value;
        }

        internal bool IsComplete() => Repo != null || (Hooks != null && Hooks.Count != 0);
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
