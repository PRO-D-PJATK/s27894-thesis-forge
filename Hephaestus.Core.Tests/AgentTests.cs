using Hephaestus.Orchestrator.Chat;
using Microsoft.Extensions.AI;
using Xunit.Abstractions;

namespace Hephaestus.Core.Tests;

public class AgentTests
{
    private readonly ITestOutputHelper _testOutputHelper;

    public AgentTests(ITestOutputHelper testOutputHelper)
    {
        _testOutputHelper = testOutputHelper;
    }

    [Fact]
    public async Task TestAgent()
    {
        var agent = AgentRegistry.CreateGroq("build-analyst", "BuildAnalyst",
            new() { Instructions = "You are a CI/CD assistant. Be concise." });
        var response = await agent.RunAsync("What does exit code 137 usually mean in a container?");
        _testOutputHelper.WriteLine(response.ToString());
    }

    [Fact]
    public async Task TestTools()
    {
        var tools = new BuildTools();
        var agent = AgentRegistry.CreateGroq("build-analyst", "BuildAnalyst",
            new()
            {
                Instructions = "You are a CI/CD assistant. Be concise.",
                Tools = [AIFunctionFactory.Create(tools.GetRun)]
            });
        var response = await agent.RunAsync("What's the status of build with id: 42?");
        _testOutputHelper.WriteLine(response.ToString());
    }
}