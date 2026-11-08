using Hephaestus.Demo.Execution;
using JetBrains.Annotations;

namespace Hephaestus.Demo;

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


