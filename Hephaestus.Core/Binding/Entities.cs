using System.Xml.Linq;

namespace Hephaestus.Core;

public sealed record StateGraph(string Name, IReadOnlyList<IUnitSpec> Units);

public sealed record Unit(string Name, string Type, IReadOnlyDictionary<string, string> Variables);

public static class StateGraphLoader
{
    public static StateGraph Load(string path)
    {
        var root = XDocument.Load(path)
            .Root ?? throw new InvalidDataException($"{path} is an empty document.");
        if (root.Name != "stategraph")
        {
            throw new InvalidDataException($"Expected <stategraph> element, but was <{root.Name}>");
        }

        var units = root.Element("units")?
            .Elements()
            .Select(ParseUnit)
            .Select(UnitBinder.Bind)
            .ToList() ?? [];

        return new StateGraph(Required(root, "name"), units);
    }

    private static Unit ParseUnit(XElement element)
        => new(Required(element, "name"), element.Name.LocalName,
            element.Element("variables")?.Attributes()
                .ToDictionary(a => a.Name.LocalName, a => a.Value) ?? []);

    private static string Required(XElement element, string attribute)
        => (string?)element.Attribute(attribute) ??
           throw new InvalidDataException($"<{element.Name}> is missing '{attribute}' attribute.");
}