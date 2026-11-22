namespace Hephaestus.Orchestrator.Containers;

public static class ImageReference
{
    public static (string Repository, string Tag) Split(string image)
    {
        var digestAt = image.IndexOf('@');
        if (digestAt >= 0)
        {
            return (image[..digestAt], image[(digestAt + 1)..]);
        }

        var tagColon = image.LastIndexOf(':');
        var hasTag = tagColon > image.LastIndexOf('/');
        return hasTag ? (image[..tagColon], image[(tagColon + 1)..]) : (image, "latest");
    }
}
