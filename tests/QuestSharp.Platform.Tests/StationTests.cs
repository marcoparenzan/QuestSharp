namespace QuestSharp.Platform.Tests;

/// <summary>Plays the real first platform game (games/station) with the same inputs a player has.</summary>
public class StationTests
{
    private static GameDefinition Station()
    {
        var game = GameDefinition.Load(GameFiles.FromDirectory(RepositoryPaths.Game("station")), out var problems);
        Assert.Empty(problems);
        return game;
    }

    private static async Task Hold(PlatformGame game, double seconds, bool left = false, bool right = false, bool jump = false)
    {
        for (var t = 0d; t < seconds; t += 1d / 60) game.Tick(1d / 60, new Input(left, right, jump));
        await game.FlushAsync();
    }

    private static async Task WalkTo(PlatformGame game, double x)
    {
        for (var i = 0; i < 600 && Math.Abs(game.X - x) > 4; i++) game.Tick(1d / 60, new Input(Left: game.X > x, Right: game.X < x));
        await game.FlushAsync();
    }

    /// <summary>One jump straight up: a short press, then wait to land.</summary>
    private static async Task Jump(PlatformGame game)
    {
        await Hold(game, 0.05, jump: true);
        await Hold(game, 0.9);
    }

    private static async Task JumpRight(PlatformGame game)
    {
        await Hold(game, 0.05, right: true, jump: true);
        await Hold(game, 0.5, right: true);
        await Hold(game, 0.3);
    }

    private static void Do(PlatformGame game, string command) => Commands.Submit(game, command);

    /// <summary>From the lab's spawn up to the cabinet, searched.</summary>
    private static async Task ReachTheCabinet(PlatformGame game)
    {
        await WalkTo(game, 120);
        await Jump(game);
        Assert.Equal(470, game.Y);
        await WalkTo(game, 310);
        await JumpRight(game);
        Assert.Equal(380, game.Y);
        await WalkTo(game, 600);
        await JumpRight(game);
        Assert.Equal(290, game.Y);
        Do(game, "search the cabinet");
        await Hold(game, 3);
        Assert.Contains("maintenance card", game.Inventory);
    }

    [Fact]
    public async Task The_whole_game_can_be_finished()
    {
        var game = await PlatformGame.StartAsync(Station());
        await ReachTheCabinet(game);

        await Hold(game, 1.4, left: true);          // walk off the top platform, land one floor below
        Assert.Equal(380, game.Y);
        Do(game, "use the terminal");
        await Hold(game, 1);
        Assert.NotNull(game.Console);
        var output = await game.RunProgramAsync("Room.Robot(\"unit7\").Stop()\nRoom.Door(\"east\").Open()");
        Assert.Equal(["unit7 stops.", "The door opens.", "Program finished."], output);
        game.CloseConsole();

        await Hold(game, 0.5, left: true);
        await Hold(game, 1);
        await WalkTo(game, 600);
        await Hold(game, 1);
        Assert.Equal(560, game.Y);
        Do(game, "open the door");
        await Hold(game, 3);
        Assert.Equal("server", game.Room.Id);
        Assert.Contains("Somewhere a fan changes pitch. The station knows you are here.", game.Log);

        // the server room: up to the terminal first, the sentries are stopped from there
        await Jump(game);
        Assert.Equal(470, game.Y);
        await WalkTo(game, 310);
        await JumpRight(game);
        Assert.Equal(380, game.Y);
        Do(game, "use the terminal");
        await Hold(game, 1);
        await game.RunProgramAsync("""
            Room.Robot("sentry1").Stop()
            Room.Robot("sentry2").Stop()
            Dim total = 0
            Dim i = 0
            For i = 1 To 10
                total = total + i * i
            Next
            Room.Door("vault").Unlock(total)
            """);
        game.CloseConsole();

        await Hold(game, 1.5, right: true);
        await Hold(game, 1);
        await WalkTo(game, 880);
        await Hold(game, 1);
        Assert.Equal(560, game.Y);
        Do(game, "open the vault");
        await Hold(game, 2);
        Assert.True(game.Won, string.Join('\n', game.Log));
    }

    [Fact]
    public async Task A_robot_sends_you_back_to_the_start()
    {
        var game = await PlatformGame.StartAsync(Station());
        await Hold(game, 6, right: true);
        Assert.Contains("A robot catches you!", game.Log);
    }

    [Fact]
    public async Task Commands_need_the_player_to_be_there()
    {
        var game = await PlatformGame.StartAsync(Station());
        Do(game, "search the cabinet");
        Assert.Equal("You are too far from the cabinet.", game.Log[^1]);
        Do(game, "examine cabinet");
        Assert.Equal("A grey filing cabinet.", game.Log[^1]);
    }

