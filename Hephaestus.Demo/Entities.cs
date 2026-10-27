using System.Xml.Linq;
using JetBrains.Annotations;

namespace Hephaestus.Demo;

public sealed record Project(string Name, IReadOnlyList<ResourceSpec> Software);

public sealed record Resource(string Name, string Type, IReadOnlyDictionary<string, string> Variables);

public static class ProjectLoader
{
    public static Project Load(string path)
    {
        var root = XDocument.Load(path)
            .Root ?? throw new InvalidDataException($"{path} is an empty document.");
        if (root.Name != "project")
        {
            throw new InvalidDataException($"Expected <project> element, but was <{root.Name}>");
        }

        var resources = root.Element("software")?
            .Elements("resource")
            .Select(ParseResource)
            .Select(ResourceBinder.Bind)
            .ToList() ?? [];

        return new Project(Required(root, "name"), resources);
    }

    private static Resource ParseResource(XElement element)
        => new(Required(element, "name"), Required(element, "type"),
            element.Element("variables")?.Attributes()
                .ToDictionary(a => a.Name.LocalName, a => a.Value) ?? []);

    private static string Required(XElement element, string attribute)
        => (string?)element.Attribute(attribute) ??
           throw new InvalidDataException($"<{element.Name}> is missing '{attribute}' attribute.");
}