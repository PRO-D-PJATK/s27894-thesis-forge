using Hephaestus.Core.Execution;
using JetBrains.Annotations;

namespace Hephaestus.Core;

public interface IUnitSpec
{
    public string Name { get; set; }
    public Task CreateAsync(StateGraphExecutionContext ctx);
}

[MeansImplicitUse]
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class UnitType(string name) : Attribute
{
    public string Name { get; } = name;
}


