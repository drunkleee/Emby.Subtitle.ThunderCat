using System;

namespace Emby.Subtitle.ThunderCat.Utils
{
    internal enum SearchMatchKind
    {
        Weak = 0,
        Title = 1,
        ExactTitle = 2,
        MediaCode = 3,
        Cid = 4
    }

    internal sealed class SearchMatch
    {
        public SearchMatch(SearchMatchKind kind, double similarity, long rank)
        {
            Kind = kind;
            Similarity = similarity;
            Rank = rank;
        }

        public SearchMatchKind Kind { get; }

        public double Similarity { get; }

        public long Rank { get; }
    }

    internal static class SearchResultMatcher
    {
        public static SearchMatch Evaluate(
            string? queryTitle,
            string? candidateTitle,
            string? queryCode,
            bool cidMatch)
        {
            var similarity = Similarity.GetTitleSimilarity(queryTitle ?? string.Empty, candidateTitle ?? string.Empty);
            var similarityRank = (long)Math.Round(similarity * 10000d);

            if (cidMatch)
            {
                return new SearchMatch(SearchMatchKind.Cid, similarity, 1_000_000L + similarityRank);
            }

            var candidateCode = MediaCodeExtractor.Extract(candidateTitle);
            if (!string.IsNullOrWhiteSpace(queryCode) &&
                !string.IsNullOrWhiteSpace(candidateCode) &&
                string.Equals(queryCode, candidateCode, StringComparison.OrdinalIgnoreCase))
            {
                return new SearchMatch(SearchMatchKind.MediaCode, similarity, 800_000L + similarityRank);
            }

            if (Similarity.AreEquivalentTitles(queryTitle, candidateTitle))
            {
                return new SearchMatch(SearchMatchKind.ExactTitle, similarity, 600_000L + similarityRank);
            }

            if (similarity >= 0.55d)
            {
                return new SearchMatch(SearchMatchKind.Title, similarity, 300_000L + similarityRank);
            }

            return new SearchMatch(SearchMatchKind.Weak, similarity, similarityRank);
        }

        public static string FormatDisplayName(string name, SearchMatchKind kind)
        {
            var prefix = kind switch
            {
                SearchMatchKind.Cid => "[CID] ",
                SearchMatchKind.MediaCode => "[ID] ",
                SearchMatchKind.ExactTitle => "[TITLE] ",
                _ => string.Empty
            };

            return prefix + name;
        }

        public static bool IsConfident(SearchMatchKind kind) => kind >= SearchMatchKind.Title;
    }
}
