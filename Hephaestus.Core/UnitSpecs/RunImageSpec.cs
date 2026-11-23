namespace Hephaestus.Core.UnitSpecs;

[UnitType("RunImage")]
public class RunImageSpec : IUnitSpec
{
    public string Name { get; set; } = "RunImage";
    public bool AlwaysPull { get; set; } = true;

    public UnitCommand Plan() => UnitCommand.ImageDefault with { AlwaysPull = AlwaysPull };
}
