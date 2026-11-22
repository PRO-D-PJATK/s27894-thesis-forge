namespace Hephaestus.Core.UnitSpecs;

[UnitType("Run")]
public class RunSpec : IUnitSpec
{
    public string Name { get; set; } = "Run";
    public required string Script { get; set; }
    public string Shell { get; set; } = "sh";

    public UnitCommand Plan() => new([Shell, "-ec", Script]);
}
