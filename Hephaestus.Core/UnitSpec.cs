using JetBrains.Annotations;

namespace Hephaestus.Core;

public interface IUnitSpec
{
    public string Name { get; set; }
    public UnitCommand Plan();
}

[MeansImplicitUse]
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class UnitType(string name) : Attribute
{
    public string Name { get; } = name;
}

[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class DefaultImage(string image) : Attribute
{
    public string Image { get; } = image;
}
