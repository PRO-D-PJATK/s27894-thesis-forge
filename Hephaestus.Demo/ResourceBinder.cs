using System.ComponentModel;
using System.Reflection;
using System.Runtime.CompilerServices;

namespace Hephaestus.Demo;

public static class ResourceBinder
{
    private static readonly Dictionary<string, Type> SpecTypes =
        typeof(ResourceSpec).Assembly.GetTypes()
            .Where(t => t is { IsClass: true, IsAbstract: false } && typeof(ResourceSpec).IsAssignableFrom(t))
            .Select(t => (Type: t, Attr: t.GetCustomAttribute<ResourceTypeAttribute>()))
            .Where(x => x.Attr is not null)
            .ToDictionary(x => x.Attr!.Name, x => x.Type);

    public static ResourceSpec Bind(Resource resource)
    {
        if (!SpecTypes.TryGetValue(resource.Type, out var specType))
        {
            throw new InvalidDataException(
                $"Resource '{resource.Name}': unknown type '{resource.Type}'. " +
                $"Known: {string.Join(", ", SpecTypes.Keys)}");
        }

        var properties = specType
            .GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(p => p.CanWrite && p.Name != nameof(ResourceSpec.Name))
            .ToDictionary(p => p.Name, StringComparer.OrdinalIgnoreCase);

        var unknown = resource.Variables.Keys.Where(k => !properties.ContainsKey(k)).ToList();
        if (unknown.Count > 0)
        {
            throw new InvalidDataException(
                $"Resource '{resource.Name}' ({resource.Type}): unknown variable(s) {string.Join(", ", unknown)}. " +
                $"Expected: {string.Join(", ", properties.Keys)}");
        }

        var spec = (ResourceSpec)Activator.CreateInstance(specType)!;
        spec.Name = resource.Name;

        var variables = new Dictionary<string, string>(resource.Variables, StringComparer.OrdinalIgnoreCase);

        foreach (var prop in properties.Values)
        {
            if (variables.TryGetValue(prop.Name, out var raw))
            {
                prop.SetValue(spec, Convert(resource, prop, raw));
            }
            else if (prop.IsDefined(typeof(RequiredMemberAttribute)))
            {
                throw new InvalidDataException(
                    $"Resource '{resource.Name}' ({resource.Type}) is missing required variable '{prop.Name}'");
            }
        }

        return spec;
    }

    private static object? Convert(Resource resource, PropertyInfo prop, string raw)
    {
        try
        {
            return TypeDescriptor.GetConverter(prop.PropertyType).ConvertFromInvariantString(raw);
        }
        catch (Exception e)
        {
            throw new InvalidDataException(
                $"Resource '{resource.Name}': variable '{prop.Name}' value '{raw}' " +
                $"is not a valid {prop.PropertyType.Name}", e);
        }
    }
}
