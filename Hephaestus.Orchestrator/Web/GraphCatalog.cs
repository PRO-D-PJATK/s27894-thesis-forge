using System.Xml;
using Hephaestus.Core;
using Hephaestus.Orchestrator.Configuration;

namespace Hephaestus.Orchestrator.Web;

public sealed record GraphEntry(string File, string? Name, int Units, string? Error);

public class GraphCatalog(AppOptions options)
{
    private readonly string _directory = Path.Combine(AppContext.BaseDirectory, options.Execution.JobsDirectory);

    public IReadOnlyList<GraphEntry> List() =>
        Directory.EnumerateFiles(_directory, "*.stategraph")
            .Order(StringComparer.OrdinalIgnoreCase)
            .Select(Describe)
            .ToList();

    public string PathOf(string file)
    {
        var path = Path.Combine(_directory, file);
        if (Path.GetFileName(file) != file || !File.Exists(path))
        {
            throw new FileNotFoundException($"Stategraph '{file}' not found.");
        }

        return path;
    }

    private static GraphEntry Describe(string path)
    {
        var file = Path.GetFileName(path);
        try
        {
            var graph = StateGraphLoader.Load(path);
            return new GraphEntry(file, graph.Name, graph.Units.Count, null);
        }
        catch (Exception e) when (e is InvalidDataException or XmlException or IOException)
        {
            return new GraphEntry(file, null, 0, e.Message);
        }
    }
}
