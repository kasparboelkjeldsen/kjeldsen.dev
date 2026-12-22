using System.Text.Json.Nodes;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Composing;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.ContentTypeEditing;
using Umbraco.Cms.Core.PropertyEditors;
using Umbraco.Cms.Core.Serialization;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Services.ContentTypeEditing;
using Umbraco.Cms.Infrastructure.Migrations;

namespace kjeldsen.backend.code.blocks;

public record BlockMigrationServices(
    IContentTypeService ContentTypes,
    IContentTypeEditingService Editing,
    IContentTypeContainerService Folders,
    IDataTypeService DataTypes,
    PropertyEditorCollection Editors,
    IConfigurationEditorJsonSerializer Json);

public class BlockMigrationComposer : IComposer
{
    public void Compose(IUmbracoBuilder builder) => builder.Services.AddTransient<BlockMigrationServices>();
}

/// <summary>
/// A migration step that makes element types and gives them a place in the default grid. In a plan rather than by
/// hand in the backoffice, so a block and the code behind it arrive in the same deploy. Whatever is there already
/// is left as it is. Every key is fixed and the same as in the uSync export, so a later import finds these instead
/// of adding to them.
/// </summary>
public abstract class AddBlocksMigration : AsyncMigrationBase
{
    protected static readonly Guid Textstring = new("0cc0eba1-9960-42c9-bf9b-60e150b429ae");
    protected static readonly Guid Textarea = new("c6bac0dd-4ab9-45b1-8e30-e4b619ee5da3");
    protected static readonly Guid Numeric = new("2e6d3631-066e-44b8-aec4-96f09099b2b5");
    private static readonly Guid DefaultGrid = new("475d7db3-8fd4-41c9-b98d-a50547358bfb");

    private readonly BlockMigrationServices _services;

    protected AddBlocksMigration(IMigrationContext context, BlockMigrationServices services) : base(context) => _services = services;

    protected abstract Task AddBlocks();

    protected override async Task MigrateAsync()
    {
        if (await _services.DataTypes.GetAsync(DefaultGrid) is null)
        {
            // A blank database, before uSync has filled it. The blocks and the grid come with that import.
            Logger.LogInformation("No default grid yet: {Migration} leaves its blocks to the uSync import", GetType().Name);
            return;
        }

        await AddBlocks();

        // The step runs with notifications suppressed, so nothing else tells the published cache.
        RebuildCache = true;
    }

    protected static ContentTypePropertyTypeModel Property(string key, int order, string alias, string name, Guid dataType, string description, bool mandatory = false) => new()
    {
        Key = new Guid(key),
        Alias = alias,
        Name = name,
        DataTypeKey = dataType,
        Description = description,
        SortOrder = order,
        Validation = new PropertyTypeValidation { Mandatory = mandatory },
    };

    protected async Task AddBlock(Guid key, string alias, Guid group, string name, string icon, string description, params ContentTypePropertyTypeModel[] properties)
    {
        if (_services.ContentTypes.Get(alias) is not null)
        {
            return;
        }

        foreach (var property in properties)
        {
            property.ContainerKey = group;
        }

        var folder = (await _services.Folders.GetAsync("blocks", 1)).FirstOrDefault();
        var attempt = await _services.Editing.CreateAsync(new ContentTypeCreateModel
        {
            Key = key,
            Alias = alias,
            Name = name,
            Icon = icon,
            Description = description,
            IsElement = true,
            ContainerKey = folder?.Key,
            Containers = [new ContentTypePropertyContainerModel { Key = group, Name = "Content", Type = "Group" }],
            Properties = properties,
        }, Constants.Security.SuperUserKey);
        if (attempt.Success == false)
        {
            throw new InvalidOperationException($"Could not create the element type {alias}: {attempt.Status}");
        }

        Logger.LogInformation("Created element type {Alias}", alias);
    }

    protected async Task AddDataType(Guid key, string name, string editorAlias, string editorUiAlias, IDictionary<string, object> configuration)
    {
        if (await _services.DataTypes.GetAsync(key) is not null)
        {
            return;
        }

        if (_services.Editors.TryGet(editorAlias, out var editor) == false)
        {
            throw new InvalidOperationException($"No property editor called {editorAlias}");
        }

        var attempt = await _services.DataTypes.CreateAsync(new DataType(editor, _services.Json)
        {
            Key = key,
            Name = name,
            EditorUiAlias = editorUiAlias,
            DatabaseType = ValueTypes.ToStorageType(editor.GetValueEditor().ValueType),
            ConfigurationData = configuration,
        }, Constants.Security.SuperUserKey);
        if (attempt.Success == false)
        {
            throw new InvalidOperationException($"Could not create the data type {name}: {attempt.Status}");
        }

        Logger.LogInformation("Created data type {Name}", name);
    }

    protected async Task AllowInGrid(Guid elementType, params int[] spans)
    {
        var grid = await _services.DataTypes.GetAsync(DefaultGrid)
            ?? throw new InvalidOperationException("The default grid is gone");

        // The configuration comes in as whatever the serializer made of it; as JSON it is one shape to work on.
        var blocks = JsonNode.Parse(_services.Json.Serialize(grid.ConfigurationData["blocks"]))!.AsArray();
        if (blocks.Any(b => Guid.TryParse(b?["contentElementTypeKey"]?.ToString(), out var key) && key == elementType))
        {
            return;
        }

        blocks.Add(new JsonObject
        {
            ["contentElementTypeKey"] = elementType.ToString(),
            ["allowAtRoot"] = true,
            ["allowInAreas"] = true,
            ["columnSpanOptions"] = new JsonArray(spans.Select(s => (JsonNode)new JsonObject { ["columnSpan"] = s }).ToArray()),
        });

        grid.ConfigurationData = new Dictionary<string, object>(grid.ConfigurationData)
        {
            ["blocks"] = _services.Json.Deserialize<object>(blocks.ToJsonString())!,
        };
        var attempt = await _services.DataTypes.UpdateAsync(grid, Constants.Security.SuperUserKey);
        if (attempt.Success == false)
        {
            throw new InvalidOperationException($"Could not allow {elementType} in the default grid: {attempt.Status}");
        }
    }
}
