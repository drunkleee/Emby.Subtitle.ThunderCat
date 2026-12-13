using Emby.Subtitle.ThunderCat.Utils;
using MediaBrowser.Controller.Providers;
using MediaBrowser.Controller.Subtitles;

namespace Emby.Subtitle.ThunderCat.Tests;

public sealed class EpisodeSearchTests
{
    private static SubtitleSearchRequest Request() => new()
    {
        ContentType = VideoContentType.Episode,
        SeriesName = "绝命毒师",
        Name = "Pilot",
        ParentIndexNumber = 1,
        IndexNumber = 1,
        MediaPath = @"D:\Private\Breaking.Bad.S01E01.1080p.mkv"
    };

    [Fact]
    public void SearchesLocalizedThenOriginalSeriesWithoutReleaseTags()
    {
        var plan = SearchQueryBuilder.Create(Request());
        Assert.Equal(new[] { "绝命毒师 S01E01", "Breaking Bad S01E01" }, plan.Queries);
    }

    [Theory]
    [InlineData("Breaking.Bad.s01e01.720p.en.srt")]
    [InlineData("绝命毒师 1x01")]
    [InlineData("绝命毒师_S1_E1_简中")]
    public void MatchesLocalizedAndOriginalSeries(string title)
    {
        var plan = SearchQueryBuilder.Create(Request());
        Assert.True(plan.Evaluate(title, false).IsEligible);
    }

    [Theory]
    [InlineData("Breaking.Bad.S01E02.srt")]
    [InlineData("绝命毒师 2x01")]
    [InlineData("绝命毒师")]
    [InlineData("Another Show S01E01")]
    public void RejectsWrongEpisodeOrSeriesUnlessCidMatches(string title)
    {
        var plan = SearchQueryBuilder.Create(Request());
        Assert.False(plan.Evaluate(title, false).IsEligible);
        Assert.Equal(SearchMatchKind.Cid, plan.Evaluate(title, true).Kind);
    }

    [Fact]
    public void UsesFilenameWhenMetadataIsMissing()
    {
        var request = Request();
        request.SeriesName = null;
        request.IndexNumber = null;
        Assert.Equal("Breaking Bad S01E01", SearchQueryBuilder.Create(request).Queries[0]);
    }

    [Fact]
    public void PrefersEmbyNumberOverConflictingFilename()
    {
        var request = Request();
        request.ParentIndexNumber = 0;
        Assert.Equal("绝命毒师 S00E01", Assert.Single(SearchQueryBuilder.Create(request).Queries));
    }

    [Fact]
    public void PreservesLegacySearchForMultiEpisodeFiles()
    {
        var request = Request();
        request.IndexNumberEnd = 2;
        Assert.Equal("Breaking.Bad.S01E01.1080p", SearchQueryBuilder.Create(request).Queries[1]);
        Assert.Equal("Pilot", SearchQueryBuilder.Create(request).Queries[0]);
    }
}
