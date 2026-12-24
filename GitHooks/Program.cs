// sample - TestGitHook

// 3e59a4881f250965182b8d1a8ed327e9427242ca c98f20fab68646e2ae41aab571c17bded6629979 refs/heads/master

using System.ComponentModel;
using System.Reflection;
using GitHooks;

Console.OutputEncoding = System.Text.Encoding.UTF8;

if (args.Length != 0)
{
    var arguments = new Arguments(args);

    switch (arguments.Action)
    {
        case Arguments.Actions.Help:
        case Arguments.Actions.HelpRu:
        {
            return 0;
        }
        case Arguments.Actions.Descriptions:
        {
            AllHooksDescriptions();
            return 0;
        }
        case Arguments.Actions.ShowConfig:
        {
            Configuration.Read();
            Configuration.Print();
            return 0;
        }
        case Arguments.Actions.Version:
        {
            App.Version();
            return 0;
        }
        case Arguments.Actions.Add:
        case Arguments.Actions.Remove:
        {
            Console.WriteLine("Edit config");
            Configuration.Edit(arguments.Item, arguments.Action);
            return 0;
        }
        default:
        {
            throw new ArgumentOutOfRangeException(nameof(arguments.Action), arguments.Action, "Action is not supported");
        }
    }
}

App.Version();
App.Info();

#if DEBUG
Console.WriteLine("Start hooks");
#endif

if (!Jira.IsValid())
{
    Console.WriteLine($"Jira [{Jira.Url}] connect failed");
    Console.WriteLine("End hooks");
    return 0;
}

if (!Commit.TrySetData())
{
    Console.WriteLine("Failed to get data to execute hooks");
    Console.WriteLine("End hooks");
    return 0;
}

#if DEBUG
Commit.PrintData();
#endif

Commit.SetDataAdd();

Configuration.Read();

#if DEBUG
Configuration.Print();
#endif

var result = true;

switch (Global.GitHookType)
{
    case HookBase.HookTypes.PreReceive:
    {
#if DEBUG
        var hooks = HookBase.PreHooks();

        PrintHooksForRun(hooks);

        result = hooks
            .Select(it => it.Check())
            .ToList() // закомментировать, если хотим выходить при первом упавшем хуке
            .All(it => it);
#else
        result = HookBase.PreHooks()
            .Select(it => it.Check())
            .ToList() // закомментировать, если хотим выходить при первом упавшем хуке
            .All(it => it);
#endif
        break;
    }
    case HookBase.HookTypes.PostReceive:
    {
#if DEBUG
        var hooks = HookBase.PostHooks();

        PrintHooksForRun(hooks);

        hooks.ForEach(it => it.Process());
#else
        HookBase.PostHooks().ForEach(it => it.Process());
#endif
        break;
    }
    default:
    {
        throw new Exception("Hook type is not defined");
    }
}

#if DEBUG
Console.WriteLine("End hooks");
#endif

return result ? 0 : 1;

void PrintHooksForRun<T>(List<T> hooks) where T : HookBase
{
    Console.WriteLine("Hooks for run:");
    hooks.ForEach(it => Console.WriteLine($"    {it.Name}"));
}

void AllHooksDescriptions()
{
    var descriptions = typeof(HookBase).Assembly
        .GetTypes()
        .Where(it => it is { IsClass: true, IsAbstract: false } && it.IsAssignableTo(typeof(HookBase)))
        .Select(it => new Description(it.Name, it.GetCustomAttribute<DescriptionAttribute>()!.Description))
        .ToList();

    foreach (var description in descriptions)
    {
        Console.WriteLine(description);
    }
}
