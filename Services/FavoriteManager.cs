using System.Text;
using System.Text.RegularExpressions;
using TargetCS_Gaming.org.Helpers;
using TargetCS_Gaming.org.Models;

namespace TargetCS_Gaming.org.Services;

public class FavoriteManager
{
    private static readonly Regex AddressFieldPattern = new(
        "\"address\"\\s+\"([^\"]*)\"",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    public string Backup(string file)
    {
        if (!File.Exists(file))
            throw new FileNotFoundException("ServerBrowser.vdf was not found.", file);

        return BackupStore.Snapshot(file);
    }

    /// <summary>Servers from the list that are not already in the file. Nothing is written.</summary>
    public IReadOnlyList<ServerEntry> PendingAdditions(string file, IEnumerable<ServerEntry> servers)
    {
        if (!File.Exists(file))
            throw new FileNotFoundException("ServerBrowser.vdf was not found.", file);

        var bytes = File.ReadAllBytes(file);
        var text = DetectEncoding(bytes).GetString(bytes);
        return Filter(servers, ExistingAddresses(text)).ToList();
    }

    public int AddServers(string file, IEnumerable<ServerEntry> servers)
    {
        if (!File.Exists(file))
            throw new FileNotFoundException("ServerBrowser.vdf was not found.", file);

        var originalBytes = File.ReadAllBytes(file);
        var encoding = DetectEncoding(originalBytes);
        var text = encoding.GetString(originalBytes);
        var newline = text.Contains("\r\n") ? "\r\n" : "\n";

        var pending = Filter(servers, ExistingAddresses(text)).ToList();
        if (pending.Count == 0)
            return 0;

        foreach (var server in pending)
            text = InsertEntry(text, server, newline);

        // Write to a temp file and rename, so an interrupted write can't corrupt the server list.
        var temp = file + ".tmp";
        File.WriteAllBytes(temp, encoding.GetBytes(text));
        File.Move(temp, file, overwrite: true);

        return pending.Count;
    }

    private static HashSet<string> ExistingAddresses(string text)
    {
        var result = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (Match match in AddressFieldPattern.Matches(text))
        {
            if (Validation.TryParseServerAddress(match.Groups[1].Value, out var host, out var port))
                result.Add(Validation.NormalizeAddress(host, port));
        }

        return result;
    }

    private static IEnumerable<ServerEntry> Filter(IEnumerable<ServerEntry> servers, HashSet<string> existing)
    {
        var seen = new HashSet<string>(existing, StringComparer.OrdinalIgnoreCase);

        foreach (var server in servers)
        {
            if (!Validation.TryParseServerAddress(server.Address, out var host, out var port))
                continue;

            var key = Validation.NormalizeAddress(host, port);
            if (!seen.Add(key))
                continue;

            yield return new ServerEntry
            {
                Name = Validation.SanitizeServerName(server.Name, key),
                Address = key
            };
        }
    }

    private static string InsertEntry(string text, ServerEntry server, string newline)
    {
        var closingIndex = text.LastIndexOf('}');
        if (closingIndex < 0)
            throw new InvalidDataException("Invalid ServerBrowser.vdf structure.");

        var entry =
            $"{newline}\"favorite\"{newline}" +
            $"{{{newline}" +
            $"    \"name\"      \"{Escape(server.Name)}\"{newline}" +
            $"    \"address\"   \"{Escape(server.Address)}\"{newline}" +
            $"    \"lastplayed\" \"0\"{newline}" +
            $"}}{newline}";

        return text[..closingIndex] + entry + text[closingIndex..];
    }

    private static string Escape(string value) =>
        value.Replace("\\", "\\\\").Replace("\"", "\\\"");

    private static Encoding DetectEncoding(byte[] bytes)
    {
        if (bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF)
            return new UTF8Encoding(true);

        if (bytes.Length >= 2 && bytes[0] == 0xFF && bytes[1] == 0xFE)
            return Encoding.Unicode;

        if (bytes.Length >= 2 && bytes[0] == 0xFE && bytes[1] == 0xFF)
            return Encoding.BigEndianUnicode;

        return new UTF8Encoding(false);
    }
}
