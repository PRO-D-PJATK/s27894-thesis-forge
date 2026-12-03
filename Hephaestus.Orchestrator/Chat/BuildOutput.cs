namespace Hephaestus.Orchestrator.Chat;

public static class BuildOutput
{
    private const string Tag = "build_output";

    // The tag name is defused inside the text, so build output cannot close the fence and pose as instructions.
    public static string Fence(string text) =>
        $"<{Tag}>\n{text.Replace(Tag, "build-output", StringComparison.OrdinalIgnoreCase)}\n</{Tag}>";
}
