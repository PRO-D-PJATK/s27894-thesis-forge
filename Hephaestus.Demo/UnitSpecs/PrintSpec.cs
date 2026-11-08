using Hephaestus.Demo.Execution;
using Microsoft.Extensions.Logging;

namespace Hephaestus.Demo.ResourceSpecs;

[UnitType("Print")]
public class PrintSpec : IUnitSpec
{
    public string Name { get; set; } = "Print";
    public required string Message { get; set; }

    public async Task CreateAsync(StateGraphExecutionContext ctx)
    {
        ctx.Logger.LogInformation("[{name}] {msg}", Name, Message);
    }
}