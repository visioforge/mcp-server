using System.ComponentModel;
using System.Text;
using ModelContextProtocol.Server;
using VisioForge.MCP.Server.Index;

namespace VisioForge.MCP.Server.Tools;

[McpServerToolType]
public static class MediaBlockTools
{
    [McpServerTool(ReadOnly = true, Idempotent = true, OpenWorld = false), Description(
        "List available VisioForge media blocks, optionally filtered by category. " +
        "Media blocks are the building blocks of media processing pipelines. " +
        "Categories include: Sources, Sinks, VideoEncoders, AudioEncoders, VideoDecoders, " +
        "VideoProcessing, AudioProcessing, AudioRendering, VideoRendering, Demuxers, Parsers, " +
        "OpenGL, OpenCV, Nvidia, Decklink, AWS, RTSPServer, Bridge, Special, Outputs.")]
    public static string ListMediaBlocks(
        ApiIndexService index,
        [Description("Optional category to filter by (e.g., 'Sources', 'Sinks', 'VideoEncoders'). Leave empty to list all categories with their blocks.")]
        string? category = null)
    {
        var sb = new StringBuilder();

        if (string.IsNullOrEmpty(category))
        {
            // List all categories with block counts
            sb.AppendLine("# VisioForge Media Block Categories\n");
            foreach (var cat in index.Data.MediaBlockCategories)
            {
                sb.AppendLine($"## {cat.Name} ({cat.Blocks.Count} blocks)");
                sb.AppendLine(cat.Description);
                sb.AppendLine($"Blocks: {string.Join(", ", cat.Blocks)}");
                sb.AppendLine();
            }

            var totalBlocks = index.Data.MediaBlockCategories.Sum(c => c.Blocks.Count);
            sb.AppendLine($"**Total: {totalBlocks} media blocks across {index.Data.MediaBlockCategories.Count} categories**");
        }
        else
        {
            var blocks = index.GetMediaBlocks(category);
            if (blocks.Count == 0)
            {
                sb.AppendLine($"No media blocks found in category '{category}'.");
                sb.AppendLine($"Available categories: {string.Join(", ", index.Data.MediaBlockCategories.Select(c => c.Name))}");
                return sb.ToString();
            }

            sb.AppendLine($"# Media Blocks: {category} ({blocks.Count} blocks)\n");
            foreach (var block in blocks.OrderBy(b => b.Name))
            {
                sb.AppendLine($"## {block.Name}");
                if (!string.IsNullOrEmpty(block.Summary))
                    sb.AppendLine(block.Summary);

                // Show pads
                if (block.Pads.Count > 0)
                {
                    var inputs = block.Pads.Where(p => p.Direction == "In").ToList();
                    var outputs = block.Pads.Where(p => p.Direction == "Out").ToList();
                    if (inputs.Count > 0)
                        sb.AppendLine($"  Inputs: {string.Join(", ", inputs.Select(p => $"{p.Name} ({p.MediaType})"))}");
                    if (outputs.Count > 0)
                        sb.AppendLine($"  Outputs: {string.Join(", ", outputs.Select(p => $"{p.Name} ({p.MediaType})"))}");
                }

                sb.AppendLine();
            }
        }

        return sb.ToString();
    }

    [McpServerTool(ReadOnly = true, Idempotent = true, OpenWorld = false), Description(
        "Get detailed information about a specific media block including its properties, methods, events, " +
        "input/output pads, constructor parameters, and documentation. " +
        "Use this to understand how to configure and use a specific media block in a pipeline.")]
    public static string GetMediaBlockInfo(
        ApiIndexService index,
        [Description("Name of the media block (e.g., 'H264EncoderBlock', 'RTSPSourceBlock', 'MP4SinkBlock'). Can be the short name or full qualified name.")]
        string blockName,
        [Description("Page of the method list (optional, default 1). The answer names the page count.")]
        int page = 1)
    {
        var cls = index.GetClassByName(blockName) ?? index.GetClassByFullName(blockName);
        if (cls == null)
        {
            // Try with "Block" suffix
            cls = index.GetClassByName(blockName + "Block");
        }

        if (cls == null)
        {
            return $"Media block '{blockName}' not found. Use list_media_blocks to see available blocks, or search_api to find blocks by keyword.";
        }

        return FormatClassDetails(cls, page);
    }

