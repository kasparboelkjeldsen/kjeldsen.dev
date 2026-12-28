namespace kjeldsen.backend.code.engage.Models;

/// <summary>Everything Engage has filed about one visitor, put in the visitor's own terms.</summary>
public record VisitorDossier
{
    public required DateTime FirstSeen { get; init; }
    public DateTime? LastSeen { get; init; }

    public required IReadOnlyList<DossierVisit> Visits { get; init; }
    public required int TotalVisits { get; init; }

    public required IReadOnlyList<DossierCandidate> Personas { get; init; }
    public required IReadOnlyList<DossierCandidate> JourneySteps { get; init; }
    public required IReadOnlyList<DossierSegment> Segments { get; init; }
    public required IReadOnlyList<DossierGoal> Goals { get; init; }
}

/// <summary>One visit: Engage calls it a session.</summary>
public record DossierVisit(
    DateTime Started,
    string? CameFrom,
    string? Browser,
    string? OperatingSystem,
    string? Country,
    string? City,
    bool WasPersonalized,
    bool WasTested,
    IReadOnlyList<DossierPage> Pages);

public record DossierPage(
    DateTime Opened,
    string? Url,
    int? SecondsOpen,
    int? SecondsActive,
    int? ScrolledPercent,
    string? IpAddress,
    bool WasPersonalized,
    IReadOnlyList<DossierNote> Notes);

/// <summary>Something that happened on a page: a click out, an event, a goal, a film.</summary>
public record DossierNote(string Kind, DateTime? At, string? Text);

/// <summary>A persona or a step on the customer journey, with the points this visitor has for it.</summary>
public record DossierCandidate(string? Group, string? Name, string? Description, string? Color, int Score, bool IsMatch);

public record DossierSegment(string Name, string? Description, bool IsMatch);

public record DossierGoal(string Name, int Times);
