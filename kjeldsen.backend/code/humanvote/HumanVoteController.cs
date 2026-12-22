using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Mvc;

namespace kjeldsen.backend.code.humanvote;

/// <summary>
/// The Human Vote: readers pick between two pictures without being told which model made them.
///
/// GET  /api/human-vote/{poll}/results            the ranking
/// POST /api/human-vote/{poll}/pair { ballot?, skip? }      a pair to choose between; skip is the ticket of one passed over
/// POST /api/human-vote/{poll}/vote { ticket, choice }      choice is "left" or "right"; answers with the next pair
///
/// Only the frontend calls this, with the Delivery API key in the Api-Key header; it is also where a visitor's
/// calls are counted (server/utils/human-vote.ts), since this side only ever sees the frontend's address.
/// </summary>
[ApiController]
[Route("api/human-vote/{poll}")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class HumanVoteController : ControllerBase
{
    private readonly HumanVotePolls _polls;
    private readonly HumanVoteService _votes;
    private readonly IConfiguration _configuration;

    public HumanVoteController(HumanVotePolls polls, HumanVoteService votes, IConfiguration configuration)
    {
        _polls = polls;
        _votes = votes;
        _configuration = configuration;
    }

    public record PairRequest(Guid? Ballot, string? Skip);
    public record VoteRequest(string? Ticket, string? Choice);

    [HttpGet("results")]
    public IActionResult Results(string poll) => Refusal(poll) ?? Ok(_votes.Results(poll));

    [HttpPost("pair")]
    public IActionResult Pair(string poll, [FromBody] PairRequest body) =>
        Refusal(poll) ?? Ok(new { pair = _votes.Next(poll, body.Ballot, body.Skip) });

    [HttpPost("vote")]
    public IActionResult Vote(string poll, [FromBody] VoteRequest body)
    {
        if (Refusal(poll) is { } refusal)
        {
            return refusal;
        }

        if (body.Choice is not ("left" or "right"))
        {
            return BadRequest(new { message = "choice is \"left\" or \"right\"." });
        }

        var (outcome, ballot) = _votes.Vote(poll, body.Ticket, body.Choice == "left");
        return outcome == VoteOutcome.BadTicket
            ? BadRequest(new { message = "That pair is no longer open. Ask for a new one." })
            : Ok(new { counted = outcome == VoteOutcome.Counted, pair = _votes.Next(poll, ballot) });
    }

    private IActionResult? Refusal(string poll)
    {
        var expected = _configuration["Umbraco:CMS:DeliveryApi:ApiKey"];
        var given = Request.Headers["Api-Key"].ToString();
        if (string.IsNullOrEmpty(expected) || !CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(given), Encoding.UTF8.GetBytes(expected)))
        {
            return Unauthorized(new { message = "Api-Key header missing or wrong." });
        }

        return _polls.Find(poll) is null ? NotFound(new { message = "No such poll." }) : null;
    }
}
