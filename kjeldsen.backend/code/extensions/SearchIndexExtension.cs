using Lucene.Net.Index;
using Lucene.Net.Store;
using Directory = System.IO.Directory;

namespace kjeldsen.backend.code.extensions;

/// <summary>
/// Throws away a search index with files missing, before Umbraco opens it.
/// </summary>
/// <remarks>
/// A restart in the middle of a clean deploy can leave half an index in <c>umbraco/Data/TEMP</c>, as on
/// 2026-12-26. Umbraco then fails on every query and on its own rebuild command, and at the next start
/// rebuilds only an index that is not there at all. So a damaged one is removed, and Umbraco makes it
/// again two minutes after boot. An index that opens is left alone.
/// </remarks>
public static class SearchIndexExtension
{
    public static WebApplicationBuilder RemoveDamagedSearchIndexes(this WebApplicationBuilder builder)
    {
        var root = Path.Combine(builder.Environment.ContentRootPath, "umbraco", "Data", "TEMP", "ExamineIndexes");
        // A logger of its own: the host and its logging do not exist yet.
        using var logging = LoggerFactory.Create(log => log.AddConsole());
        RemoveDamaged(root, logging.CreateLogger("SearchIndex"));
        return builder;
    }

    internal static void RemoveDamaged(string root, ILogger logger)
    {
        if (!Directory.Exists(root)) return;

        foreach (var folder in Directory.GetDirectories(root))
        {
            // An empty folder is an index about to be made, not a damaged one.
            if (Directory.GetFiles(folder).Length == 0) continue;

            try
            {
                using var index = FSDirectory.Open(folder);
                using var reader = DirectoryReader.Open(index);
            }
            catch (Exception damage)
            {
                logger.LogWarning(damage, "Search index {Index} is damaged and is removed, so that Umbraco rebuilds it.", Path.GetFileName(folder));
                try
                {
                    Directory.Delete(folder, recursive: true);
                }
                catch (Exception e)
                {
                    logger.LogError(e, "The damaged search index {Index} could not be removed.", Path.GetFileName(folder));
                }
            }
        }
    }
}
