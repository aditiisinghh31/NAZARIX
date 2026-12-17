namespace Nazarix.Application.DTOs;

public sealed record AnalysisCapabilityDto(
    string Capability,
    bool Available,
    string Detail);
