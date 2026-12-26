using System.Diagnostics;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Extensions.AI;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats.Jpeg;
using SixLabors.ImageSharp.Processing;
using Umbraco.AI.Core.Chat;
using Umbraco.Cms.Core.IO;
using Umbraco.Cms.Core.Services;

namespace kjeldsen.backend.code.graphics;

public sealed record GeneratedGraphicsResult(string Svg, string Script, string Status);

/// <summary>
/// Asks the model for an SVG illustration and, when wanted, a GSAP timeline for it.
///
/// The conversation is one user turn: the brief, the site's palette, the output contract, and -
/// when the editor picked one - the reference photo, downscaled and attached as image content.
/// Umbraco.AI hands that through to the Anthropic provider as an image block. The reply is parsed
/// by delimiters rather than JSON because an SVG inside a JSON string is a mess of escaping that
/// models get wrong often enough to matter.
/// </summary>
public sealed partial class GeneratedGraphicsGenerator(
    IAIChatService chatService,
    IMediaService mediaService,
    MediaFileManager mediaFileManager,
    ILogger<GeneratedGraphicsGenerator> logger)
{
    // Anthropic takes images up to 8000 px / 5 MB; the originals here are 4-6k px photos.
    // 1280 px is plenty for "what is in this picture" and keeps the input tokens down.
    private const int ReferenceImageMaxSize = 1280;

    // An animated piece is 4-10k tokens of SVG plus script, but the model's thinking comes out of the same
    // allowance: at 16k a drawing that needed thought was cut off halfway through its markup. Only what is
    // used is paid for. The SDK insists on streaming for a limit this high.
    private const int MaxOutputTokens = 40000;

    private const string NotesMarker = "===NOTES===";
    private const string SvgMarker = "===SVG===";
    private const string ScriptMarker = "===SCRIPT===";
    private const string EndMarker = "===END===";

    public async Task<GeneratedGraphicsResult> GenerateAsync(GeneratedGraphicsRequest request, CancellationToken cancellationToken)
    {
        // Several graphics share a page, and SVG ids are document-global, so each gets its own id
        // prefix. Hashed rather than the key's first digits: keys minted in a batch can share those.
        var prefix = $"g{Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(request.MediaKey.ToByteArray()))[..6]}";
        var contents = new List<AIContent>();

        var reference = await LoadReferenceImageAsync(request.ReferenceMediaKey, cancellationToken);
        if (reference is not null)
        {
            contents.Add(new DataContent(reference.Value, "image/jpeg"));
        }

        contents.Add(new TextContent(UserPrompt(request, prefix, reference is not null)));

        var messages = new[]
        {
            new ChatMessage(ChatRole.System, SystemPrompt),
            new ChatMessage(ChatRole.User, contents),
        };

        var watch = Stopwatch.StartNew();
        // No temperature: the current models take none, and Umbraco.AI leaves it out of the request.
        var response = await chatService.StreamChatResponseAsync(
            chat => chat
                .WithAlias("generated-graphics")
                .WithName("Generated graphics")
                .WithDescription("Draws an SVG illustration (and a GSAP timeline) for a generatedGraphics media item")
                .WithProfile(GeneratedGraphics.ProfileAlias)
                .WithChatOptions(new ChatOptions { MaxOutputTokens = MaxOutputTokens }),
            messages,
            cancellationToken).ToChatResponseAsync(cancellationToken);
        watch.Stop();

        var text = response.Text;
        var (notes, svg, script) = Parse(text);

        if (string.IsNullOrWhiteSpace(svg))
        {
            logger.LogWarning("Model reply had no SVG. Reply starts: {Start}", text[..Math.Min(400, text.Length)]);
            throw new InvalidOperationException("The model did not return an SVG. Reply: " + text[..Math.Min(300, text.Length)]);
        }

        svg = Sanitize(svg);
        if (!request.Animate) script = string.Empty;

        var usage = response.Usage;
        var status = $"Generated {DateTime.UtcNow:u} by {response.ModelId ?? GeneratedGraphics.ProfileAlias} " +
                     $"in {watch.Elapsed.TotalSeconds:0}s; {usage?.InputTokenCount ?? 0} in / {usage?.OutputTokenCount ?? 0} out tokens; " +
                     $"svg {svg.Length:n0} chars, script {script.Length:n0} chars" +
                     (reference is null ? "" : "; reference image attached") +
                     (response.FinishReason == ChatFinishReason.Length ? "; WARNING: output was cut off at the token limit" : "") +
                     (notes.Length == 0 ? "" : $"\n\nModel's notes:\n{notes}");

        return new GeneratedGraphicsResult(svg, script, status);
    }

    /// <summary>
    /// The picked photo, read from the media file system (blob storage in every environment) and
    /// re-encoded as a modest JPEG. Null when nothing was picked or the file cannot be read - the
    /// drawing then goes ahead from the prompt alone.
    /// </summary>
    private async Task<ReadOnlyMemory<byte>?> LoadReferenceImageAsync(Guid? mediaKey, CancellationToken cancellationToken)
    {
        if (mediaKey is null) return null;

        var media = mediaService.GetById(mediaKey.Value);
        var src = media?.GetValue<string>(Umbraco.Cms.Core.Constants.Conventions.Media.File);
        if (string.IsNullOrWhiteSpace(src))
        {
            logger.LogWarning("Reference media {Key} has no file", mediaKey);
            return null;
        }

        // The image cropper stores JSON ({"src": "/media/..."}); a plain upload stores the path.
        if (src.TrimStart().StartsWith('{'))
        {
            using var doc = JsonDocument.Parse(src);
            src = doc.RootElement.TryGetProperty("src", out var s) ? s.GetString() : null;
        }
        if (string.IsNullOrWhiteSpace(src)) return null;

        var path = mediaFileManager.FileSystem.GetRelativePath(src);
        if (!mediaFileManager.FileSystem.FileExists(path))
        {
            logger.LogWarning("Reference media file {Path} not found", path);
            return null;
        }

        await using var stream = mediaFileManager.FileSystem.OpenFile(path);
        using var image = await Image.LoadAsync(stream, cancellationToken);
        image.Mutate(x => x.AutoOrient().Resize(new ResizeOptions
        {
            Mode = ResizeMode.Max,
            Size = new Size(ReferenceImageMaxSize, ReferenceImageMaxSize),
        }));

        using var output = new MemoryStream();
        await image.SaveAsJpegAsync(output, new JpegEncoder { Quality = 82 }, cancellationToken);
        return output.ToArray();
    }

    private static string UserPrompt(GeneratedGraphicsRequest request, string prefix, bool hasReference)
    {
        var sb = new StringBuilder();
        sb.AppendLine("Draw this illustration.");
        sb.AppendLine();
        sb.AppendLine("BRIEF:");
        sb.AppendLine(request.Prompt);
        sb.AppendLine();
        if (hasReference)
        {
            sb.AppendLine("A REFERENCE PHOTO is attached. Redraw it: keep its colours (including the background), its composition and its mood, as described in the system instructions. The brief above says what matters most and may add or change details; where it is silent, the photo decides.");
            sb.AppendLine();
        }
        sb.AppendLine("This is the picture people will remember the article by, so make it look better than it has to: a real scene with a foreground and a background, a strong silhouette, and one detail that makes them smile.");
        sb.AppendLine();
        sb.AppendLine($"ASPECT RATIO: {request.AspectRatio} (set the viewBox to match, e.g. 16:9 -> viewBox=\"0 0 1600 900\").");
        sb.AppendLine($"ID PREFIX: {prefix}- (every id in the SVG starts with this).");
        sb.AppendLine();
        if (request.Animate)
        {
            sb.AppendLine("ANIMATE: yes. Also write the GSAP timeline.");
            if (!string.IsNullOrWhiteSpace(request.AnimationPrompt))
            {
                sb.AppendLine("ANIMATION DIRECTION:");
                sb.AppendLine(request.AnimationPrompt);
            }
            else
            {
                sb.AppendLine("ANIMATION DIRECTION: your choice - make the scene's main action happen, the way a puppeteer would do it: gently, and with timing.");
            }
        }
        else
        {
            sb.AppendLine("ANIMATE: no. Leave the SCRIPT section empty.");
        }
        return sb.ToString();
    }

    private static (string Notes, string Svg, string Script) Parse(string text)
    {
        string notes = string.Empty, svg = string.Empty, script = string.Empty;

        var notesAt = text.IndexOf(NotesMarker, StringComparison.Ordinal);
        var svgAt = text.IndexOf(SvgMarker, StringComparison.Ordinal);
        var scriptAt = text.IndexOf(ScriptMarker, StringComparison.Ordinal);
        var endAt = text.LastIndexOf(EndMarker, StringComparison.Ordinal);

        if (notesAt >= 0 && svgAt > notesAt)
        {
            notes = text[(notesAt + NotesMarker.Length)..svgAt];
        }
        if (svgAt >= 0)
        {
            var from = svgAt + SvgMarker.Length;
            var to = scriptAt > from ? scriptAt : endAt > from ? endAt : text.Length;
            svg = text[from..to];
        }
        if (scriptAt >= 0)
        {
            var from = scriptAt + ScriptMarker.Length;
            var to = endAt > from ? endAt : text.Length;
            script = text[from..to];
        }

        // Fall back to the first <svg> element when the markers were dropped or mangled.
        if (string.IsNullOrWhiteSpace(svg))
        {
            var m = SvgElement().Match(text);
            if (m.Success) svg = m.Value;
        }
        else
        {
            var m = SvgElement().Match(svg);
            if (m.Success) svg = m.Value;
        }

        return (notes.Trim(), svg.Trim(), StripFence(script).Trim());
    }

    /// <summary>A model that fences the script in ```js anyway gets the fence removed.</summary>
    private static string StripFence(string s)
    {
        s = s.Trim();
        if (!s.StartsWith("```", StringComparison.Ordinal)) return s;
        var firstLineEnd = s.IndexOf('\n');
        if (firstLineEnd < 0) return string.Empty;
        s = s[(firstLineEnd + 1)..];
        var closing = s.LastIndexOf("```", StringComparison.Ordinal);
        return closing >= 0 ? s[..closing] : s;
    }

    /// <summary>
    /// The markup goes into the page with v-html, so the handful of ways SVG can carry script are
    /// cut out here regardless of what the model was told.
    /// </summary>
    private static string Sanitize(string svg)
    {
        svg = ScriptElement().Replace(svg, string.Empty);
        svg = EventAttribute().Replace(svg, string.Empty);
        svg = JavascriptHref().Replace(svg, "$1\"#\"");
        svg = ForeignObject().Replace(svg, string.Empty);
        return svg;
    }

    [GeneratedRegex(@"<svg[\s\S]*?</svg>", RegexOptions.IgnoreCase)]
    private static partial Regex SvgElement();

    [GeneratedRegex(@"<script[\s\S]*?</script>", RegexOptions.IgnoreCase)]
    private static partial Regex ScriptElement();

    [GeneratedRegex(@"\s+on[a-z]+\s*=\s*(""[^""]*""|'[^']*')", RegexOptions.IgnoreCase)]
    private static partial Regex EventAttribute();

    [GeneratedRegex(@"((?:xlink:)?href\s*=\s*)(""\s*javascript:[^""]*""|'\s*javascript:[^']*')", RegexOptions.IgnoreCase)]
    private static partial Regex JavascriptHref();

    [GeneratedRegex(@"<foreignObject[\s\S]*?</foreignObject>", RegexOptions.IgnoreCase)]
    private static partial Regex ForeignObject();
}
