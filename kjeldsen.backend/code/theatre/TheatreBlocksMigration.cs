using kjeldsen.backend.code.blocks;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Composing;
using Umbraco.Cms.Core.Migrations;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Scoping;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Strings;
using Umbraco.Cms.Infrastructure.Migrations;
using Umbraco.Cms.Infrastructure.Migrations.Upgrade;

namespace kjeldsen.backend.code.theatre;

/// <summary>
/// The "Theatre" migration plan: the blocks of the paper theatre, and the poster a post hangs with on the blog's wall.
/// Only adds. Pages that were there before are shown in the new form by the frontend (server/utils/recast.ts)
/// and are not touched here. See knowledge/theatre.md.
/// </summary>
public class TheatreComposer : ComponentComposer<TheatreMigrationComponent>
{
}

public class TheatreMigrationComponent : IAsyncComponent
{
    private readonly ICoreScopeProvider _coreScopeProvider;
    private readonly IMigrationPlanExecutor _migrationPlanExecutor;
    private readonly IKeyValueService _keyValueService;
    private readonly IRuntimeState _runtimeState;

    public TheatreMigrationComponent(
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

        var plan = new MigrationPlan("Theatre");
        plan.From(string.Empty)
            .To<AddTheatreBlocks>("theatre-blocks")
            .To<AddPosterField>("theatre-poster");
        await new Upgrader(plan).ExecuteAsync(_migrationPlanExecutor, _coreScopeProvider, _keyValueService);
    }

    public Task TerminateAsync(bool isRestarting, CancellationToken cancellationToken) => Task.CompletedTask;
}

public class AddTheatreBlocks : AddBlocksMigration
{
    // Data types the site has already.
    private static readonly Guid RichText = new("52308e7d-8261-4ce2-9214-476a0277ca36");
    private static readonly Guid FullRichText = new("ca90c950-0aff-4e72-b976-a30b1ac57dad");
    private static readonly Guid ImagePicker = new("ad9f0cf2-bda2-45d5-9ea1-a63cfc873fd3");
    private static readonly Guid LinkPicker = new("b4e3535a-1753-47e2-8568-602cf8cfee6f");

    // And four lists to choose from.
    internal static readonly Guid Figure = new("bb07bbdd-9107-46bf-bfa7-a9a69b533ded");
    private static readonly Guid Look = new("5cd43fd8-d685-4841-9609-c39192c54f1a");
    private static readonly Guid Tone = new("40c00948-b988-483f-a37a-eea6ed86dde1");
    private static readonly Guid Paper = new("e49c4a9f-988e-4c79-b23c-e163d7837ec4");

    public AddTheatreBlocks(IMigrationContext context, BlockMigrationServices services) : base(context, services)
    {
    }

