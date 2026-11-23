using System.ClientModel;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using OpenAI;

namespace Hephaestus.Orchestrator.Chat;

public static class AgentRegistry
{
    public static AIAgent CreateGroq(string id, string name, ChatOptions options,
        string model = "openai/gpt-oss-120b")
    {
        var chatClient = new OpenAIClient(
                new ApiKeyCredential(Environment.GetEnvironmentVariable("GroqApiKey")!),
                new OpenAIClientOptions
                {
                    Endpoint = new Uri("https://api.groq.com/openai/v1")
                })
            .GetChatClient(model)
            .AsIChatClient();
        return new ChatClientAgent(chatClient, new ChatClientAgentOptions
        {
            Id = id,
            Name = name,
            ChatOptions = options,
        });
    }
}