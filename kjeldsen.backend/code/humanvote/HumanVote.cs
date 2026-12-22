using NPoco;
using Umbraco.Cms.Infrastructure.Persistence.DatabaseAnnotations;

namespace kjeldsen.backend.code.humanvote;

/// <summary>
/// One reader's pick between two sites in a poll. SiteA and SiteB are the pair in alphabetical order, not the order
/// they were shown in, so the unique index holds a ballot to one vote per pair. A ballot is a random id the reader's
/// browser keeps; nothing here says who the reader is.
/// </summary>
[TableName(TableName)]
[PrimaryKey("Id", AutoIncrement = true)]
[ExplicitColumns]
public class HumanVote
{
    public const string TableName = "kjeldsendev_human_vote";

    [PrimaryKeyColumn(AutoIncrement = true, IdentitySeed = 1)]
    [Column("Id")]
    public int Id { get; set; }

    [Column("Poll")]
    [Length(40)]
    [Index(IndexTypes.UniqueNonClustered, Name = "IX_kjeldsendev_human_vote_ballot_pair", ForColumns = "Poll,Ballot,SiteA,SiteB")]
    public required string Poll { get; set; }

    [Column("Ballot")]
    public Guid Ballot { get; set; }

    [Column("SiteA")]
    [Length(16)]
    public required string SiteA { get; set; }

    [Column("SiteB")]
    [Length(16)]
    public required string SiteB { get; set; }

    [Column("Winner")]
    [Length(16)]
    public required string Winner { get; set; }

    [Column("Created")]
    public DateTime Created { get; set; }
}
