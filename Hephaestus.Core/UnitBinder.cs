using System.ComponentModel;
using System.Reflection;
using System.Runtime.CompilerServices;

namespace Hephaestus.Core;

public static class UnitBinder
{
    public static IReadOnlyDictionary<string, Type> UnitTypes { get; } =
        typeof(IUnitSpec).Assembly.GetTypes()
            .Where(t => t is { IsClass: true, IsAbstract: false } && typeof(IUnitSpec).IsAssignableFrom(t))
            .Select(t => (Type: t, Attr: t.GetCustomAttribute<UnitType>()))
            .Where(x => x.Attr is not null)
            .ToDictionary(x => x.Attr!.Name, x => x.Type);

    public static IReadOnlyList<PropertyInfo> GetVariableProperties(Type specType) =>
        specType.GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(p => p.CanWrite && p.Name != nameof(IUnitSpec.Name))
            .ToList();

    public static string? DefaultImageOf(Type specType) => specType.GetCustomAttribute<DefaultImage>()?.Image;

    public static BoundUnit Bind(Unit unit)
    {
        if (!UnitTypes.TryGetValue(unit.Type, out var specType))
        {
            throw new InvalidDataException(
                $"Unit '{unit.Name}': unknown type '{unit.Type}'. " +
                $"Known: {string.Join(", ", UnitTypes.Keys)}");
        }

        var properties = GetVariableProperties(specType)
            .ToDictionary(p => p.Name, StringComparer.OrdinalIgnoreCase);

        var unknown = unit.Variables.Keys.Where(k => !properties.ContainsKey(k)).ToList();
        if (unknown.Count > 0)
        {
            throw new InvalidDataException(
                $"Unit '{unit.Name}' ({unit.Type}): unknown variable(s) {string.Join(", ", unknown)}. " +
                $"Expected: {string.Join(", ", properties.Keys)}");
        }

        var spec = (IUnitSpec)Activator.CreateInstance(specType)!;
        spec.Name = unit.Name;

        var variables = new Dictionary<string, string>(unit.Variables, StringComparer.OrdinalIgnoreCase);

        foreach (var prop in properties.Values)
        {
            if (variables.TryGetValue(prop.Name, out var raw))
            {
                prop.SetValue(spec, Convert(unit, prop, raw));
            }
            else if (prop.IsDefined(typeof(RequiredMemberAttribute)))
            {
                throw new InvalidDataException(
                    $"Unit '{unit.Name}' ({unit.Type}) is missing required variable '{prop.Name}'");
            }
        }

        try
        {
            spec.Plan();
        }
        catch (ArgumentException e)
        {
            throw new InvalidDataException($"Unit '{unit.Name}' ({unit.Type}): {e.Message}", e);
        }

        var image = unit.Options.Image ?? DefaultImageOf(specType) ??
            throw new InvalidDataException(
                $"Unit '{unit.Name}' ({unit.Type}) has no default image; set the 'image' attribute.");

        return new BoundUnit(spec, unit.Options, image);
    }

    private static object? Convert(Unit unit, PropertyInfo prop, string raw)
    {
        try
        {
            return TypeDescriptor.GetConverter(prop.PropertyType).ConvertFromInvariantString(raw);
        }
        catch (Exception e)
        {
            throw new InvalidDataException(
                $"Unit '{unit.Name}': variable '{prop.Name}' value '{raw}' " +
                $"is not a valid {prop.PropertyType.Name}", e);
        }
    }
}