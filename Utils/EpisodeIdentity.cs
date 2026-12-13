using System;
using System.Globalization;
using System.Text.RegularExpressions;

namespace Emby.Subtitle.ThunderCat.Utils
{
    internal sealed class EpisodeIdentity
    {
        private static readonly Regex Marker = new Regex(
            @"(?<![a-z0-9])(?:s(?<season>[0-9]{1,2})[ ._-]*e|(?<season>[0-9]{1,2})x)(?<episode>[0-9]{1,3})(?![0-9])",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant,
            TimeSpan.FromMilliseconds(500));

        public EpisodeIdentity(int season, int episode)
        {
            Season = season;
            Episode = episode;
        }

        private int Season { get; }
        private int Episode { get; }

        public string Tag => FormattableString.Invariant($"S{Season:D2}E{Episode:D2}");

        public static EpisodeIdentity? Parse(string title, out string series)
        {
            var match = Marker.Match(title);
            series = match.Success ? title.Substring(0, match.Index).Trim(' ', '.', '_', '-') : string.Empty;
            return match.Success
                ? new EpisodeIdentity(
                    int.Parse(match.Groups["season"].Value, CultureInfo.InvariantCulture),
                    int.Parse(match.Groups["episode"].Value, CultureInfo.InvariantCulture))
                : null;
        }
    }
}
