using AlundraCasaEngineProjectConverter;
using Xunit;

namespace AlundraProjectGenerator.Tests;

public class CliOptionsTests
{
    private static (CliOptions? Options, string Error) Parse(params string[] args)
    {
        var original = Console.Error;
        var writer = new StringWriter();
        Console.SetError(writer);
        try
        {
            return (CliOptions.Parse(args), writer.ToString());
        }
        finally
        {
            Console.SetError(original);
        }
    }

    [Fact]
    public void Positional_image_and_output_are_read_with_defaults()
    {
        var (options, error) = Parse("disc.cue", "out");

        Assert.NotNull(options);
        Assert.Equal("", error);
        Assert.Equal("disc.cue", options.ImagePath);
        Assert.Equal("out", options.OutputDirectory);
        Assert.Equal(int.MaxValue, options.Phase);
        Assert.Null(options.MapFilter);
        Assert.Null(options.TiledAuthoringMap);
        Assert.True(options.Verify);
        Assert.True(options.IsFullRun);
    }

    [Fact]
    public void Phase_is_read_and_lowers_the_run_below_full()
    {
        var (options, _) = Parse("disc.cue", "out", "--phase", "3");

        Assert.NotNull(options);
        Assert.Equal(3, options.Phase);
        Assert.False(options.IsFullRun);
    }

    [Fact]
    public void Maps_filter_is_read_and_makes_the_run_partial()
    {
        var (options, _) = Parse("disc.cue", "out", "--maps", "0, 4,10");

        Assert.NotNull(options);
        Assert.Equal(new[] { 0, 4, 10 }, options.MapFilter);
        Assert.False(options.IsFullRun);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(5)]
    [InlineData(10)]
    [InlineData(11)]
    [InlineData(17)]
    [InlineData(41)]
    [InlineData(42)]
    [InlineData(54)]
    [InlineData(74)]
    [InlineData(85)]
    [InlineData(112)]
    [InlineData(142)]
    [InlineData(159)]
    [InlineData(248)]
    [InlineData(252)]
    [InlineData(22)]
    [InlineData(6)]
    [InlineData(334)]
    [InlineData(335)]
    [InlineData(186)]
    [InlineData(212)]
    [InlineData(196)]
    [InlineData(211)]
    [InlineData(242)]
    [InlineData(249)]
    [InlineData(309)]
    [InlineData(321)]
    [InlineData(324)]
    [InlineData(326)]
    [InlineData(329)]
    [InlineData(383)]
    [InlineData(389)]
    [InlineData(394)]
    [InlineData(395)]
    [InlineData(401)]
    [InlineData(402)]
    [InlineData(404)]
    [InlineData(405)]
    [InlineData(422)]
    [InlineData(432)]
    [InlineData(434)]
    [InlineData(453)]
    [InlineData(475)]
    [InlineData(477)]
    [InlineData(479)]
    public void Tiled_authoring_selects_one_qualified_map_without_changing_the_map_filter(int mapIndex)
    {
        var otherMap = mapIndex == 249 ? 5 : 249;
        var (options, error) = Parse("disc.cue", "out", "--tiled-authoring", $"{mapIndex}", "--phase", "3", "--maps", $"{mapIndex},{otherMap}");

        Assert.Empty(error);
        Assert.NotNull(options);
        Assert.Equal(mapIndex, options.TiledAuthoringMap);
        Assert.Equal(new[] { mapIndex, otherMap }, options.MapFilter);
    }

    [Theory]
    [InlineData("qualified map index", "--tiled-authoring")]
    [InlineData("qualified map index", "--tiled-authoring", "5", "--tiled-authoring", "249")]
    [InlineData("phase 3 or later", "--tiled-authoring", "5", "--phase", "2")]
    [InlineData("must be included in --maps", "--tiled-authoring", "249", "--maps", "5")]
    public void Invalid_tiled_authoring_requests_are_refused(string expected, params string[] tail)
    {
        var (options, error) = Parse(new[] { "disc.iso", "out" }.Concat(tail).ToArray());

        Assert.Null(options);
        Assert.Contains(expected, error);
    }

