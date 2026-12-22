using kjeldsen.backend.code.blocks;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Composing;
using Umbraco.Cms.Core.Migrations;
using Umbraco.Cms.Core.Scoping;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Infrastructure.Migrations;
using Umbraco.Cms.Infrastructure.Migrations.Upgrade;

namespace kjeldsen.backend.code.humanvote;

/// <summary>
/// The "HumanVote" migration plan: the table the votes live in, then the two blocks that use it. Runs once per
/// database, on the first boot that has the code. See knowledge/human-vote.md.
/// </summary>
public class HumanVoteComposer : ComponentComposer<HumanVoteMigrationComponent>
{
    public override void Compose(IUmbracoBuilder builder)
    {
        base.Compose(builder);
        builder.Services.AddSingleton<HumanVotePolls>();
        builder.Services.AddSingleton<HumanVoteService>();
    }
}

public class HumanVoteMigrationComponent : IAsyncComponent
{
    private readonly ICoreScopeProvider _coreScopeProvider;
    private readonly IMigrationPlanExecutor _migrationPlanExecutor;
    private readonly IKeyValueService _keyValueService;
    private readonly IRuntimeState _runtimeState;

    public HumanVoteMigrationComponent(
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

        var plan = new MigrationPlan("HumanVote");
        plan.From(string.Empty)
            .To<AddHumanVoteTable>("human-vote-table")
            .To<AddHumanVoteBlocks>("human-vote-blocks");
        await new Upgrader(plan).ExecuteAsync(_migrationPlanExecutor, _coreScopeProvider, _keyValueService);
    }

    public Task TerminateAsync(bool isRestarting, CancellationToken cancellationToken) => Task.CompletedTask;
}

public class AddHumanVoteTable : AsyncMigrationBase
{
    public AddHumanVoteTable(IMigrationContext context) : base(context)
    {
    }

    protected override Task MigrateAsync()
    {
        if (TableExists(HumanVote.TableName) == false)
        {
            Create.Table<HumanVote>().Do();
            Logger.LogInformation("Created table {TableName}", HumanVote.TableName);
        }

        return Task.CompletedTask;
    }
}

/// <summary>
/// The Human Vote and Human Vote Table element types. The keys are the same as in uSync/v19.
/// </summary>
public class AddHumanVoteBlocks : AddBlocksMigration
{
    private static readonly Guid VoteBlock = new("6f1d2c58-3b7a-4e0f-9c46-8a5e7b1d9f20");
    private static readonly Guid TableBlock = new("d92b7e14-50c3-4f6a-b8e1-2c7f4a9d6e31");

    public AddHumanVoteBlocks(IMigrationContext context, BlockMigrationServices services) : base(context, services)
    {
    }

    protected override async Task AddBlocks()
    {
        await AddBlock(VoteBlock, "humanVoteBlock", new Guid("164f1ca2-c5c8-45d8-bc20-9c91a9da57a0"), "Human Vote Block", "icon-thumb-up color-blue",
            "A blind vote for the reader: two pictures at a time, pick the better one. See knowledge/human-vote.md.",
            Property("c3466329-2679-4a44-94e7-2367d4ab1747", 1, "poll", "Poll", Textstring, "Which vote this is: the name of a file in code/humanvote/polls. Empty means \"hotels\"."),
            Property("50bdbaba-4cfd-4bb8-ac9d-c358518d45bb", 2, "header", "Header", Textstring, "Optional. **bold** and --italic-- work."),
            Property("ea704f89-ae56-4e02-b7d8-9c631b29d77a", 3, "text", "Text", Textarea, "Optional. What the reader is asked to do. **bold** and --italic-- work."),
            Property("75f38f59-b6cf-432d-a8f4-caebf203d4f8", 4, "rounds", "Rounds", Numeric, "Pairs before the reader is told who made what, 1 to 20. Empty means 6."));

        await AddBlock(TableBlock, "humanVoteTableBlock", new Guid("21517c5c-aff6-466d-bf1b-21f0c7fb7c47"), "Human Vote Table Block", "icon-bar-chart color-blue",
            "The ranking of a Human Vote, with the AI judges' votes and the readers' votes together. Updates while the page is open.",
            Property("6d9f278c-83af-46a3-8627-87c63affde00", 1, "poll", "Poll", Textstring, "The same name as on the Human Vote Block. Empty means \"hotels\"."),
            Property("93eb8f72-2e77-4069-967d-4752af91d589", 2, "caption", "Caption", Textstring, "Optional. Shown under the table and read as its accessible name."));

        await AllowInGrid(VoteBlock, 12);
        await AllowInGrid(TableBlock, 12);
    }
}
