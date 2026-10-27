using Hephaestus.Demo;
using Hephaestus.Demo.ResourceSpecs;

const string path = "jobs/example.stategraph";
var project = ProjectLoader.Load(path);

foreach (var spec in project.Software)
{
    switch (spec)
    {
        case DotnetBuildSpec b:
            Console.WriteLine($"Starting Task [{b}]");
            await b.CreateAsync();
            break;
    }
}