    [Fact]
    public void Yarn_source_and_tiled_authoring_can_be_combined()
    {
        var (options, error) = Parse("disc.cue", "out", "--yarn-source", "author",
            "--tiled-authoring", "5", "--maps", "5", "--phase", "5");

        Assert.Empty(error);
        Assert.NotNull(options);
        Assert.Equal("author", options.YarnSourceDirectory);
        Assert.Equal(5, options.TiledAuthoringMap);
    }

    [Fact]
    public void Yarn_source_does_not_bypass_tiled_authoring_guards()
    {
        var (options, error) = Parse("disc.cue", "out", "--yarn-source", "author",
            "--tiled-authoring", "5", "--phase", "2");

        Assert.Null(options);
        Assert.Contains("phase 3 or later", error);
    }

    [Theory]
    [InlineData("--yarn-source")]
    [InlineData("--yarn-source", "--no-verify")]
    public void Yarn_source_requires_a_directory(params string[] tail)
    {
        var (options, error) = Parse(new[] { "disc.cue", "out" }.Concat(tail).ToArray());
        Assert.Null(options);
        Assert.Contains("--yarn-source requires a directory", error);
    }

    [Fact]
    public void No_verify_turns_verification_off()
    {
        var (options, _) = Parse("disc.cue", "out", "--no-verify");

        Assert.NotNull(options);
        Assert.False(options.Verify);
    }

    [Fact]
    public void Options_may_come_before_the_positional_arguments()
    {
        var (options, _) = Parse("--no-verify", "--phase", "2", "disc.iso", "out", "--maps", "7");

        Assert.NotNull(options);
        Assert.Equal("disc.iso", options.ImagePath);
        Assert.Equal("out", options.OutputDirectory);
        Assert.Equal(2, options.Phase);
        Assert.Equal(new[] { 7 }, options.MapFilter);
        Assert.False(options.Verify);
    }

    [Theory]
    [InlineData]
    [InlineData("disc.cue")]
    [InlineData("--no-verify")]
    public void Missing_positional_argument_prints_the_usage(params string[] args)
    {
        var (options, error) = Parse(args);

        Assert.Null(options);
        Assert.Contains(
            "Usage: alundra-project-generator <image .cue/.bin/.iso> <outputDir> [--phase N] [--maps 0,4,10] [--no-verify]",
            error);
    }

    [Theory]
    [InlineData("--phase")]
    [InlineData("--phase", "abc")]
    public void Bad_phase_is_refused(params string[] tail)
    {
        var (options, error) = Parse(new[] { "disc.cue", "out" }.Concat(tail).ToArray());

        Assert.Null(options);
        Assert.Contains("--phase requires an integer value.", error);
    }

    [Fact]
    public void Maps_without_a_value_is_refused()
    {
        var (options, error) = Parse("disc.cue", "out", "--maps");

        Assert.Null(options);
        Assert.Contains("--maps requires a comma-separated list of map indices.", error);
    }

    [Fact]
    public void Maps_with_a_bad_token_names_the_token()
    {
        var (options, error) = Parse("disc.cue", "out", "--maps", "1,x,3");

        Assert.Null(options);
        Assert.Contains("--maps expects integer map indices; 'x' is not one.", error);
    }

    [Theory]
    [InlineData("disc.cue")]
    [InlineData("disc.bin")]
    [InlineData("disc.iso")]
    [InlineData("disc.CUE")]
    [InlineData("disc.Bin")]
    [InlineData("D:\\games\\Alundra (France)\\Alundra (France).ISO")]
    public void Accepted_image_extensions_are_case_insensitive(string image)
    {
        var (options, error) = Parse(image, "out");

        Assert.NotNull(options);
        Assert.Equal("", error);
        Assert.Equal(image, options.ImagePath);
    }

    [Theory]
    [InlineData("disc.zip")]
    [InlineData("disc.img")]
    [InlineData("disc")]
    [InlineData("disc.cue.txt")]
    public void Other_image_extensions_are_refused_with_a_clear_message(string image)
    {
        var (options, error) = Parse(image, "out");

        Assert.Null(options);
        Assert.Contains($"The image must be a .cue, .bin or .iso file; '{image}' is not one.", error);
    }
}
