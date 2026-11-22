namespace Hephaestus.Core.Execution;

public static class Topology
{
    public static IReadOnlyList<BoundUnit> Sort(IReadOnlyList<BoundUnit> units)
    {
        var byName = new Dictionary<string, BoundUnit>();
        foreach (var unit in units)
        {
            if (!byName.TryAdd(unit.Name, unit))
            {
                throw new InvalidDataException($"Unit name '{unit.Name}' is used more than once.");
            }
        }

        foreach (var unit in units)
        {
            var unknown = unit.Options.DependsOn.Where(d => !byName.ContainsKey(d)).ToList();
            if (unknown.Count > 0)
            {
                throw new InvalidDataException(
                    $"Unit '{unit.Name}' depends on unknown unit(s) {string.Join(", ", unknown)}.");
            }
        }

        var sorted = new List<BoundUnit>(units.Count);
        var done = new HashSet<string>();
        var path = new List<string>();

        void Visit(BoundUnit unit)
        {
            if (done.Contains(unit.Name))
            {
                return;
            }

            var cycleStart = path.IndexOf(unit.Name);
            if (cycleStart >= 0)
            {
                throw new InvalidDataException(
                    $"Units form a cycle: {string.Join(" -> ", path[cycleStart..].Append(unit.Name))}.");
            }

            path.Add(unit.Name);
            foreach (var dependency in unit.Options.DependsOn)
            {
                Visit(byName[dependency]);
            }

            path.RemoveAt(path.Count - 1);
            done.Add(unit.Name);
            sorted.Add(unit);
        }

        foreach (var unit in units)
        {
            Visit(unit);
        }

        return sorted;
    }
}
