using System.Runtime.InteropServices.ComTypes;
using System.Threading.Channels;

namespace Hephaestus.Orchestrator.Logging;

internal sealed class TargetPipeline
{
    private readonly ILogTarget _target;
    private readonly TargetOptions _options;
    private readonly Channel<LogEvent> _channel;
    public Task Completion { get; }

    public TargetPipeline(ILogTarget target, TargetOptions options)
    {
        _target = target;
        _options = options;
        _channel = Channel.CreateBounded<LogEvent>(new BoundedChannelOptions(_options.QueueCapacity)
        {
            FullMode = BoundedChannelFullMode.DropOldest,
            SingleReader = true,
        });
        Completion = Task.Run(PumpAsync);
    }

    public void Enqueue(LogEvent message)
    {
        if (message.Level >= _options.MinimumLevel)
        {
            _channel.Writer.TryWrite(message);
        }
    }
    
    public void Complete() => _channel.Writer.TryComplete();


    private async Task PumpAsync()
    {
        var reader = _channel.Reader;
        var batch = new List<LogEvent>(_options.BatchSize);
        
        while (await reader.WaitToReadAsync())
        {
            var deadline = Task.Delay(_options.FlushInterval);
            while (batch.Count < _options.BatchSize)
            {
                while (batch.Count < _options.BatchSize && reader.TryRead(out var e))
                {
                    batch.Add(e);
                }

                if (batch.Count >= _options.BatchSize)
                {
                    break;
                }
                
                var more = reader.WaitToReadAsync().AsTask();
                if (await Task.WhenAny(more, deadline) == deadline || !await more)
                {
                    break;
                }
            }

            try
            {
                await _target.WriteAsync(batch, CancellationToken.None);
            }
            catch (Exception e)
            {
                await Console.Error.WriteLineAsync($"[{_target.GetType().Name}] dropped {batch.Count} events: {e.Message}");
            }
            batch.Clear();
        }
    }
    
    public ValueTask DisposeTargetAsync() => _target.DisposeAsync();
}