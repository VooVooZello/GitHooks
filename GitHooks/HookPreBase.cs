namespace GitHooks;

internal abstract class HookPreBase : HookBase
{
    private string MessageError => $"Push declined: {MessageErrorCause}";
    protected abstract string MessageErrorCause { get; }
    protected virtual string MessageErrorExplain => null;

    internal bool Check()
    {
        Message(MessageStart);

        var internalCheckResult = true;
        try
        {
            internalCheckResult = InternalCheck();
        }
        catch (Exception ex)
        {
            Message("Exception!");
            Message(ex.Message);
            Messages(ex.ToString().Split(Environment.NewLine).ToList());
        }

        if (internalCheckResult)
        {
            Message(MessageSuccess);
        }
        else
        {
            Message(MessageError);
            Message(MessageErrorExplain);
        }

        Message(MessageEnd);

        return internalCheckResult;
    }

    protected abstract bool InternalCheck();
}