    [Fact]
    public async Task The_terminal_needs_the_card()
    {
        var game = await PlatformGame.StartAsync(Station());
        await WalkTo(game, 310);
        await Jump(game);
        await JumpRight(game);
        Do(game, "use the terminal");
        await Hold(game, 2);
        Assert.Null(game.Console);
        Assert.Contains("You need: maintenance card.", game.Log);
    }

    [Theory]
    [InlineData("Dim sum = 385\nDebug(sum)", "> 385")]
    [InlineData("Debug(\"sum = \" & 7 / 2)", "> sum = 3.5")]
    [InlineData("Room.Say(42)", "42")]
    [InlineData("Debug(1)\n\nRoom.Nothing()", "line 3")]
    [InlineData("Do\nLoop", "step")]
    [InlineData("Room.Robot(\"sentry1\").Stop()", "not reachable")]
    [InlineData("Room.Nothing()", "line 1")]
    public async Task A_bad_program_only_reports_an_error(string program, string expected)
    {
        var game = await PlatformGame.StartAsync(Station(), inventory: ["maintenance card"]);
        await WalkTo(game, 310);
        await Jump(game);
        await JumpRight(game);
        Do(game, "use the terminal");
        await Hold(game, 2);
        var output = await game.RunProgramAsync(program);
        Assert.Contains(output, line => line.Contains(expected, StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task Time_stops_at_the_victory_and_is_counted_before()
    {
        var game = await PlatformGame.StartAsync(Station(), "en", "server");
        await Hold(game, 1);
        Assert.InRange(game.PlayTime, 0.9, 1.1);
        Assert.Equal(0, game.Caught);
        Assert.False(game.Won);
    }

    [Fact]
    public async Task Italian_texts_and_commands()
    {
        var game = await PlatformGame.StartAsync(Station(), "it");
        Assert.Contains("== Laboratorio ==", game.Log);
        Do(game, "esamina l'armadio");
        Assert.Equal("Uno schedario grigio.", game.Log[^1]);
    }

    [Fact]
    public void Every_text_of_the_station_is_translated()
    {
        var station = Station();
        var italian = new Texts(station.Files, "it");
        var texts = station.Rooms.Values.SelectMany(r => new[] { r.Name, r.Description, r.FirstEnter }
                .Concat(r.Elements().SelectMany(e => new[] { e.Name, e.Description }))
                .Concat(r.Furniture.SelectMany(f => new[] { f.Found, f.Gives })))
            .Append(station.Info.Intro)
            .Where(t => t.Length > 0 && t != "robot");
        Assert.Empty(texts.Where(t => italian.T(t) == t).Distinct());
    }

    [Fact]
    public void Saving_and_loading_keeps_the_model()
    {
        var station = Station();
        var first = station.Rooms.Values.Select(Yaml.Write).ToList();
        var again = GameDefinition.Load(station.Store(), out var problems);
        Assert.Empty(problems);
        Assert.Equal(first, again.Rooms.Values.Select(Yaml.Write));
    }

    [Fact]
    public void The_fluent_builder_fills_the_same_model_as_yaml()
    {
        var built = PlatformRoomBuilder.Create("lab", "Lab")
            .Platform(0, 560, 960).Spawn(90, 560)
            .Robot("unit7", 600, 560, from: 350, to: 800)
            .Terminal("console", 500, 560, controls: ["unit7"], pausesWorld: false)
            .Door("east", 920, 560, Door.Exit, code: 7)
            .Build();
        var game = new GameDefinition { Info = new() { Start = "lab" } };
        game.Rooms["lab"] = built;
        Assert.Empty(game.Validate());
        var loaded = GameDefinition.Load(game.Store(), out var problems);
        Assert.Empty(problems);
        Assert.False(loaded.Rooms["lab"].Devices[0].PausesWorld);
        Assert.Equal(Yaml.Write(built), Yaml.Write(loaded.Rooms["lab"]));
    }

    [Fact]
    public void Broken_references_are_reported()
    {
        var files = new GameFiles
        {
            [GameDefinition.MainFile] = "start: nowhere",
            ["rooms/a/room.yaml"] = "name: A\ndoors:\n- { id: d, x: 1, y: 2, to: b }",
            ["rooms/c/room.yaml"] = "name: [",
        };
        GameDefinition.Load(files, out var problems);
        Assert.Contains(problems, p => p.Message.Contains("start room"));
        Assert.Contains(problems, p => p.Message.Contains("does not exist"));
        Assert.Contains(problems, p => p.Message.Contains("spawn point"));
        Assert.Contains(problems, p => p.File == "rooms/c/room.yaml" && p.Message.StartsWith("line"));
    }
}
