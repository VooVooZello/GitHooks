namespace GitHooks;

using System.ComponentModel;
using System.Reflection;

[Description("Описание отсутствует")]
internal abstract class HookBase
{
    internal string Name => GetType().Name;

#if DEBUG
    private protected const string MessageStart = "Start";
    private protected const string MessageSuccess = "Ok";
    private protected const string MessageEnd = "End";
#else
    private protected const string MessageStart = null;
    private protected const string MessageSuccess = null;
    private protected const string MessageEnd = null;
#endif

    private protected void Message(string message)
    {
        if (message != null)
        {
            Console.WriteLine($"[{Name}] {message}");
        }
    }

    private protected void Messages(List<string> messages) => messages.ForEach(Message);

    internal enum HookTypes
    {
        PreReceive,
        PostReceive
    }

    internal static List<HookPreBase> PreHooks() => Hooks<HookPreBase>();
    internal static List<HookPostBase> PostHooks() => Hooks<HookPostBase>();

    private static List<T> Hooks<T>() where T : HookBase =>
        AssemblyGetTypes(typeof(T))
            .Where(t => !t.IsAbstract && t.IsAssignableTo(typeof(T)))
            .Select(t => (T)Activator.CreateInstance(t))
            .WithoutIgnored()
            .ToList();

    internal static List<string> AllHooksNames() =>
        PreHooks().Select(it => it.Name)
            .Concat(PostHooks().Select(it => it.Name))
            .ToList();

    private static IEnumerable<Type> AssemblyGetTypes(Type type)
    {
        try
        {
            return type.Assembly.GetTypes();
        }
        catch (ReflectionTypeLoadException reflectionTypeLoadException)
        {
            Console.WriteLine(reflectionTypeLoadException);
            return reflectionTypeLoadException.Types.Where(it => it != null);
        }
        catch (Exception ex)
        {
            Console.WriteLine(ex);
            throw;
        }
    }
}