using Microsoft.Extensions.Logging;

namespace Hephaestus.Core.Execution;

public class StateGraphExecutionContext
{
    public bool UseStdOut { get; set; }
    public ILogger Logger { get; init; }
    public long? RunId { get; set; }
}
