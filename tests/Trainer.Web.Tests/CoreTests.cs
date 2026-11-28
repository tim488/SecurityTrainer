using Trainer.Web.Core;
using Trainer.Web.Core.Story;

namespace Trainer.Web.Tests;

public class FlagServiceTests
{
    [Fact]
    public void Flag_has_expected_format_and_is_stable_per_start()
    {
        var flags = new FlagService();

        var flag = flags.GetFlag("bola");

        Assert.Matches("^FLAG\\{bola-[0-9a-f]{24}\\}$", flag);
        Assert.Equal(flag, flags.GetFlag("bola"));
    }

    [Fact]
    public void Flags_differ_between_starts_and_missions()
    {
        Assert.NotEqual(new FlagService().GetFlag("bola"), new FlagService().GetFlag("bola"));
        var flags = new FlagService();
        Assert.NotEqual(flags.GetFlag("bola"), flags.GetFlag("bfla"));
    }

    [Fact]
    public void Check_accepts_only_the_right_flag()
    {
        var flags = new FlagService();
        var flag = flags.GetFlag("bola");

        Assert.True(flags.Check("bola", flag));
        Assert.True(flags.Check("bola", $"  {flag}\n"));
        Assert.False(flags.Check("bola", flag.ToUpperInvariant()));
        Assert.False(flags.Check("bola", flag[..^1]));
        Assert.False(flags.Check("bola", ""));
        Assert.False(flags.Check("bola", null));
        Assert.False(flags.Check("other", flag));
    }
}

public class DemoAuthTests
{
    [Fact]
    public void Tokens_are_random_and_map_back_to_their_user_and_mission()
    {
        var auth = new DemoAuth();
        var wesley = auth.GetToken("bola", "wesley");
        var riker = auth.GetToken("bola", "riker");

        Assert.NotEqual(wesley, riker);
        Assert.NotEqual(wesley, new DemoAuth().GetToken("bola", "wesley"));
        Assert.Equal(new DemoUser("bola", "wesley"), auth.FindUser("bola", wesley));
        Assert.Equal("riker", auth.FindUser("bola", riker)?.Name);
        Assert.Null(auth.FindUser("other-mission", wesley));
        Assert.Null(auth.FindUser("bola", "not-a-token"));
        Assert.Null(auth.FindUser("bola", (string?)null));
    }
}

public class RequestSenderTests
{
    private static readonly Uri Base = new("http://localhost:5000/");

    [Theory]
    [InlineData("/api/missions/bola/logs")]
    [InlineData("/api/missions/bola/logs/1003?x=1")]
    public void Allows_mission_api_paths(string path) =>
        Assert.True(RequestSender.TryBuildUri(Base, path, out _));

    [Theory]
    [InlineData("")]
    [InlineData("/")]
    [InlineData("/missions/sample")]
    [InlineData("/api/missions/../../etc")]
    [InlineData("/api/missions/%2e%2e/admin")]
    [InlineData("http://evil.example/api/missions/x")]
    [InlineData("//evil.example/api/missions/x")]
    public void Rejects_other_paths(string path) =>
        Assert.False(RequestSender.TryBuildUri(Base, path, out _));
}

public class StoryTests
{
    [Fact]
    public void Acts_and_opening_scene_exist_in_english_and_german()
    {
        Assert.True(Trainer.Web.Core.Story.Acts.OpeningScene.IsComplete);
        Assert.All(Trainer.Web.Core.Story.Acts.All, a =>
        {
            Assert.True(a.Title.IsComplete);
            Assert.True(a.Ending?.IsComplete ?? true);
        });
    }

    [Fact]
    public void Text_picks_the_requested_language()
    {
        var text = new Text("Hints", "Hinweise");

        Assert.Equal("Hints", text[Language.En]);
        Assert.Equal("Hinweise", text[Language.De]);
        Assert.False(new Text("Hints", " ").IsComplete);
    }
}

public class StardateTests
{
    [Theory]
    [InlineData(2026, 1, 1, 0, "47000.0")]   // start of the year
    [InlineData(2026, 7, 2, 12, "47500.0")]  // exactly half way through 2026 (182.5 of 365 days)
    [InlineData(2026, 12, 31, 23, "47999.8")] // cut off, never rounded up to the next year
    [InlineData(2027, 1, 1, 0, "48000.0")]
    public void Converts_date_and_time_to_tng_stardate(int year, int month, int day, int hour, string expected) =>
        Assert.Equal(expected, Trainer.Web.Core.Story.Stardate.Format(new DateTime(year, month, day, hour, 0, 0)));

