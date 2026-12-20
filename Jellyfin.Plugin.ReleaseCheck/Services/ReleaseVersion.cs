using System.Globalization;
using System.Text.RegularExpressions;

namespace Jellyfin.Plugin.ReleaseCheck.Services;

/// <summary>Numéro de version lu dans une étiquette GitHub (v12.4.0, 12.5.0-rc2…).</summary>
public sealed partial record ReleaseVersion(Version Number, string PreRelease) : IComparable<ReleaseVersion>
{
    public bool IsPreRelease => PreRelease.Length > 0;

    public static ReleaseVersion? TryParse(string? tag)
    {
        var match = TagRegex().Match(tag ?? string.Empty);
        if (!match.Success)
        {
            return null;
        }

        var parts = match.Groups["num"].Value.Split('.').Select(p => int.Parse(p, CultureInfo.InvariantCulture)).ToList();
        while (parts.Count < 3)
        {
            parts.Add(0);
        }

        return new ReleaseVersion(new Version(parts[0], parts[1], parts[2]), match.Groups["pre"].Value.ToLowerInvariant());
    }

    /// <summary>Version du serveur : seuls les trois premiers nombres comptent.</summary>
    public static ReleaseVersion FromServer(Version version)
        => new(new Version(version.Major, version.Minor, Math.Max(version.Build, 0)), string.Empty);

    public int CompareTo(ReleaseVersion? other)
    {
        if (other is null)
        {
            return 1;
        }

        var byNumber = Number.CompareTo(other.Number);
        if (byNumber != 0)
        {
            return byNumber;
        }

        // À numéro égal, la version finale passe après ses versions de test.
        if (IsPreRelease != other.IsPreRelease)
        {
            return IsPreRelease ? -1 : 1;
        }

        return ComparePreRelease(PreRelease, other.PreRelease);
    }

    public override string ToString() => IsPreRelease ? $"{Number}-{PreRelease}" : Number.ToString();

    // Compare « rc2 » et « rc10 » nombre par nombre, pas lettre par lettre.
    private static int ComparePreRelease(string a, string b)
    {
        var pa = ChunkRegex().Matches(a).Select(m => m.Value).ToList();
        var pb = ChunkRegex().Matches(b).Select(m => m.Value).ToList();
        for (var i = 0; i < Math.Min(pa.Count, pb.Count); i++)
        {
            var bothNumbers = long.TryParse(pa[i], out var na) & long.TryParse(pb[i], out var nb);
            var cmp = bothNumbers ? na.CompareTo(nb) : string.CompareOrdinal(pa[i], pb[i]);
            if (cmp != 0)
            {
                return cmp;
            }
        }

        return pa.Count.CompareTo(pb.Count);
    }

    [GeneratedRegex(@"^\s*v?(?<num>\d+(?:\.\d+){0,3})(?:[-.+]?(?<pre>[a-z][0-9a-z.\-]*))?\s*$", RegexOptions.IgnoreCase)]
    private static partial Regex TagRegex();

    [GeneratedRegex(@"\d+|[a-z]+", RegexOptions.IgnoreCase)]
    private static partial Regex ChunkRegex();
}
