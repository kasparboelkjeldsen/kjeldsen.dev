using System.Text.RegularExpressions;
using kjeldsen.backend.code.engage.Models;
using Umbraco.Engage.Data.Analytics.Processed.Visitor;
using Umbraco.Engage.Infrastructure.Analytics.Goals;
using Umbraco.Engage.Infrastructure.Analytics.Processed;
using Umbraco.Engage.Infrastructure.Personalization.PersonalizationProfile;
using Umbraco.Engage.Infrastructure.Personalization.Segments;
using Umbraco.Engage.Infrastructure.Personalization.Services;
using Umbraco.Engage.Infrastructure.Profiles;

namespace kjeldsen.backend.code.engage.Dossiers;

public interface IVisitorDossierService
{
    /// <summary>The dossier, or null when Engage has not filed this visitor yet.</summary>
    VisitorDossier? Get(Guid visitorExternalId);
}

/// <summary>
/// Reads one visitor's dossier through Engage's own services.
///
/// Two sources. What the visitor did comes from the database, where Engage files it about a minute
/// after it happened. What Engage makes of them - personas and journey - comes from the live profile it
/// keeps in memory, which is what it personalizes by and is up to date at once.
/// </summary>
public partial class VisitorDossierService(
    IVisitorService visitors,
    IProfileService profiles,
    IPersonaService personas,
    ICustomerJourneyService journeys,
    ISegmentService segments,
    IGoalService goals,
    IPersonalizationVisitorProfileAccessor liveProfiles,
    ILatestSegments latestSegments) : IVisitorDossierService
{
    private const int MaxVisits = 10;
    private const int MaxPagesPerVisit = 40;

    public VisitorDossier? Get(Guid visitorExternalId)
    {
        var visitor = visitors.Get(visitorExternalId);
        if (visitor is null || visitor.VisitorType != VisitorType.Person)
            return null;

        var visits = profiles.GetSessionsByVisitor(visitor.Id, 0, MaxVisits, out var totalVisits).Select(ToVisit).ToList();
        var live = liveProfiles.EnsureVisitorProfile(visitorExternalId);

        return new VisitorDossier
        {
            FirstSeen = Utc(visitor.Created),
            LastSeen = visitor.LastActiveOn is { } last ? Utc(last) : null,
            Visits = visits,
            TotalVisits = (int)Math.Max(totalVisits, visits.Count),
            Personas = Personas(live),
            JourneySteps = JourneySteps(live),
            Segments = Segments(latestSegments.Get(visitorExternalId)),
            Goals = Goals(live),
        };
    }

    private DossierVisit ToVisit(ProfileSession session) => new(
        Utc(session.StartDate),
        session.ReferrerUrl,
        string.Join(' ', new[] { session.BrowserName, session.BrowserVersion }.Where(x => !string.IsNullOrWhiteSpace(x))),
        session.OperatingSystemName,
        session.Country,
        session.City,
        session.WasPersonalized,
        session.WasAbTested,
        profiles.GetPageviewsBySession(session.Id).OrderBy(p => p.Date).Take(MaxPagesPerVisit).Select(ToPage).ToList());

    private DossierPage ToPage(ProfilePageview page) => new(
        Utc(page.Date),
        page.Url,
        page.TimeOnPageInSeconds,
        page.EngagedTimeInSeconds,
        page.ScrollDepth is { } depth ? (int)Math.Round(depth <= 1 ? depth * 100 : depth) : null,
        page.IpAddress,
        page.AppliedPersonalizationId is not null,
        Notes(page));

    private List<DossierNote> Notes(ProfilePageview page) => profiles.GetEventHistoryForPageview(page.Id)
        .Where(e => e.Type is PageviewEventType.GoalCompletion or PageviewEventType.OutClick or PageviewEventType.Event or PageviewEventType.Video)
        .OrderBy(e => e.Timestamp)
        // Engage writes some of these as HTML for its own screen. This is data for ours.
        .Select(e => new DossierNote(e.Type.ToString(), Utc(e.Timestamp), e.Detail is null ? null : Tags().Replace(e.Detail, string.Empty)))
        .ToList();

    private List<DossierCandidate> Personas(PersonalizationVisitorProfile? live) => personas.GetAllPersonaGroups()
        .SelectMany(group => group.Personas.Select(p => new DossierCandidate(
            group.Title, p.Title, p.Description, p.Color,
            live?.PersonaScores.GetValueOrDefault(p.Id) ?? 0,
            live?.ActivePersonas.Contains(p.Id) ?? false)))
        .ToList();

    private List<DossierCandidate> JourneySteps(PersonalizationVisitorProfile? live) => journeys.GetAllCustomerJourneyGroups()
        .SelectMany(group => group.Steps.Select(s => new DossierCandidate(
            group.Title, s.Title, s.Description, s.Color,
            live?.CustomerJourneyStepScores.GetValueOrDefault(s.Id) ?? 0,
            live?.ActiveCustomerJourneySteps.Contains(s.Id) ?? false)))
        .ToList();

    private List<DossierSegment> Segments(IReadOnlyCollection<long> matched) => segments.GetAll()
        .OrderBy(s => s.SortOrder)
        .Select(s => new DossierSegment(s.Name, s.Description, matched.Contains(s.Id)))
        .ToList();

    private List<DossierGoal> Goals(PersonalizationVisitorProfile? live)
    {
        var names = goals.GetAll().ToDictionary(g => g.Id, g => g.Name);
        return (live?.GoalCompletions ?? [])
            .Where(c => names.ContainsKey(c.GoalId))
            .GroupBy(c => c.GoalId)
            .Select(c => new DossierGoal(names[c.Key], c.Count()))
            .ToList();
    }

    private static DateTime Utc(DateTime value) => DateTime.SpecifyKind(value, DateTimeKind.Utc);

    [GeneratedRegex("<[^>]*>")]
    private static partial Regex Tags();
}
