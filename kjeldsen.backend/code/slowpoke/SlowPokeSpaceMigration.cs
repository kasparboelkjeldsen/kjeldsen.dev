using Microsoft.Extensions.Logging;
using NPoco;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Composing;
using Umbraco.Cms.Core.Migrations;
using Umbraco.Cms.Core.Scoping;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Infrastructure.Migrations;
using Umbraco.Cms.Infrastructure.Migrations.Upgrade;
using Umbraco.Cms.Infrastructure.Persistence.DatabaseAnnotations;

namespace kjeldsen.backend.code.slowpoke;

/// <summary>
/// The one table behind SlowPokeSpaceController: an ordered list of encrypted edits per team space.
/// See knowledge/slowpoke-space.md.
/// </summary>
public class SlowPokeSpaceMigrationComposer : ComponentComposer<SlowPokeSpaceMigrationComponent>
{
}

public class SlowPokeSpaceMigrationComponent : IAsyncComponent
{
    private readonly ICoreScopeProvider _coreScopeProvider;
    private readonly IMigrationPlanExecutor _migrationPlanExecutor;
    private readonly IKeyValueService _keyValueService;
    private readonly IRuntimeState _runtimeState;

    public SlowPokeSpaceMigrationComponent(
        ICoreScopeProvider coreScopeProvider,
        IMigrationPlanExecutor migrationPlanExecutor,
        IKeyValueService keyValueService,
        IRuntimeState runtimeState)
    {
        _coreScopeProvider = coreScopeProvider;
        _migrationPlanExecutor = migrationPlanExecutor;
        _keyValueService = keyValueService;
        _runtimeState = runtimeState;
    }

    public async Task InitializeAsync(bool isRestarting, CancellationToken cancellationToken)
    {
        if (_runtimeState.Level < RuntimeLevel.Run)
        {
            return;
        }

        var plan = new MigrationPlan("SlowPokeSpace");
        plan.From(string.Empty)
            .To<AddSlowPokeSpaceTable>("slowpoke-space-db")
            .To<AddSlowPokeMemberTable>("slowpoke-space-members");
        await new Upgrader(plan).ExecuteAsync(_migrationPlanExecutor, _coreScopeProvider, _keyValueService);
    }

    public Task TerminateAsync(bool isRestarting, CancellationToken cancellationToken) => Task.CompletedTask;
}

public class AddSlowPokeSpaceTable : AsyncMigrationBase
{
    public AddSlowPokeSpaceTable(IMigrationContext context) : base(context)
    {
    }

    protected override Task MigrateAsync()
    {
        if (TableExists(SlowPokeSpaceEvent.TableName) == false)
        {
            Create.Table<SlowPokeSpaceEvent>().Do();
            Logger.LogInformation("Created table {TableName}", SlowPokeSpaceEvent.TableName);
        }

        return Task.CompletedTask;
    }
}

public class AddSlowPokeMemberTable : AsyncMigrationBase
{
    public AddSlowPokeMemberTable(IMigrationContext context) : base(context)
    {
    }

    protected override Task MigrateAsync()
    {
        if (TableExists(SlowPokeSpaceMember.TableName) == false)
        {
            Create.Table<SlowPokeSpaceMember>().Do();
            Logger.LogInformation("Created table {TableName}", SlowPokeSpaceMember.TableName);
        }

        return Task.CompletedTask;
    }
}

/// <summary>
/// A member of a team space added by another member (an invite), as the hash of their token: the token itself is
/// never sent here. The admins in the setting SlowPoke:Space:Members are not in this table.
/// </summary>
[TableName(TableName)]
[PrimaryKey("Id", AutoIncrement = true)]
[ExplicitColumns]
public class SlowPokeSpaceMember
{
    public const string TableName = "kjeldsendev_slowpoke_member";

    [PrimaryKeyColumn(AutoIncrement = true, IdentitySeed = 1)]
    [Column("Id")]
    public int Id { get; set; }

    [Column("Space")]
    [Length(64)]
    public required string Space { get; set; }

    [Column("Name")]
    [Length(39)]
    public required string Name { get; set; }

    [Column("Hash")]
    [Length(64)]
    [Index(IndexTypes.UniqueNonClustered, Name = "IX_kjeldsendev_slowpoke_member_hash", ForColumns = "Hash")]
    public required string Hash { get; set; }

    [Column("AddedBy")]
    [Length(39)]
    public required string AddedBy { get; set; }

    [Column("Added")]
    public DateTime Added { get; set; }

    /// <summary>Null until the token is first used; an invite never used expires.</summary>
    [Column("LastSeen")]
    [NullSetting(NullSetting = NullSettings.Null)]
    public DateTime? LastSeen { get; set; }
}

/// <summary>
/// One edit of a team space, as SlowPoke sent it: the server cannot read Blob (AES-256-GCM with a key only the team
/// has). Seq is the order every SlowPoke reads in; Author is taken from the token that posted it, never from the body.
/// </summary>
[TableName(TableName)]
[PrimaryKey("Seq", AutoIncrement = true)]
[ExplicitColumns]
public class SlowPokeSpaceEvent
{
    public const string TableName = "kjeldsendev_slowpoke_event";

    [PrimaryKeyColumn(AutoIncrement = true, IdentitySeed = 1)]
    [Column("Seq")]
    public long Seq { get; set; }

    [Column("Space")]
    [Length(64)]
    public required string Space { get; set; }

    [Column("EventId")]
    [Length(40)]
    [Index(IndexTypes.UniqueNonClustered, Name = "IX_kjeldsendev_slowpoke_event_space_id", ForColumns = "Space,EventId")]
    public required string EventId { get; set; }

    [Column("Author")]
    [Length(39)]
    public required string Author { get; set; }

    [Column("Blob")]
    [SpecialDbType(SpecialDbTypes.NVARCHARMAX)]
    public required string Blob { get; set; }

    [Column("Received")]
    public DateTime Received { get; set; }
}