    protected override async Task AddBlocks()
    {
        // The names are those in the frontend's app/theatre/figures.ts. One that is not there shows nothing.
        await AddDropdown(Figure, "Paper Figure", "cat", "robot", "bell", "hotel", "cactus", "cloud", "mannequin", "guest", "mask", "cutout", "door", "bargain", "theatre", "tower", "chest", "rabbit", "kindness", "scissors", "room", "street", "night", "hotelcat");
        await AddDropdown(Look, "Line Block - Look", "epigraph", "spoken", "letter");
        await AddDropdown(Tone, "Aside Block - Tone", "note", "direction", "warning");
        await AddDropdown(Paper, "Cut-out Block - Paper", "sky", "rose", "blush", "gold", "white");

        await AddBlock(new Guid("250ac705-e160-4c52-baca-316ad2bcd763"), "actBlock", new Guid("1d0c5f29-da2e-4852-b332-82866909877f"), "Act Block", "icon-theater color-blue",
            "Opens a section of a post: a heading, numbered by itself, with a figure on a strip of stage. See knowledge/blocks.md.",
            Property("516773b2-ad02-431c-b4c7-d86a80b01ea5", 1, "title", "Title", Textstring, "The heading. It is numbered by the page (Act 1, Act 2) and is in the outline. **bold** and --italic-- work.", mandatory: true),
            Property("0b7635ff-b7d1-40e6-a7fc-fd3af0785675", 2, "text", "Text", Textarea, "Optional. A line or two under the heading. **bold** and --italic-- work."),
            Property("681fc1d4-53a9-49d6-a60a-0d6ee2787e36", 3, "figure", "Figure", Figure, "The paper figure to show. Empty means none. See knowledge/blocks.md for what each looks like."));
        await AllowInGrid(new Guid("250ac705-e160-4c52-baca-316ad2bcd763"), 12);

        await AddBlock(new Guid("240f3451-2383-4992-ae66-b4458cd7e202"), "lineBlock", new Guid("786594b6-db53-415c-a942-9aa97c3fbbd1"), "Line Block", "icon-quote color-blue",
            "One line that stands alone: an epigraph, something somebody said, or a letter. See knowledge/blocks.md.",
            Property("ccd58ea9-ea0b-4ef3-8bf6-585023ba247f", 1, "text", "Text", RichText, "The line.", mandatory: true),
            Property("c7e0cf27-b982-461f-8363-af90bb6cc90d", 2, "who", "Who", Textstring, "Who said it, or signed the letter. **bold** and --italic-- work."),
            Property("1b70e9aa-c2ad-4430-9aed-63487afea521", 3, "look", "Look", Look, "epigraph (when empty): centred between two rules. spoken: a speech bubble from the figure. letter: a sheet of paper, for something quoted at length."),
            Property("521440a3-8b84-44c2-bb3d-7230165b1214", 4, "figure", "Figure", Figure, "Who is speaking, for the spoken look."));
        await AllowInGrid(new Guid("240f3451-2383-4992-ae66-b4458cd7e202"), 6, 12);

        await AddBlock(new Guid("899b9de0-2ed4-443b-974a-e27bd5f90e36"), "entryBlock", new Guid("b88ead02-d61c-4c78-b5de-13a33544bb18"), "Dictionary Entry Block", "icon-book-alt color-blue",
            "A word and what it means, as in a dictionary. See knowledge/blocks.md.",
            Property("b6cd023b-1d00-4b79-8312-413aeacab7af", 1, "word", "Word", Textstring, "**bold** and --italic-- work.", mandatory: true),
            Property("014b3746-7cb2-477e-8e2f-48a3c4f8d3d2", 2, "sound", "Sound", Textstring, "Optional. How it is said, without the brackets."),
            Property("708146cc-c479-4def-acc9-84139f1d3950", 3, "kind", "Kind", Textstring, "Optional. noun, verb and so on."),
            Property("c14cfa4f-f852-4302-a3a9-f7767e93636a", 4, "text", "Text", RichText, "What it means.", mandatory: true));
        await AllowInGrid(new Guid("899b9de0-2ed4-443b-974a-e27bd5f90e36"), 12);

        await AddBlock(new Guid("88b46d3c-3248-4d06-bed9-90ea6a4a967b"), "programmeBlock", new Guid("24c4dccb-16be-4ed3-84e2-16ece006c73a"), "Programme Block", "icon-notepad color-blue",
            "The short version, on the gold insert of a programme. See knowledge/blocks.md.",
            Property("83c745aa-074f-4c53-bd0b-c57c29bcbc14", 1, "title", "Title", Textstring, "Empty means \"The short version\". **bold** and --italic-- work."),
            Property("c09e13f3-ba82-4c0b-96f9-6d388d0eef2b", 2, "text", "Text", RichText, "", mandatory: true));
        await AllowInGrid(new Guid("88b46d3c-3248-4d06-bed9-90ea6a4a967b"), 6, 12);

        await AddBlock(new Guid("a2f0c04b-0e89-49be-9cdb-b1aa973892c7"), "castBlock", new Guid("bbd59d1b-ab33-45b8-bf0f-72a20488e0e9"), "Cast Block", "icon-users color-blue",
            "Who plays whom: names and roles with dots between them. See knowledge/blocks.md.",
            Property("af6ebbfa-6c07-444f-87d7-192c1cf388ad", 1, "title", "Title", Textstring, "Empty means \"The cast\". **bold** and --italic-- work."),
            Property("fea0090e-8581-443a-809a-38189b9bd39d", 2, "rows", "Rows", Textarea, "One to a line: Name | role. **bold** and --italic-- work.", mandatory: true),
            Property("0e284eaa-a286-4c11-8b63-eaff67c0badc", 3, "note", "Note", Textstring, "Optional. Under the list. **bold** and --italic-- work."));
        await AllowInGrid(new Guid("a2f0c04b-0e89-49be-9cdb-b1aa973892c7"), 6, 12);

        await AddBlock(new Guid("f2a69c64-dcf7-4c83-84ea-b1e777d3ed2c"), "figuresBlock", new Guid("60ad5ad4-51b4-4c40-aa2d-be9728f71425"), "Numbers Block", "icon-calculator color-blue",
            "Two to four numbers, large, with a word or two under each. See knowledge/blocks.md.",
            Property("b923ee88-b93d-4d93-b00f-9a0e75a206c9", 1, "rows", "Rows", Textarea, "One to a line: 93 | runs. **bold** and --italic-- work.", mandatory: true),
            Property("15bf55c1-bd0f-4edd-b253-0a14f0efd709", 2, "note", "Note", Textstring, "Optional. Under the numbers. **bold** and --italic-- work."));
        await AllowInGrid(new Guid("f2a69c64-dcf7-4c83-84ea-b1e777d3ed2c"), 12);

        await AddBlock(new Guid("7ad0d59a-ab9f-475c-a3a9-5e155de50ca1"), "cutOutBlock", new Guid("588b9673-46a9-4c29-8ae9-c2f2571edfb9"), "Cut-out Block", "icon-cut color-blue",
            "A few words on coloured paper with a dashed line to cut along, and a figure on top. See knowledge/blocks.md.",
            Property("8241db34-8736-4ce4-a862-7b004b4b4734", 1, "title", "Title", Textstring, "**bold** and --italic-- work.", mandatory: true),
            Property("3f8e1aff-296d-456e-8d0b-d7a92fbd2691", 2, "text", "Text", RichText, ""),
            Property("064ececb-3bef-4b86-bb39-6e00662f74b1", 3, "figure", "Figure", Figure, "The paper figure to show. Empty means none. See knowledge/blocks.md for what each looks like."),
            Property("7f1dd76b-3d51-4801-865c-186aa14f5a34", 4, "paper", "Paper", Paper, "The colour of the paper. Empty means sky."));
        await AllowInGrid(new Guid("7ad0d59a-ab9f-475c-a3a9-5e155de50ca1"), 4, 6, 12);

        await AddBlock(new Guid("8d20d492-e980-43d6-8bc7-e0cb661b5640"), "asideBlock", new Guid("bada45c3-2859-4a1d-806e-b443c715ca90"), "Aside Block", "icon-chat color-blue",
            "Something said beside the story: a note, a stage direction or a warning. See knowledge/blocks.md.",
            Property("1af8cc71-ba69-4070-81f6-f973f43cf010", 1, "title", "Title", Textstring, "Optional. **bold** and --italic-- work."),
            Property("4cbcb66e-9e48-477e-99a3-caa42c961fe1", 2, "text", "Text", RichText, "", mandatory: true),
            Property("60e6826d-1a67-4360-a159-7e5d7a43a74a", 3, "tone", "Tone", Tone, "note (when empty), direction (in brackets and italics) or warning (mind the trapdoor)."));
        await AllowInGrid(new Guid("8d20d492-e980-43d6-8bc7-e0cb661b5640"), 6, 12);

        await AddBlock(new Guid("35f02251-27a3-43d7-a102-6eddf120c347"), "ticketBlock", new Guid("3ee091d4-033a-40f0-9662-05474e19f136"), "Ticket Block", "icon-ticket color-blue",
            "A ticket to another page: a stub with a picture, a few words and one link. See knowledge/blocks.md.",
            Property("ea4aca59-418c-4b12-a601-1dde76820225", 1, "title", "Title", Textstring, "**bold** and --italic-- work.", mandatory: true),
            Property("88c99ce2-3feb-4248-8543-8fa5ddfe749f", 2, "text", "Text", RichText, ""),
            Property("56681b96-f4e1-4594-90ed-750864cd0577", 3, "link", "Link", LinkPicker, "Where it goes. The first link is used.", mandatory: true),
            Property("ae45010c-d0c8-440f-a2c7-0c65b7eb05fb", 4, "linkText", "Link text", Textstring, "Empty means the link's own title."),
            Property("3fa12e1d-ab8c-454d-8a1e-e2fd23699691", 5, "figure", "Figure", Figure, "On the stub, when there is no image."),
            Property("30a5b64b-2bf3-4d82-98b1-527cbb691240", 6, "image", "Image", ImagePicker, "On the stub."));
        await AllowInGrid(new Guid("35f02251-27a3-43d7-a102-6eddf120c347"), 12);

        await AddBlock(new Guid("8e24e91a-0321-413a-9f90-3096e64a4580"), "comparisonBlock", new Guid("a9cd0b2a-e6c7-4b31-b495-f431ab6b610b"), "Comparison Block", "icon-split color-blue",
            "Two things face to face. See knowledge/blocks.md.",
            Property("3809b092-c0e2-4254-9319-7959e82ac55b", 1, "leftTitle", "Left title", Textstring, "**bold** and --italic-- work.", mandatory: true),
            Property("eaf3cc02-bc2a-42c5-8b6d-e5c3ce93ab16", 2, "leftText", "Left text", RichText, ""),
            Property("bee53cb1-7a78-4077-9042-ced4820fc809", 3, "leftFigure", "Left figure", Figure, "The paper figure to show. Empty means none. See knowledge/blocks.md for what each looks like."),
            Property("1cde167b-2399-474d-8a7d-50c5f699b13c", 4, "rightTitle", "Right title", Textstring, "**bold** and --italic-- work.", mandatory: true),
            Property("82d0716f-3dcf-40b0-90c6-1ef990641e5b", 5, "rightText", "Right text", RichText, ""),
            Property("7139852f-40b8-45ef-abbf-3e4d6b10f1d5", 6, "rightFigure", "Right figure", Figure, "The paper figure to show. Empty means none. See knowledge/blocks.md for what each looks like."),
            Property("62e8c88f-6052-4a17-bd8a-ff47a0cb3572", 7, "note", "Note", Textstring, "Optional. The verdict, under the two. **bold** and --italic-- work."));
        await AllowInGrid(new Guid("8e24e91a-0321-413a-9f90-3096e64a4580"), 12);

        await AddBlock(new Guid("13c2baa2-3d2b-4eed-8176-a4321f0ecfef"), "portraitBlock", new Guid("54c02d19-0236-49c0-8d4c-6d6a6d857595"), "Portrait Block", "icon-user color-blue",
            "Somebody: a photo on a stick, a name, labels and a few words. See knowledge/blocks.md.",
            Property("ef771088-163f-460d-8367-77a340c79c70", 1, "image", "Image", ImagePicker, "", mandatory: true),
            Property("41b5afc4-d840-4379-84e3-1bce34eedddc", 2, "who", "Name", Textstring, "**bold** and --italic-- work.", mandatory: true),
            Property("4c751f1c-257c-4203-b29b-5cd6851a6860", 3, "labels", "Labels", Textarea, "One to a line."),
            Property("8be8ada6-b878-47df-b82b-cd2542b0c4cc", 4, "text", "Text", FullRichText, ""));
        await AllowInGrid(new Guid("13c2baa2-3d2b-4eed-8176-a4321f0ecfef"), 12);
    }

