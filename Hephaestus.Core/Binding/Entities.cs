using System.Xml.Linq;

namespace Hephaestus.Core;

public sealed record StateGraph(string Name, IReadOnlyList<BoundUnit> Units);

public sealed record Unit(string Name, string Type, UnitOptions Options, IReadOnlyDictionary<string, string> Variables);

public sealed record UnitOptions(string? Image, TimeSpan? Timeout, IReadOnlyDictionary<string, string> Env)
{
    public static readonly IReadOnlySet<string> Attributes = new HashSet<string> { "name", "image", "timeout" };
}

public sealed record BoundUnit(IUnitSpec Spec, UnitOptions Options, string Image)
{
    public string Name => Spec.Name;

    public ContainerSpec ToContainerSpec()
    {
        var command = Spec.Plan();
        var env = new Dictionary<string, string>(command.Env);
        foreach (var (key, value) in Options.Env)
        {
            env[key] = value;
        }

        return new ContainerSpec(Image, command.Command, env, ContainerSpec.WorkspacePath,
            Options.Timeout, command.ClassifyLine);
    }
}

public static class StateGraphLoader
{
    private static readonly IReadOnlySet<string> UnitChildElements = new HashSet<string> { "env", "variables" };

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
    {
        var name = Required(element, "name");
        RejectUnknown(name, "attribute",
            element.Attributes().Where(a => !a.IsNamespaceDeclaration).Select(a => a.Name.LocalName),
            UnitOptions.Attributes);
        RejectUnknown(name, "element", element.Elements().Select(e => e.Name.LocalName), UnitChildElements);

        return new Unit(name, element.Name.LocalName, ParseOptions(name, element), ParseVariables(name, element));
    }

    private static UnitOptions ParseOptions(string unit, XElement element)
    {
        var timeout = (string?)element.Attribute("timeout");
        var env = element.Elements("env").Select(e => (Required(e, "name"), Required(e, "value")));

        return new UnitOptions(
            (string?)element.Attribute("image"),
            timeout is null ? null : Duration.Parse(timeout),
            ToUniqueDictionary(unit, "env variable", env, StringComparer.Ordinal));
    }

    private static IReadOnlyDictionary<string, string> ParseVariables(string unit, XElement element)
    {
        var variables = element.Element("variables");
        if (variables is null)
        {
            return new Dictionary<string, string>();
        }

        var fromAttributes = variables.Attributes().Select(a => (a.Name.LocalName, a.Value));
        var fromElements = variables.Elements().Select(e => (e.Name.LocalName, e.Value));
        return ToUniqueDictionary(unit, "variable", fromAttributes.Concat(fromElements), StringComparer.OrdinalIgnoreCase);
    }

    private static Dictionary<string, string> ToUniqueDictionary(
        string unit, string kind, IEnumerable<(string Key, string Value)> entries, StringComparer comparer)
    {
        var result = new Dictionary<string, string>(comparer);
        foreach (var (key, value) in entries)
        {
            if (!result.TryAdd(key, value))
            {
                throw new InvalidDataException($"Unit '{unit}': {kind} '{key}' is defined more than once.");
            }
        }

        return result;
    }

    private static void RejectUnknown(string unit, string kind, IEnumerable<string> names, IReadOnlySet<string> allowed)
    {
        var unknown = names.Where(n => !allowed.Contains(n)).ToList();
        if (unknown.Count > 0)
        {
            throw new InvalidDataException(
                $"Unit '{unit}': unknown {kind}(s) {string.Join(", ", unknown)}. " +
                $"Expected: {string.Join(", ", allowed)}");
        }
    }

    private static string Required(XElement element, string attribute)
        => (string?)element.Attribute(attribute) ??
           throw new InvalidDataException($"<{element.Name}> is missing '{attribute}' attribute.");
}
