namespace Hephaestus.Demo.Execution;

public class StateGraphExecutor(string path)
{
    public StateGraphExecutionContext ExecutionContext { get; set; } = new();
    public StateGraph Graph { get; set; } = StateGraphLoader.Load(path);

    public async Task ExecuteAsync()
    {
        await Console.Out.WriteLineAsync($"Executing {Graph.Name}");
        foreach (var unit in Graph.Units)
        {
            await unit.CreateAsync(ExecutionContext);
        }
    }
}

public class StateGraphExecutorBuilder
{
    public StateGraphExecutorBuilder(string path)
    {
        Executor = new(path);
    }

    public StateGraphExecutor Executor { get; set; }

    public StateGraphExecutorBuilder WithContext(StateGraphExecutionContext ctx)
    {
        Executor.ExecutionContext = ctx;
        return this;
    }
    
    public async Task ExecuteAsync()
        => await Executor.ExecuteAsync();
}