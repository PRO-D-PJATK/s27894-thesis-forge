using System.Xml.Linq;
using Hephaestus.Core.UnitSpecs;

namespace Hephaestus.Core.Tests;

public class StateGraphLoaderTests
{
    private static StateGraph Parse(string units) =>
        StateGraphLoader.Parse(XDocument.Parse($"<stategraph name=\"test\"><units>{units}</units></stategraph>"));

    [Fact]
    public void Parses_unit_options_and_element_variables()
    {
        var graph = Parse("""
            <Print name="first"><variables message="hi"/></Print>
            <Run name="second" image="alpine:3.22" timeout="10m" dependsOn="first">
                <env name="CI" value="true"/>
                <variables><script><![CDATA[echo "a && b"]]></script></variables>
            </Run>
            """);

        var run = graph.Units.Single(u => u.Name == "second");
        Assert.Equal("alpine:3.22", run.Image);
        Assert.Equal(TimeSpan.FromMinutes(10), run.Options.Timeout);
        Assert.Equal(["first"], run.Options.DependsOn);
        Assert.Equal("echo \"a && b\"", ((RunSpec)run.Spec).Script);

        var container = run.ToContainerSpec();
        Assert.Equal("true", container.Env["CI"]);
        Assert.Equal(["sh", "-ec", "echo \"a && b\""], container.Command);
    }

    [Fact]
    public void Uses_default_image_unless_overridden()
    {
        var graph = Parse("""
            <Print name="default"><variables message="x"/></Print>
            <Print name="custom" image="busybox:latest"><variables message="x"/></Print>
            """);

        Assert.Equal("busybox:1.37", graph.Units.Single(u => u.Name == "default").Image);
        Assert.Equal("busybox:latest", graph.Units.Single(u => u.Name == "custom").Image);
    }

    [Fact]
    public void Orders_units_after_their_dependencies()
    {
        var graph = Parse("""
            <Print name="last" dependsOn="middle"><variables message="x"/></Print>
            <Print name="middle" dependsOn="first"><variables message="x"/></Print>
            <Print name="first"><variables message="x"/></Print>
            """);

        Assert.Equal(["first", "middle", "last"], graph.Units.Select(u => u.Name));
    }

    [Fact]
    public void Unit_level_cache_overrides_spec_cache_on_the_same_path()
    {
        var unit = new BoundUnit(new CachingSpec { Name = "c" },
            new UnitOptions(null, null, new Dictionary<string, string>(), [],
                [new CacheMount("custom", "/root/.npm"), new CacheMount("pip", "/root/.cache/pip")]),
            "node:22");

        var caches = unit.ToContainerSpec().Caches;

        Assert.Equal(
            [new CacheMount("custom", "/root/.npm"), new CacheMount("pip", "/root/.cache/pip"),
             new CacheMount("nuget", "/root/.nuget/packages")],
            caches);
    }

    [Fact]
    public void Parses_cache_elements()
    {
        var graph = Parse("""<Run name="r" image="node:22"><cache name="npm" path="/root/.npm"/><variables script="npm ci"/></Run>""");

        Assert.Equal([new CacheMount("npm", "/root/.npm")], graph.Units.Single().ToContainerSpec().Caches);
    }

    private sealed class CachingSpec : IUnitSpec
    {
        public string Name { get; set; } = "";

        public UnitCommand Plan() => new(["true"])
        {
            Caches = [new CacheMount("npm", "/root/.npm"), new CacheMount("nuget", "/root/.nuget/packages")]
        };
    }

    [Theory]
    [InlineData("""<Run name="r"><variables script="true"/></Run>""", "no default image")]
    [InlineData("""<Print name="p"><cache name="bad name" path="/c"/><variables message="x"/></Print>""", "may only contain")]
    [InlineData("""<Print name="p"><cache name="c" path="relative"/><variables message="x"/></Print>""", "must be absolute")]
    [InlineData("""<Print name="p"><cache name="a" path="/c"/><cache name="b" path="/c"/><variables message="x"/></Print>""", "mounted more than once")]
    [InlineData("""<Print name="p" dependson="x"><variables message="x"/></Print>""", "unknown attribute")]
    [InlineData("""<Print name="p" timeout="soon"><variables message="x"/></Print>""", "not a valid duration")]
    [InlineData("""<Print name="p"><variables message="a"><message>b</message></variables></Print>""", "more than once")]
    [InlineData("""<Print name="p"><variables message="x"/></Print><Print name="p"><variables message="x"/></Print>""", "used more than once")]
    [InlineData("""<Print name="p" dependsOn="ghost"><variables message="x"/></Print>""", "unknown unit(s) ghost")]
    [InlineData("""<Print name="a" dependsOn="b"><variables message="x"/></Print><Print name="b" dependsOn="a"><variables message="x"/></Print>""", "cycle")]
    public void Rejects_invalid_graphs(string units, string expectedMessage)
    {
        var error = Record.Exception(() => Parse(units));

        Assert.NotNull(error);
        Assert.Contains(expectedMessage, error.Message);
    }
}
