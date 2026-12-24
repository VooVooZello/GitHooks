namespace GitHooks;

internal abstract class HookPostBase : HookBase
{
    internal void Process()
    {
        Message(MessageStart);

        string internalProcessResult = null;
        try
        {
            internalProcessResult = InternalProcess();
        }
        catch (Exception ex)
        {
            Message("Exception!");
            Message(ex.Message);
            Messages(ex.ToString().Split(Environment.NewLine).ToList());
        }

        Message(internalProcessResult);
        Message(MessageEnd);
    }

    protected abstract string InternalProcess();
}