    internal static string FormatClassDetails(ClassInfo cls, int page = 1)
    {
        var sb = new StringBuilder();

        sb.AppendLine($"# {cls.Name}");
        sb.AppendLine($"**Namespace:** `{cls.Namespace}`");
        sb.AppendLine($"**Full Name:** `{cls.FullName}`");

        if (cls.BaseClass != null)
            sb.AppendLine($"**Base Class:** `{cls.BaseClass}`");
        if (cls.Interfaces.Count > 0)
            sb.AppendLine($"**Implements:** {string.Join(", ", cls.Interfaces.Select(i => $"`{i}`"))}");
        if (cls.IsMediaBlock && cls.MediaBlockCategory != null)
            sb.AppendLine($"**Category:** {cls.MediaBlockCategory}");
        if (cls.IsCoreSDK && cls.SdkModule != null)
            sb.AppendLine($"**SDK Module:** {cls.SdkModule}");

        sb.AppendLine();

        if (!string.IsNullOrEmpty(cls.Summary))
        {
            sb.AppendLine("## Summary");
            sb.AppendLine(cls.Summary);
            sb.AppendLine();
        }

        if (!string.IsNullOrEmpty(cls.Remarks))
        {
            sb.AppendLine("## Remarks");
            sb.AppendLine(cls.Remarks);
            sb.AppendLine();
        }

        // Pads
        if (cls.Pads.Count > 0)
        {
            sb.AppendLine("## Pads (Connection Points)");
            foreach (var pad in cls.Pads)
            {
                sb.AppendLine($"- **{pad.Name}** — Direction: {pad.Direction}, MediaType: {pad.MediaType}");
            }
            sb.AppendLine();
        }

        // #9: events come right after the constructors and every member takes one line,
        // so the handlers an app needs (OnError, OnStop) are never past a client's cut.
        // Methods are paged; get_method_signature has the full docs of each one.
        var methods = cls.Methods.OrderBy(m => m.Name).ToList();
        var pages = Math.Max(1, (methods.Count + MethodsPerPage - 1) / MethodsPerPage);
        if (page < 1 || page > pages)
            return $"Page {page} is out of range: {cls.Name} has {pages} page(s) of methods.";

        // Constructors
        if (cls.Constructors.Count > 0)
        {
            sb.AppendLine("## Constructors");
            foreach (var ctor in cls.Constructors)
            {
                var paramStr = string.Join(", ", ctor.Parameters.Select(p => $"{p.Type} {p.Name}"));
                sb.AppendLine($"- `{cls.Name}({paramStr})`{Brief(ctor.Summary)}");
            }
            sb.AppendLine();
        }

        // Events
        if (cls.Events.Count > 0)
        {
            sb.AppendLine("## Events");
            foreach (var evt in cls.Events.OrderBy(e => e.Name))
            {
                var typePart = !string.IsNullOrEmpty(evt.DelegateType) ? $" : `{evt.DelegateType}`" : "";
                sb.AppendLine($"- **{evt.Name}**{typePart}{Brief(evt.Summary)}");
            }
            sb.AppendLine();
        }

        // Properties
        if (cls.Properties.Count > 0)
        {
            sb.AppendLine("## Properties");
            foreach (var prop in cls.Properties.OrderBy(p => p.Name))
            {
                var typePart = !string.IsNullOrEmpty(prop.Type) ? $" : `{prop.Type}`" : "";
                sb.AppendLine($"- **{prop.Name}**{typePart}{Brief(prop.Summary)}");
            }
            sb.AppendLine();
        }

        // Methods
        if (methods.Count > 0)
        {
            sb.AppendLine(pages > 1 ? $"## Methods (page {page} of {pages})" : "## Methods");
            foreach (var method in methods.Skip((page - 1) * MethodsPerPage).Take(MethodsPerPage))
            {
                var paramStr = string.Join(", ", method.Parameters.Select(p =>
                    !string.IsNullOrEmpty(p.Type) ? $"{p.Type} {p.Name}" : p.Name));
                var returnPart = !string.IsNullOrEmpty(method.ReturnType) ? $"{method.ReturnType} " : "";
                var staticPart = method.IsStatic ? "static " : "";
                var asyncPart = method.IsAsync ? "async " : "";
                sb.AppendLine($"- `{staticPart}{asyncPart}{returnPart}{method.Name}({paramStr})`");
            }
            sb.AppendLine();
            var next = page < pages ? $" Pass page={page + 1} for the next ones." : "";
            sb.AppendLine(pages > 1
                ? $"*Methods page {page} of {pages} ({methods.Count} methods).{next} get_method_signature gives a method's full docs.*"
                : "*get_method_signature gives a method's full docs.*");
        }

        return sb.ToString();
    }

    private const int MethodsPerPage = 100;

    // The first sentence of a summary, as " — text", or nothing.
    private static string Brief(string? summary)
    {
        if (string.IsNullOrWhiteSpace(summary))
            return "";
        var text = summary.Trim().ReplaceLineEndings(" ");
        var dot = text.IndexOf(". ", StringComparison.Ordinal);
        return " — " + (dot > 0 ? text[..(dot + 1)] : text);
    }
}
