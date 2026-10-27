using Hephaestus.Demo;

const string path = @"C:\Users\Jakub\studia\praca\Hephaestus\Hephaestus.Demo\jobs\job.xml";
var project = ProjectLoader.Load(path);
var specs = project.Software.Select(ResourceBinder.Bind)
    .ToList();

foreach (var spec in specs)
{
    switch (spec)
    {
        case DotnetBuildSpec b:
            Console.WriteLine($"Starting Task [{b}]");
            await b.ExecuteAsync();
            break;
    }
}