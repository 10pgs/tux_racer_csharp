// Tux Racer C# — portage d'Extreme Tux Racer (GPL v2+), sous GPL v3 ou ultérieure.
// Équivalent de CSPList / SPStrN / SPFloatN (src/spx.cpp de l'original).
using System.Globalization;
using System.Text;

namespace TuxRacer;

/// <summary>
/// Lecteur des fichiers .lst / .dim de l'original : une ligne qui commence par
/// '*' ouvre un enregistrement, les lignes suivantes sans '*' s'y ajoutent,
/// '#' commente une ligne. Les valeurs s'écrivent "[tag] valeur".
/// </summary>
public static class SpList
{

    public static List<string> Load(string path)
    {
        var records = new List<string>();
        // Les fichiers d'origine sont en Latin-1.
        foreach (var raw in File.ReadAllLines(path, Encoding.Latin1))
        {
            var line = raw.TrimEnd('\r', '\n');
            if (line.Length == 0 || line[0] == '#') continue;
            if (line[0] == '*' || records.Count == 0) records.Add(line);
            else records[^1] += line;
        }
        return records;
    }

    /// <summary>Texte qui suit "[tag]" jusqu'au prochain '[' (null si absent).</summary>
    public static string? Item(string record, string tag)
    {
        var key = "[" + tag + "]";
        int i = record.IndexOf(key, StringComparison.Ordinal);
        if (i < 0) return null;
        i += key.Length;
        int end = record.IndexOf('[', i);
        return (end < 0 ? record[i..] : record[i..end]).Trim();
    }

    public static string Str(string record, string tag, string def = "")
    {
        var s = Item(record, tag);
        return string.IsNullOrEmpty(s) ? def : s;
    }

    public static float Float(string record, string tag, float def = 0f)
    {
        var s = Item(record, tag);
        if (string.IsNullOrEmpty(s)) return def;
        var first = s.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)[0];
        return float.TryParse(first, NumberStyles.Float, CultureInfo.InvariantCulture, out var v) ? v : def;
    }

    public static int Int(string record, string tag, int def = 0) => (int)Float(record, tag, def);

    public static float[] Floats(string record, string tag, int count, float def)
    {
        var result = Enumerable.Repeat(def, count).ToArray();
        var s = Item(record, tag);
        if (string.IsNullOrEmpty(s)) return result;
        var parts = s.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        for (int i = 0; i < count && i < parts.Length; i++)
            if (float.TryParse(parts[i], NumberStyles.Float, CultureInfo.InvariantCulture, out var v))
                result[i] = v;
        return result;
    }
}