    [Theory]
    [InlineData(2026, 1, 1, 0, 47321.4, "47000.0")]  // the first log is "now"
    [InlineData(2026, 1, 1, 0, 47334.4, "47013.0")]  // later logs keep their distance
    [InlineData(2026, 1, 1, 0, 47302.6, "46981.2")]  // and so do earlier ones
    [InlineData(2029, 7, 2, 12, 47322.1, "50500.7")]  // three years on, the story still matches the clock
    public void Moves_story_stardates_to_the_current_stardate(int year, int month, int day, int hour, double written, string expected) =>
        Assert.Equal(expected, Trainer.Web.Core.Story.Stardate.Story(written, new DateTime(year, month, day, hour, 0, 0)));
}

public class StoryProgressTests
{
    private static readonly IReadOnlyList<IMission> Missions = new MissionRegistry(new FlagService(), new DemoAuth()).Missions;

    [Fact]
    public void An_act_is_finished_when_all_of_its_missions_are_completed()
    {
        var act1 = Missions.Where(m => m.Story.Act == 1).ToList();
        var allButLast = Missions.Select((m, i) => (m, i)).Where(x => x.m.Story.Act == 1 && !ReferenceEquals(x.m, act1[^1])).Select(x => x.i).ToArray();
        var all = Missions.Select((m, i) => (m, i)).Where(x => x.m.Story.Act == 1).Select(x => x.i).ToArray();

        Assert.False(StoryProgress.IsActFinished(Missions, Completed(allButLast), act1[0]));
        Assert.True(StoryProgress.IsActFinished(Missions, Completed(all), act1[^1]));
        Assert.False(StoryProgress.IsActFinished(Missions, Completed(all), Missions.First(m => m.Story.Act == 2)));
    }

    [Fact]
    public void Captains_logs_start_at_the_story_start_and_move_forward_in_story_order()
    {
        Assert.Equal(Trainer.Web.Core.Story.Stardate.StoryStart, Missions[0].Story.LogStardate);
        for (var i = 1; i < Missions.Count; i++)
            Assert.True(Missions[i].Story.LogStardate > Missions[i - 1].Story.LogStardate, $"{Missions[i].Slug} is not after {Missions[i - 1].Slug}");
    }

    private static Func<string, bool> Completed(params int[] indexes)
    {
        var slugs = indexes.Select(i => Missions[i].Slug).ToHashSet();
        return slugs.Contains;
    }

    [Fact]
    public void Story_mode_opens_only_the_first_mission_at_the_start()
    {
        Assert.False(StoryProgress.IsLocked(Missions, Completed(), storyMode: true, Missions[0]));
        Assert.All(Missions.Skip(1), l => Assert.True(StoryProgress.IsLocked(Missions, Completed(), storyMode: true, l), l.Slug));
        Assert.Same(Missions[0], StoryProgress.Next(Missions, Completed()));
    }

    [Fact]
    public void Completing_a_mission_opens_the_next_one()
    {
        var completed = Completed(0, 1);

        Assert.False(StoryProgress.IsLocked(Missions, completed, storyMode: true, Missions[2]));
        Assert.True(StoryProgress.IsLocked(Missions, completed, storyMode: true, Missions[3]));
        Assert.Same(Missions[2], StoryProgress.Next(Missions, completed));
    }

    [Fact]
    public void Completed_missions_stay_open_and_free_play_opens_everything()
    {
        // Mission 5 was completed in free play; story mode still waits for mission 1.
        var completed = Completed(4);

        Assert.False(StoryProgress.IsLocked(Missions, completed, storyMode: true, Missions[4]));
        Assert.True(StoryProgress.IsLocked(Missions, completed, storyMode: true, Missions[1]));
        Assert.All(Missions, l => Assert.False(StoryProgress.IsLocked(Missions, Completed(), storyMode: false, l)));
    }

    [Fact]
    public void Nothing_is_next_when_everything_is_completed()
    {
        var all = Completed(Enumerable.Range(0, Missions.Count).ToArray());

        Assert.Null(StoryProgress.Next(Missions, all));
        Assert.Null(StoryProgress.Following(Missions, Missions[^1]));
        Assert.Same(Missions[1], StoryProgress.Following(Missions, Missions[0]));
    }
}
