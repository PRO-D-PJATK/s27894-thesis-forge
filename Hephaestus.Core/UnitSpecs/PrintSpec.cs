namespace Hephaestus.Core.UnitSpecs;

[UnitType("Print")]
[DefaultImage("busybox:1.37")]
public class PrintSpec : IUnitSpec
{
    public string Name { get; set; } = "Print";
    public required string Message { get; set; }

    public UnitCommand Plan() => new(["echo", Message]);
}
