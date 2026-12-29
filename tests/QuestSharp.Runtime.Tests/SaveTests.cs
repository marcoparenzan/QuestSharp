using System.Text.Json;
using QuestSharp.Platform;
using QuestSharp.Runtime;

namespace QuestSharp.Runtime.Tests;

/// <summary>Saving a play-through and going on from it, through JSON as the Player does.</summary>
public class SaveTests
{
    private static Task<QuestGame> Start(string game) => QuestGame.StartAsync(GameFiles.FromDirectory(RepositoryPaths.Game(game)));

    private static GameSave Written(QuestGame game) => JsonSerializer.Deserialize<GameSave>(JsonSerializer.Serialize(game.Save()))!;

    private static async Task Hold(QuestGame game, double seconds, bool jump = false)
    {
        for (var t = 0d; t < seconds && !game.InScene; t += 1d / 60) await game.TickAsync(1d / 60, new Input(Jump: jump));
    }

    private static async Task WalkTo(QuestGame game, double x)
    {
        for (var i = 0; i < 600 && !game.InScene && Math.Abs(game.Platform.X - x) > 4; i++)
            await game.TickAsync(1d / 60, new Input(Left: game.Platform.X > x, Right: game.Platform.X < x));
    }

    [Fact]
    public async Task A_game_saved_in_a_platform_room_goes_on_to_the_end()
    {
        GameSave save;
        await using (var first = await Start("crossing"))
        {
            await first.SubmitAsync("take fuse");
            await first.SubmitAsync("go east");
            await Hold(first, 0.5);
            await WalkTo(first, 260);
            await Hold(first, 0.05, jump: true);
            await Hold(first, 0.9);
            await first.SubmitAsync("use panel");
            await first.RunProgramAsync("Room.Door(\"hatch\").Open()");
            first.CloseConsole();
            save = Written(first);
        }

        await using var game = await Start("crossing");
        game.Restore(save);

        Assert.Equal(RoomTypes.Platform, game.RoomType);
        Assert.Equal("shaft", game.RoomId);
        Assert.Equal(save.Platform.X, game.Platform.X);
        Assert.Equal(470, game.Platform.Y);
        Assert.Contains("fuse", game.InventoryNames);
        Assert.Equal(save.Log, game.Log);
        Assert.True(game.Elapsed.TotalSeconds >= save.ElapsedSeconds);

        await game.SubmitAsync("open hatch");
        await Hold(game, 2);

        Assert.Equal("roof", game.RoomId);
        Assert.True(game.Won);
        Assert.Equal(save.Log.Count, game.Log.Zip(save.Log).TakeWhile(p => p.First == p.Second).Count());
    }

    [Fact]
    public async Task Items_moves_and_flags_of_scene_rooms_come_back()
    {
        GameSave save;
        await using (var first = await Start("crossing"))
        {
            await first.SubmitAsync("take fuse");
            save = Written(first);
        }

        await using var game = await Start("crossing");
        game.Restore(save);

        Assert.True(game.InScene);
        Assert.Equal(1, game.Moves);
        Assert.Equal(["fuse"], game.Scene!.State.Inventory);
        Assert.DoesNotContain("fuse", game.Scene.State.ContentsOf("hall"));
    }

    [Fact]
    public async Task What_happened_in_a_platform_room_comes_back()
    {
        await using var first = await Start("station");
        var save = Written(first);
        var room = first.Definition.Rooms[first.RoomId];
        var robot = room.Robots[0];
        var furniture = room.Furniture[0];
        var saved = save.Platform.Rooms[room.Id];
        saved.Robots[robot.Id].Stopped = true;
        saved.Searched.Add(furniture.Id);

        await using var game = await Start("station");
        game.Restore(save);

        var sprites = game.Platform.Frame().Sprites;
        Assert.Equal("stopped", sprites.Single(s => s.Id == robot.Id).State);
        Assert.Equal("searched", sprites.Single(s => s.Id == furniture.Id).State);
    }

    [Fact]
    public async Task A_save_of_another_game_is_refused_and_changes_nothing()
    {
        await using var station = await Start("station");
        await using var game = await Start("crossing");
        var lines = game.Log.ToList();

        Assert.Throws<ArgumentException>(() => game.Restore(Written(station)));

        Assert.Equal("hall", game.RoomId);
        Assert.Equal(lines, game.Log);
    }
}
