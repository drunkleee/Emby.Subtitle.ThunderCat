using Emby.Subtitle.ThunderCat.Utils;

namespace Emby.Subtitle.ThunderCat.Tests;

public sealed class SearchResultMatcherTests
{
    [Fact]
    public void Evaluate_PrioritizesCidAboveOtherSignals()
    {
        var cid = SearchResultMatcher.Evaluate("LULU-421", "Unrelated subtitle", "LULU-421", true);
        var code = SearchResultMatcher.Evaluate("LULU-421", "LULU-421 subtitle", "LULU-421", false);

        Assert.Equal(SearchMatchKind.Cid, cid.Kind);
        Assert.True(cid.Rank > code.Rank);
    }

    [Fact]
    public void Evaluate_DetectsMatchingMediaCode()
    {
        var match = SearchResultMatcher.Evaluate(
            "LULU-421 1080p",
            "LULU-421 Chinese.srt",
            "LULU-421",
            false);

        Assert.Equal(SearchMatchKind.MediaCode, match.Kind);
        Assert.True(SearchResultMatcher.IsConfident(match.Kind));
    }

    [Fact]
    public void Evaluate_DetectsEquivalentNormalizedTitle()
    {
        var match = SearchResultMatcher.Evaluate(
            "Movie.Title.2026",
            "movie title 2026",
            null,
            false);

        Assert.Equal(SearchMatchKind.ExactTitle, match.Kind);
    }

    [Fact]
    public void Evaluate_LeavesUnrelatedTitleWeak()
    {
        var match = SearchResultMatcher.Evaluate(
            "Movie Title 2026",
            "Different Series S01E02",
            null,
            false);

        Assert.Equal(SearchMatchKind.Weak, match.Kind);
        Assert.False(SearchResultMatcher.IsConfident(match.Kind));
    }

    [Theory]
    [InlineData((int)SearchMatchKind.Cid, "[CID] subtitle.srt")]
    [InlineData((int)SearchMatchKind.MediaCode, "[ID] subtitle.srt")]
    [InlineData((int)SearchMatchKind.ExactTitle, "[TITLE] subtitle.srt")]
    [InlineData((int)SearchMatchKind.Title, "subtitle.srt")]
    public void FormatDisplayName_UsesCompactMatchLabels(int kind, string expected)
    {
        Assert.Equal(
            expected,
            SearchResultMatcher.FormatDisplayName("subtitle.srt", (SearchMatchKind)kind));
    }
}
