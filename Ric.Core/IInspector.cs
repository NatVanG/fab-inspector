using Ric.Core.Output;
using Ric.Core.Part;

namespace Ric.Core
{
    public interface IInspector
    {
        event EventHandler<MessageIssuedEventArgs>? MessageIssued;
        List<TestResult> Evaluate(IEnumerable<Rule> rules, IPartQuery partQuery);
    }
}
