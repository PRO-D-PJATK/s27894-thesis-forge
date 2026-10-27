namespace Hephaestus.Demo;

public interface ResourceSpec
{
    public string Name { get; set; }
    public Task CreateAsync();
}

[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class ResourceTypeAttribute(string name) : Attribute
{
    public string Name { get; } = name;
}


