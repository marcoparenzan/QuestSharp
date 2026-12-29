using QuestSharp.Platform;
using QuestSharp.Runtime;

namespace QuestSharp.Runtime.Tests;

/// <summary>Plays whole games through <see cref="QuestGame"/>, from the real folders under games/.</summary>
public class QuestGameTests
{
    private static GameFiles Files(string game) => GameFiles.FromDirectory(RepositoryPaths.Game(game));

    private static async Task Hold(QuestGame game, double seconds, bool left = false, bool right = false, bool jump = false)
    {
        for (var t = 0d; t < seconds && !game.InScene; t += 1d / 60) await game.TickAsync(1d / 60, new Input(left, right, jump));
    }

    private static async Task WalkTo(QuestGame game, double x)
    {
        for (var i = 0; i < 600 && !game.InScene && Math.Abs(game.Platform.X - x) > 4; i++)
            await game.TickAsync(1d / 60, new Input(Left: game.Platform.X > x, Right: game.Platform.X < x));
    }

    private static string Text(QuestGame game) => string.Join('\n', game.Log.Select(l => l.Text));

    [Theory]
    [InlineData("ghost-in-the-grid", RoomTypes.Scene)]
    [InlineData("station", RoomTypes.Platform)]
    [InlineData("crossing", RoomTypes.Scene)]
    public async Task Every_game_starts_in_both_languages(string name, string type)
    {
        foreach (var language in new[] { "en", "it" })
        {
            await using var game = await QuestGame.StartAsync(Files(name), new() { Language = language });
            Assert.Equal(type, game.RoomType);
            Assert.Contains(game.Log, l => l.Kind == "room");
        }
    }

    [Fact]
    public async Task The_crossing_goes_from_words_to_platforms_and_back()
    {
        await using var game = await QuestGame.StartAsync(Files("crossing"));
        await game.SubmitAsync("take fuse");
        await game.SubmitAsync("go east");
        Assert.Equal(RoomTypes.Platform, game.RoomType);
        Assert.Equal("shaft", game.RoomId);
        Assert.Contains("fuse", game.InventoryNames);

        await Hold(game, 0.5);
        await WalkTo(game, 260);
        await Hold(game, 0.05, jump: true);
        await Hold(game, 0.9);
        Assert.Equal(470, game.Platform.Y);
        await game.SubmitAsync("use panel");
        Assert.NotNull(game.Platform.Console);
        await game.RunProgramAsync("Room.Door(\"hatch\").Open()");
        game.CloseConsole();
        await game.SubmitAsync("open hatch");
        await Hold(game, 2);

        Assert.True(game.InScene, Text(game));
        Assert.Equal("roof", game.RoomId);
        Assert.True(game.Won, Text(game));
    }

    [Fact]
    public async Task Coming_back_from_a_platform_room_works_and_texts_are_translated()
    {
        await using var game = await QuestGame.StartAsync(Files("crossing"), new() { Language = "it" });
        await game.SubmitAsync("vai est");
        Assert.Equal("shaft", game.RoomId);
        Assert.Contains("== Vano di servizio ==", Text(game));
        await Hold(game, 1);
        await game.SubmitAsync("apri ingresso");
        await Hold(game, 2);
        Assert.True(game.InScene, Text(game));
        Assert.Equal("hall", game.RoomId);
        Assert.Contains("Un ingresso angusto", Text(game));
    }

    [Theory]
    [InlineData("hatch")]
    [InlineData("botola")]
    public async Task A_program_may_name_things_in_either_language(string name)
    {
        await using var game = await QuestGame.StartAsync(Files("crossing"),
            new() { Language = "it", StartRoom = "shaft", Inventory = ["fuse"] });
        await Hold(game, 0.5);
        await WalkTo(game, 260);
        await Hold(game, 0.05, jump: true);
        await Hold(game, 0.9);
        await game.SubmitAsync("usa pannello");
        await game.RunProgramAsync($"Room.Door(\"{name}\").Open()");

        Assert.True(game.Platform.IsOpen(game.Platform.Room.Doors.Single(d => d.Id == "hatch")), Text(game));
    }

    [Fact]
    public async Task The_episode_can_be_won_through_the_common_runtime()
    {
        await using var game = await QuestGame.StartAsync(Files("ghost-in-the-grid"),
            new() { StartRoom = "net", Inventory = ["deck", "icebreaker", "shard"] });
        await game.SubmitAsync("use icebreaker on ice");
        await game.SubmitAsync("use shard on core");
        Assert.True(game.Won, Text(game));
    }
}
