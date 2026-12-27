using System.Text.Json;

namespace kjeldsen.backend.code.engage.Models;

public class ClientCollectDto
{
    public string? PageViewGuid { get; set; }
    public TimeOnPage? TimeOnPage { get; set; }
    public ScrollDepth? ScrollDepth { get; set; }
    // Passed on to Engage as they came.
    public List<JsonElement>? Links { get; set; }
    public List<JsonElement>? Events { get; set; }
    public List<JsonElement>? Videos { get; set; }
    public List<JsonElement>? UmbracoForms { get; set; }
    public string? Version { get; set; }
    public string? ExternalVisitorId { get; set; }
    public DateTime? ServerReceivedAt { get; set; }
}

public class ScrollDepth
{
    public int Pixels { get; set; }
    public int Percentage { get; set; }
}

public class TimeOnPage
{
    public int TotalTimeMillis { get; set; }
    public int EngagedTimeMillis { get; set; }
}