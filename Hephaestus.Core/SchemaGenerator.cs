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
                unitTypes,
                enums.OrderBy(e => e.Name).Select(EnumSimpleType)));
    }
    
    private static XElement UnitComplexType(string typeName, Type specType, HashSet<Type> enums)
    {
        var defaults = Activator.CreateInstance(specType);
        var props = UnitBinder.GetVariableProperties(specType);

        var variableAttributes = props.Select(p =>
        {
            var required = IsRequired(p);
            var attr = Attr(XmlName(p), XsdType(p.PropertyType, enums), required);
            if (!required && p.GetValue(defaults) is { } value)
                attr.Add(Doc($"Default: {value}"));
            return attr;
        });

        return new XElement(Xs + "complexType", new XAttribute("name", typeName + "Unit"),
            new XElement(Xs + "sequence",
                new XElement(Xs + "element",
                    new XAttribute("name", "variables"),
                    new XAttribute("minOccurs", props.Any(IsRequired) ? "1" : "0"),
                    new XElement(Xs + "complexType", variableAttributes))),
            Attr("name", "xs:string", required: true));
    }
    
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
    private static XElement Doc(string text) =>
        new(Xs + "annotation", new XElement(Xs + "documentation", text));
    
    private static bool IsRequired(PropertyInfo p) => p.IsDefined(typeof(RequiredMemberAttribute));
    private static string XmlName(PropertyInfo p) => char.ToLowerInvariant(p.Name[0]) + p.Name[1..];
}