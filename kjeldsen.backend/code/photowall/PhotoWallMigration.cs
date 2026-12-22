using kjeldsen.backend.code.blocks;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Composing;
using Umbraco.Cms.Core.Migrations;
using Umbraco.Cms.Core.Scoping;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Infrastructure.Migrations;
using Umbraco.Cms.Infrastructure.Migrations.Upgrade;

namespace kjeldsen.backend.code.photowall;

/// <summary>
/// The "PhotoWall" migration plan: a picker for one media folder, and the Photo Wall block that shows what is in it.
/// Reading the folder is the frontend's work (server/utils/photo-wall.ts). See knowledge/blocks.md.
/// </summary>
public class PhotoWallComposer : ComponentComposer<PhotoWallMigrationComponent>
{
}

public class PhotoWallMigrationComponent : IAsyncComponent
{
    private readonly ICoreScopeProvider _coreScopeProvider;
    private readonly IMigrationPlanExecutor _migrationPlanExecutor;
    private readonly IKeyValueService _keyValueService;
    private readonly IRuntimeState _runtimeState;

    public PhotoWallMigrationComponent(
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

        var plan = new MigrationPlan("PhotoWall");
        plan.From(string.Empty).To<AddPhotoWallBlock>("photo-wall-block");
        await new Upgrader(plan).ExecuteAsync(_migrationPlanExecutor, _coreScopeProvider, _keyValueService);
    }

    public Task TerminateAsync(bool isRestarting, CancellationToken cancellationToken) => Task.CompletedTask;
}

public class AddPhotoWallBlock : AddBlocksMigration
{
    private static readonly Guid FolderPicker = new("3b9e6a70-8d15-4c2e-a4f7-6e1c0d5b8a92");
    private static readonly Guid Block = new("a07c4f3e-91d6-4b58-8e2a-5f3d7c6b1e04");

    public AddPhotoWallBlock(IMigrationContext context, BlockMigrationServices services) : base(context, services)
    {
    }

    protected override async Task AddBlocks()
    {
        await AddDataType(FolderPicker, "Media Folder Picker", "Umbraco.MediaPicker.Single", "Umb.PropertyEditorUi.MediaPicker.Single", new Dictionary<string, object>
        {
            ["enableLocalFocalPoint"] = false,
            ["filter"] = "f38bd2d7-65d0-48e6-95dc-87ce06ec2d3d",
        });

        await AddBlock(Block, "photoWallBlock", new Guid("c1f8d2b6-4a73-4e90-b5c8-7d2e9f0a3b16"), "Photo Wall Block", "icon-pictures-alt-2 color-blue",
            "Every picture in a media folder as a wall of framed prints with a note under each. One opens full screen. See knowledge/blocks.md.",
            Property("e4a1b7c3-5d28-4f96-9a0b-3c7e8d1f2a45", 1, "folder", "Folder", FolderPicker, "Tick the corner of a folder to pick it; a click in its middle opens it. Its pictures are shown in the folder's order, then those of the folders inside it.", mandatory: true),
            Property("f5b2c8d4-6e39-4a07-8b1c-4d8f9e2a3b56", 2, "note", "Note", Textstring, "Written under every picture. Empty means the name of the folder inside the chosen one that the picture is in, or the picture's own name. **bold** and --italic-- work."),
            Property("06c3d9e5-7f4a-4b18-9c2d-5e9a0f3b4c67", 3, "caption", "Caption", Textstring, "Optional. Under the whole wall. **bold** and --italic-- work."));

        await AllowInGrid(Block, 6, 12);
    }
}
