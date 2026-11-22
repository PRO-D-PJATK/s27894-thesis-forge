using Hephaestus.Orchestrator.Containers;

namespace Hephaestus.Orchestrator.Execution;

public sealed class UnitFailedException(string unit, ContainerExit exit) : Exception(exit.TimedOut
    ? $"Unit '{unit}' timed out."
    : $"Unit '{unit}' failed with exit code {exit.ExitCode}.");
