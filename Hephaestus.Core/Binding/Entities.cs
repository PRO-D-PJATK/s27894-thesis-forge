using System.Xml.Linq;
using Hephaestus.Core.Execution;

namespace Hephaestus.Core;

public sealed record StateGraph(string Name, IReadOnlyList<BoundUnit> Units);

public sealed record Unit(string Name, string Type, UnitOptions Options, IReadOnlyDictionary<string, string> Variables);

public sealed record UnitOptions(
    string? Image,
    TimeSpan? Timeout,
    IReadOnlyDictionary<string, string> Env,
    IReadOnlyList<string> DependsOn,
    IReadOnlyList<CacheMount> Caches)
{
    public static readonly IReadOnlySet<string> Attributes =
        new HashSet<string> { "name", "image", "timeout", "dependsOn" };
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

        var caches = Options.Caches
            .Concat(command.Caches.Where(c => Options.Caches.All(o => o.Path != c.Path)))
            .ToList();

        var workingDir = command.UsesImageDefault ? null : ContainerSpec.WorkspacePath;

        return new ContainerSpec(Image, command.Command, env, caches, workingDir, Options.Timeout, command.ClassifyLine)
        {
            SecurityOptions = command.SecurityOptions,
            Network = command.Network,
            AlwaysPull = command.AlwaysPull
        };
    }
}

public static class StateGraphLoader
{
    private static readonly IReadOnlySet<string> UnitChildElements =
        new HashSet<string> { "env", "cache", "variables" };

    public static StateGraph Load(string path) => Parse(XDocument.Load(path));

    public static StateGraph Parse(XDocument document)
    {
        var root = document.Root ?? throw new InvalidDataException("The stategraph document is empty.");
        if (root.Name != "stategraph")
        {
            throw new InvalidDataException($"Expected <stategraph> element, but was <{root.Name}>");
        }

        var units = root.Element("units")?
            .Elements()
            .Select(ParseUnit)
            .Select(UnitBinder.Bind)
            .ToList() ?? [];

        return new StateGraph(Required(root, "name"), Topology.Sort(units));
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
        var dependsOn = ((string?)element.Attribute("dependsOn") ?? "")
            .Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        var caches = element.Elements("cache").Select(e => ParseCache(unit, e)).ToList();
        if (caches.GroupBy(c => c.Path).FirstOrDefault(g => g.Count() > 1) is { } duplicate)
        {
            throw new InvalidDataException($"Unit '{unit}': cache path '{duplicate.Key}' is mounted more than once.");
        }

        return new UnitOptions(
            (string?)element.Attribute("image"),
            timeout is null ? null : Duration.Parse(timeout),
            ToUniqueDictionary(unit, "env variable", env, StringComparer.Ordinal),
            dependsOn.Distinct().ToList(),
            caches);
    }

    private static CacheMount ParseCache(string unit, XElement element)
    {
        var cache = new CacheMount(Required(element, "name"), Required(element, "path"));
        if (!CacheName.IsValid(cache.Name))
        {
            throw new InvalidDataException(
                $"Unit '{unit}': cache name '{cache.Name}' may only contain letters, digits, '_', '.' and '-'.");
        }

        if (!cache.Path.StartsWith('/'))
        {
            throw new InvalidDataException($"Unit '{unit}': cache path '{cache.Path}' must be absolute.");
        }

        return cache;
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