    private Task AddDropdown(Guid key, string name, params string[] items) =>
        AddDataType(key, name, "Umbraco.DropDown.Single", "Umb.PropertyEditorUi.Dropdown.Single", new Dictionary<string, object>
        {
            ["items"] = items,
        });
}

/// <summary>A figure for a post's card on the blog. Without one the card shows the post's list image, as before.</summary>
public class AddPosterField : AsyncMigrationBase
{
    private const string Alias = "poster";

    private readonly IContentTypeService _contentTypes;
    private readonly IDataTypeService _dataTypes;
    private readonly IShortStringHelper _shortStringHelper;

    public AddPosterField(IMigrationContext context, IContentTypeService contentTypes, IDataTypeService dataTypes, IShortStringHelper shortStringHelper)
        : base(context)
    {
        _contentTypes = contentTypes;
        _dataTypes = dataTypes;
        _shortStringHelper = shortStringHelper;
    }

    protected override async Task MigrateAsync()
    {
        var post = _contentTypes.Get("blogPostPage");
        var figure = await _dataTypes.GetAsync(AddTheatreBlocks.Figure);
        if (post is null || figure is null || post.PropertyTypeExists(Alias))
        {
            // A blank database gets the field from the uSync import, like the blocks.
            return;
        }

        post.AddPropertyType(new PropertyType(_shortStringHelper, figure, Alias)
        {
            Key = new Guid("f19b4528-5176-4af1-b7dc-bcb2be2cef37"),
            Name = "Poster",
            Description = "The figure on the post's card on the blog. Empty means the list image.",
            SortOrder = 5,
        }, "sEO", "SEO");

        var attempt = await _contentTypes.UpdateAsync(post, Constants.Security.SuperUserKey);
        if (attempt.Success == false)
        {
            throw new InvalidOperationException($"Could not add the poster to the blog post: {attempt.Result}");
        }

        RebuildCache = true;
    }
}
