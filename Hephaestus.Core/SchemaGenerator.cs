using System.Reflection;
using System.Runtime.CompilerServices;
using System.Xml.Linq;

namespace Hephaestus.Core;

public static class SchemaGenerator
{
    private static readonly XNamespace Xs = "http://www.w3.org/2001/XMLSchema";

    public static XDocument Generate()
    {
        var enums = new HashSet<Type>();
        var unitTypes = UnitBinder.UnitTypes
            .OrderBy(kv => kv.Key)
            .Select(kv => UnitComplexType(kv.Key, kv.Value, enums));
        
        var stateGraph = new XElement(Xs + "element", new XAttribute("name", "stategraph"),
            new XElement(Xs + "complexType",
                new XElement(Xs + "sequence",
                    new XElement(Xs + "element",
                        new XAttribute("name", "units"),
                        new XAttribute("minOccurs", "0"),
                        new XElement(Xs + "complexType",
                            new XElement(Xs + "choice",
                                new XAttribute("minOccurs", "0"),
                                new XAttribute("maxOccurs", "unbounded"),
                                UnitBinder.UnitTypes.Select(kv => new XElement(Xs + "element",
                                    new XAttribute("name", kv.Key),
                                    new XAttribute("type", kv.Key + "Unit"))))))),
                Attr("name", "xs:string", required: true)));

        return new XDocument(
            new XElement(Xs + "schema",
                new XAttribute(XNamespace.Xmlns + "xs", Xs.NamespaceName),
                stateGraph,
                EnvVariableType(),
                CacheMountType(),
                DurationType(),
                unitTypes,
                enums.OrderBy(e => e.Name).Select(EnumSimpleType)));
    }

    private static XElement UnitComplexType(string typeName, Type specType, HashSet<Type> enums)
    {
        var defaultImage = UnitBinder.DefaultImageOf(specType);
        var props = UnitBinder.GetVariableProperties(specType);

        var image = Attr("image", "xs:string", required: defaultImage is null);
        if (defaultImage is not null)
            image.Add(Doc($"Default: {defaultImage}"));

        return new XElement(Xs + "complexType", new XAttribute("name", typeName + "Unit"),
            new XElement(Xs + "sequence",
                new XElement(Xs + "element",
                    new XAttribute("name", "env"),
                    new XAttribute("type", "EnvVariable"),
                    new XAttribute("minOccurs", "0"),
                    new XAttribute("maxOccurs", "unbounded")),
                new XElement(Xs + "element",
                    new XAttribute("name", "cache"),
                    new XAttribute("type", "CacheMount"),
                    new XAttribute("minOccurs", "0"),
                    new XAttribute("maxOccurs", "unbounded")),
                new XElement(Xs + "element",
                    new XAttribute("name", "variables"),
                    new XAttribute("minOccurs", props.Any(IsRequired) ? "1" : "0"),
                    VariablesType(specType, props, enums))),
            Attr("name", "xs:string", required: true),
            image,
            Attr("timeout", "Duration", required: false),
            Attr("dependsOn", "xs:string", required: false)
                .WithDoc("Comma-separated names of units that must succeed first."));
    }

    private static XElement VariablesType(Type specType, IReadOnlyList<PropertyInfo> props, HashSet<Type> enums)
    {
        var defaults = Activator.CreateInstance(specType);
        var textProps = props.Where(p => p.PropertyType == typeof(string)).ToList();

        var elements = textProps.Count == 0
            ? null
            : new XElement(Xs + "all", textProps.Select(p => new XElement(Xs + "element",
                new XAttribute("name", XmlName(p)),
                new XAttribute("type", "xs:string"),
                new XAttribute("minOccurs", "0"))));

        var attributes = props.Select(p =>
        {
            var required = IsRequired(p);
            var canBeElement = textProps.Contains(p);
            var attr = Attr(XmlName(p), XsdType(p.PropertyType, enums), required && !canBeElement);
            if (required && canBeElement)
                attr.Add(Doc("Required; set it as an attribute or as a child element."));
            else if (!required && p.GetValue(defaults) is { } value)
                attr.Add(Doc($"Default: {value}"));
            return attr;
        });

        return new XElement(Xs + "complexType", elements, attributes);
    }

    private static XElement EnvVariableType() =>
        new(Xs + "complexType", new XAttribute("name", "EnvVariable"),
            Attr("name", "xs:string", required: true),
            Attr("value", "xs:string", required: true));

    private static XElement CacheMountType() =>
        new(Xs + "complexType", new XAttribute("name", "CacheMount"),
            new XElement(Xs + "attribute",
                new XAttribute("name", "name"),
                new XAttribute("use", "required"),
                new XElement(Xs + "simpleType",
                    new XElement(Xs + "restriction", new XAttribute("base", "xs:string"),
                        new XElement(Xs + "pattern", new XAttribute("value", CacheName.XsdPattern))))),
            Attr("path", "xs:string", required: true)
                .WithDoc("Absolute path inside the container; the volume persists across runs."));

    private static XElement DurationType() =>
        new(Xs + "simpleType", new XAttribute("name", "Duration"),
            new XElement(Xs + "restriction", new XAttribute("base", "xs:string"),
                new XElement(Xs + "pattern", new XAttribute("value", Duration.XsdPattern))));
    
    private static string XsdType(Type type, HashSet<Type> enums)
    {
        type = Nullable.GetUnderlyingType(type) ?? type;
        if (type.IsEnum)
        {
            enums.Add(type);
            return type.Name;
        }

        return Type.GetTypeCode(type) switch
        {
            TypeCode.Boolean => "xs:boolean",
            TypeCode.Int32 => "xs:int",
            TypeCode.Int64 => "xs:long",
            TypeCode.Double => "xs:double",
            _ => "xs:string",
        };
    }
    
    private static XElement EnumSimpleType(Type enumType) =>
        new(Xs + "simpleType", new XAttribute("name", enumType.Name),
            new XElement(Xs + "restriction", new XAttribute("base", "xs:string"),
                Enum.GetNames(enumType).Select(n =>
                    new XElement(Xs + "enumeration", new XAttribute("value", n)))));
    
    private static XElement Attr(string name, string type, bool required) =>
        new(Xs + "attribute",
            new XAttribute("name", name),
            new XAttribute("type", type),
            new XAttribute("use", required ? "required" : "optional"));    
    private static XElement WithDoc(this XElement element, string text)
    {
        element.Add(Doc(text));
        return element;
    }

    private static XElement Doc(string text) =>
        new(Xs + "annotation", new XElement(Xs + "documentation", text));
    
    private static bool IsRequired(PropertyInfo p) => p.IsDefined(typeof(RequiredMemberAttribute));
    private static string XmlName(PropertyInfo p) => char.ToLowerInvariant(p.Name[0]) + p.Name[1..];
}