using System.Text;

namespace CmlLib.Core.CommandParser;

interface ICommandLineStateMachine
{
    void End(ArgumentBuilder current);
    ICommandLineStateMachine Put(ArgumentBuilder current, char next);
}

static class CommandLineStates
{
    public readonly static ICommandLineStateMachine Init = new InitState();
    public readonly static ICommandLineStateMachine Value = new ValueState();
    public readonly static ICommandLineStateMachine Quoted = new QuotedState();
    public readonly static ICommandLineStateMachine EscapedFromValue = new EscapedState(returnTo: Value);
    public readonly static ICommandLineStateMachine EscapedFromQuoted = new EscapedState(returnTo: Quoted);

    class InitState : ICommandLineStateMachine
    {
        public void End(ArgumentBuilder current)
        {
            
        }

        public ICommandLineStateMachine Put(ArgumentBuilder current, char next)
        {
            if (char.IsWhiteSpace(next))
            {
                return CommandLineStates.Init;
            }
            else if (next == '"')
            {
                return CommandLineStates.Quoted;
            }
            else if (next == '\\')
            {
                current.PendingBackslashes++;
                return CommandLineStates.EscapedFromValue;
            }
            else
            {
                current.Append(next);
                return CommandLineStates.Value;
            }
        }
    }

    class ValueState : ICommandLineStateMachine
    {
        public void End(ArgumentBuilder current) 
        {
            current.Complete();
        }

        public ICommandLineStateMachine Put(ArgumentBuilder current, char next)
        {
            if (char.IsWhiteSpace(next))
            {
                current.Complete();
                return CommandLineStates.Init;
            }
            else if (next == '"')
            {
                return CommandLineStates.Quoted;
            }
            else if (next == '\\')
            {
                current.PendingBackslashes++;
                return CommandLineStates.EscapedFromValue;
            }
            else
            {
                current.Append(next);
                return CommandLineStates.Value;
            }
        }
    }

    class QuotedState : ICommandLineStateMachine
    {
        public void End(ArgumentBuilder current)
        {
            current.Complete();
        }

        public ICommandLineStateMachine Put(ArgumentBuilder current, char next)
        {
            if (next == '"')
            {
                return CommandLineStates.Value;
            }
            else if (next == '\\')
            {
                current.PendingBackslashes++;
                return CommandLineStates.EscapedFromQuoted;
            }
            else
            {
                current.Append(next);
                return CommandLineStates.Quoted;
            }
        }
    }

    class EscapedState : ICommandLineStateMachine
    {
        private readonly ICommandLineStateMachine _returnTo;
        public EscapedState(ICommandLineStateMachine returnTo) => _returnTo = returnTo;

        public void End(ArgumentBuilder current)
        {
            current.AppendBackslashes(current.PendingBackslashes);
            current.Complete();
        }

        public ICommandLineStateMachine Put(ArgumentBuilder current, char next)
        {
            if (next == '\\')
            {
                current.PendingBackslashes++;
                return this;
            }

            int count = current.PendingBackslashes;
            current.PendingBackslashes = 0;
            if (next == '"')
            {
                current.AppendBackslashes(count / 2);
                if (count % 2 != 0)
                {
                    current.Append(next);
                    return _returnTo;
                }
            }
            else
            {
                current.AppendBackslashes(count);
            }

            return _returnTo.Put(current, next);
        }
    }
}

class ArgumentBuilder
{
    private readonly Queue<string> _q = new();
    private readonly StringBuilder _sb = new();

    public int PendingBackslashes { get; set; }

    public void AppendBackslashes(int count) => _sb.Append('\\', count);

    public void Append(char c) => _sb.Append(c);

    public void Complete()
    {
        _q.Enqueue(_sb.ToString());
        _sb.Clear();
    }

    public IEnumerable<string> PopArguments()
    {
        while (_q.Any())
            yield return _q.Dequeue();
    }
}