using System.ComponentModel.DataAnnotations;

namespace Forge.AI.Analyst;

public class ChatConfig
{
    [Required] public string Endpoint { get; set; } = "https://api.groq.com/openai/v1";
    [Required] public string Model { get; set; } = "openai/gpt-oss-120b";
    [Required] public string ApiKey { get; set; } = "";
    [Range(1, 1000)] public int MaxLogLines { get; set; } = 50;
}
