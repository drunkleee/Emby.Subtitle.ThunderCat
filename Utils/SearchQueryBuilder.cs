using System;
using System.Collections.Generic;
using System.IO;
using MediaBrowser.Controller.Providers;
using MediaBrowser.Controller.Subtitles;

namespace Emby.Subtitle.ThunderCat.Utils
{
    internal sealed class SearchQueryPlan
    {
        public SearchQueryPlan(
            string rankingTitle,
            string? mediaCode,
            IReadOnlyList<string> queries,
            EpisodeIdentity? episode = null,
            string? alternateSeries = null)
        {
            RankingTitle = rankingTitle;
            MediaCode = mediaCode;
            Queries = queries;
            Episode = episode;
            AlternateSeries = alternateSeries;
        }

        private EpisodeIdentity? Episode { get; }
        private string? AlternateSeries { get; }

        public SearchMatch Evaluate(string title, bool cidMatch)
        {
            if (Episode == null || cidMatch)
            {
                return SearchResultMatcher.Evaluate(RankingTitle, title, MediaCode, cidMatch);
            }

            var candidate = EpisodeIdentity.Parse(title, out var series);
            if (candidate == null)
            {
                return new SearchMatch(SearchMatchKind.Weak, 0, 0, false, false);
            }

            if (candidate.Tag != Episode.Tag)
            {
                return new SearchMatch(SearchMatchKind.Weak, 0, -1, false, true);
            }

            // Compare series names separately so a shared episode number cannot match unrelated shows.
            var match = SearchResultMatcher.Evaluate(RankingTitle, series, null, false);
            if (!string.IsNullOrEmpty(AlternateSeries))
            {
                var alternate = SearchResultMatcher.Evaluate(AlternateSeries, series, null, false);
                if (alternate.Rank > match.Rank)
                {
                    match = alternate;
                }
            }

            return match;
        }

        public string RankingTitle { get; }

        public string? MediaCode { get; }

        public IReadOnlyList<string> Queries { get; }
    }

    internal static class SearchQueryBuilder
    {
        private const int MaximumQueryLength = 240;

        public static SearchQueryPlan Create(SubtitleSearchRequest request)
        {
            if (request.ContentType == VideoContentType.Episode &&
                (request.IndexNumberEnd == null || request.IndexNumberEnd == request.IndexNumber))
            {
                var fileName = ResolveFileName(request.MediaPath);
                var fileEpisode = EpisodeIdentity.Parse(fileName, out var fileSeries);
                fileSeries = fileSeries.Replace('.', ' ').Replace('_', ' ');
                var episode = request.ParentIndexNumber is >= 0 and <= 99 && request.IndexNumber is >= 0 and <= 999
                    ? new EpisodeIdentity(request.ParentIndexNumber.Value, request.IndexNumber.Value)
                    : fileEpisode;
                var series = NormalizeQuery(request.SeriesName);
                if (series.Length == 0)
                {
                    series = fileSeries;
                }

                if (episode != null && series.Length > 0)
                {
                    var queries = new List<string>(2);
                    var suffix = " " + episode.Tag;
                    AddDistinct(queries, LimitLength(series, MaximumQueryLength - suffix.Length) + suffix);
                    var alternate = fileEpisode?.Tag == episode.Tag ? fileSeries : string.Empty;
                    if (alternate.Length > 0 && !Similarity.AreEquivalentTitles(series, alternate))
                    {
                        AddDistinct(queries, LimitLength(alternate, MaximumQueryLength - suffix.Length) + suffix);
                    }
                    else if (fileEpisode?.Tag == episode.Tag || fileEpisode == null)
                    {
                        AddDistinct(queries, fileName);
                    }

                    return new SearchQueryPlan(series, null, queries, episode, alternate);
                }
            }

            return Create(request.Name, request.MediaPath);
        }

        public static SearchQueryPlan Create(string? name, string? mediaPath)
        {
            var metadataTitle = NormalizeQuery(name);
            var fileName = ResolveFileName(mediaPath);
            var rankingTitle = metadataTitle.Length > 0 ? metadataTitle : fileName;
            var mediaCode = MediaCodeExtractor.Extract(fileName) ?? MediaCodeExtractor.Extract(rankingTitle);
            var queries = new List<string>(3);

            AddDistinct(queries, mediaCode);
            AddDistinct(queries, rankingTitle);
            if (string.IsNullOrWhiteSpace(mediaCode))
            {
                AddDistinct(queries, fileName);
            }

            return new SearchQueryPlan(rankingTitle, mediaCode, queries);
        }

        internal static string ResolveFileName(string? mediaPath)
        {
            if (string.IsNullOrWhiteSpace(mediaPath) || ContainsControlCharacter(mediaPath!))
            {
                return string.Empty;
            }

            try
            {
                return NormalizeQuery(Path.GetFileNameWithoutExtension(mediaPath!.Replace('\\', '/')));
            }
            catch (ArgumentException)
            {
                return string.Empty;
            }
            catch (NotSupportedException)
            {
                return string.Empty;
            }
        }

        private static void AddDistinct(List<string> queries, string? value)
        {
            var query = NormalizeQuery(value);
            if (query.Length == 0)
            {
                return;
            }

            foreach (var existing in queries)
            {
                if (string.Equals(existing, query, StringComparison.OrdinalIgnoreCase))
                {
                    return;
                }
            }

            queries.Add(query);
        }

        private static string NormalizeQuery(string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return string.Empty;
            }

            return LimitLength(value!.Trim());
        }

        private static bool ContainsControlCharacter(string value)
        {
            foreach (var character in value)
            {
                if (char.IsControl(character))
                {
                    return true;
                }
            }

            return false;
        }

        private static string LimitLength(string value, int limit = MaximumQueryLength)
        {
            if (value.Length <= limit)
            {
                return value;
            }

            var limited = value.Substring(0, limit);
            if (limited.Length > 0 && char.IsHighSurrogate(limited[limited.Length - 1]))
            {
                limited = limited.Substring(0, limited.Length - 1);
            }

            return limited.TrimEnd();
        }
    }
}
