using HarmonyLib;
using Microsoft.Data.SqlClient;

namespace kjeldsen.backend.code.engage.Setup;

/// <summary>
/// Engage's initial schema script creates nonclustered columnstore indexes, which the production
/// database's tier (Azure SQL Standard S0) does not offer. With "EngageExtensions:NoColumnStore"
/// on, this patches Engage's embedded-resource loader to hand back that script without those
/// statements, unless the database says it can hold them.
///
/// It is a runtime patch because the script is an embedded resource of Umbraco.Engage.Common with
/// no extension point in front of it.
/// </summary>
public static class EngageNoColumnStoreBootstrap
{
    private const string LogPrefix = "[EngageNoColumnStore]";

    private static bool _wired;
    private static bool _patched;
    private static bool _columnstoreSupported;

    /// <summary>
    /// Call after the connection string is in configuration (AddSecrets) and before Umbraco boots:
    /// Engage reads the script during its own migrations.
    /// </summary>
    public static WebApplicationBuilder AddEngageNoColumnStorePatch(this WebApplicationBuilder builder)
    {
        if (_wired) return builder;
        _wired = true;

        if (!builder.Configuration.GetValue<bool>("EngageExtensions:NoColumnStore"))
            return builder;

        _columnstoreSupported = ProbeColumnstoreSupport(builder.Configuration.GetConnectionString("umbracoDbDSN"));

        // Umbraco.Engage.Common is usually not loaded this early, so patch when it arrives.
        TryPatch();
        if (!_patched)
            AppDomain.CurrentDomain.AssemblyLoad += OnAssemblyLoad;

        return builder;
    }

    /// <summary>
    /// Anything but a clear "yes" counts as unsupported: a script without the indexes still gives
    /// a working Engage, a script with them on a tier that refuses them does not.
    /// </summary>
    private static bool ProbeColumnstoreSupport(string? connectionString)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            Console.Error.WriteLine($"{LogPrefix} No umbracoDbDSN connection string to probe; the columnstore indexes are left out.");
            return false;
        }

        try
        {
            using var conn = new SqlConnection(connectionString);
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT SERVERPROPERTY('IsColumnstoreIndexSupported')";
            var scalar = cmd.ExecuteScalar();
            // SERVERPROPERTY returns sql_variant, so the CLR type depends on the server.
            return scalar is not null and not DBNull && Convert.ToInt32(scalar) == 1;
        }
        catch (Exception ex)
        {
            // Console, not ILogger: this runs before the host and its logging exist.
            Console.Error.WriteLine($"{LogPrefix} Could not ask the database about columnstore support; the indexes are left out. {ex.GetType().Name}: {ex.Message}");
            return false;
        }
    }

    private static void OnAssemblyLoad(object? sender, AssemblyLoadEventArgs e)
    {
        var name = e.LoadedAssembly.GetName().Name;
        if (!string.Equals(name, "Umbraco.Engage.Common", StringComparison.OrdinalIgnoreCase))
            return;

        TryPatch();
        if (_patched)
            AppDomain.CurrentDomain.AssemblyLoad -= OnAssemblyLoad;
    }

    private static void TryPatch()
    {
        if (_patched) return;

        var engageAsm = AppDomain.CurrentDomain.GetAssemblies()
            .FirstOrDefault(a => string.Equals(a.GetName().Name, "Umbraco.Engage.Common", StringComparison.OrdinalIgnoreCase));
        if (engageAsm == null) return;

        var type = engageAsm.GetType("Umbraco.Engage.Common.Utils.ResourceHelper", throwOnError: false);
        var method = type?.GetMethod("LoadEmbeddedResource",
            System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static,
            binder: null, types: new[] { typeof(string) }, modifiers: null);

        if (method == null) return;

        var harmony = new Harmony("engage.extensions.nocolumnstore.lazy");
        var postfix = new HarmonyMethod(typeof(ResourceHelperPostfix).GetMethod(nameof(ResourceHelperPostfix.Postfix),
            System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic));
        harmony.Patch(method, postfix: postfix);

        _patched = true;
    }

    private static class ResourceHelperPostfix
    {
        // Limited to the initial create script, where Engage creates these indexes. An upgrade
        // script that adds one would need this widened.
        private const string MustContain = "CreateInitialTables";
        private const string SqlSuffix = ".sql";

        internal static void Postfix(string resourceName, ref string __result)
        {
            if (string.IsNullOrEmpty(resourceName) || string.IsNullOrEmpty(__result))
                return;

            if (!resourceName.EndsWith(SqlSuffix, StringComparison.OrdinalIgnoreCase))
                return;

            if (!resourceName.Contains(MustContain, StringComparison.OrdinalIgnoreCase))
                return;

            // If the database supports columnstore, do nothing - let Engage create its NCCIs.
            if (_columnstoreSupported)
                return;

            var newline = __result.Contains("\r\n", StringComparison.Ordinal) ? "\r\n" : "\n";
            var lines = __result.Replace("\r\n", "\n").Split('\n').ToList();

            static bool IsCreateColumnstoreIndex(string line)
            {
                var s = line.AsSpan().Trim();
                return s.IndexOf("CREATE", StringComparison.OrdinalIgnoreCase) >= 0
                    && s.IndexOf("COLUMNSTORE", StringComparison.OrdinalIgnoreCase) >= 0
                    && s.IndexOf("INDEX", StringComparison.OrdinalIgnoreCase) >= 0;
            }

            // Remove only the CREATE ... COLUMNSTORE INDEX statement itself, found by tracking
            // parentheses forward from the CREATE line. Deliberately shape-independent: Engage
            // 17 wrote these blank-line separated and ending ")WITH (...) ON [PRIMARY]" with no
            // semicolon anywhere in the file, while Engage 18 ends them with ");" and nests them
            // inside the table's IF ... BEGIN ... END block.
            //
            // Do NOT scan backwards for a preceding comment header to use as the start of the
            // range. That was the previous approach, and against Engage 18 - where there is no
            // ")WITH" line to stop the forward scan - it swallowed the whole preceding CREATE
            // TABLE, silently dropping five core analytics tables from the schema.
            var ranges = new List<(int Start, int End)>();

            for (var i = 0; i < lines.Count; i++)
            {
                if (!IsCreateColumnstoreIndex(lines[i]))
                    continue;

                var depth = 0;
                var opened = false;
                var end = i;

                for (var k = i; k < lines.Count; k++)
                {
                    foreach (var c in lines[k])
                    {
                        if (c == '(') { depth++; opened = true; }
                        else if (c == ')') depth--;
                    }

                    end = k;

                    // The statement closes when the column list (and any trailing WITH (...))
                    // is balanced again; a terminating semicolon may or may not be present.
                    if (opened && depth <= 0)
                        break;
                }

                ranges.Add((i, end));
            }

            if (ranges.Count == 0)
                return;

            for (var idx = ranges.Count - 1; idx >= 0; idx--)
            {
                var (rangeStart, rangeEnd) = ranges[idx];
                var count = rangeEnd - rangeStart + 1;

                if (rangeStart >= 0 && count > 0 && rangeStart + count <= lines.Count)
                    lines.RemoveRange(rangeStart, count);
            }

            __result = string.Join(newline, lines);
        }
    }
}
