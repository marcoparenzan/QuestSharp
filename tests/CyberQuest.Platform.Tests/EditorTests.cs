namespace CyberQuest.Platform.Tests;

public class EditorTests
{
    private static (RoomEditor Editor, RoomDefinition Room) NewGame()
    {
        var game = new GameDefinition { Info = new() { Start = "a" } };
        var editor = new RoomEditor(game);
        return (editor, editor.AddRoom("a")!);
    }

    [Fact]
    public void A_new_room_is_valid()
    {
        var (editor, _) = NewGame();
        Assert.NotNull(editor.AddRoom("b", from: "a"));
        Assert.Empty(editor.Game.Validate());
    }

    [Theory]
    [InlineData("a")]
    [InlineData("../b")]
    [InlineData("1b")]
    [InlineData("")]
    public void Bad_room_ids_are_refused(string id)
    {
        var (editor, _) = NewGame();
        Assert.Null(editor.AddRoom(id));
    }

    [Fact]
    public void Added_things_stand_on_the_platform_below_and_keep_the_room_valid()
    {
        var (editor, room) = NewGame();
        editor.Add(room, PieceKind.Platform, 400, 463);
        var cabinet = (Furniture)editor.Add(room, PieceKind.Furniture, 400, 430);
        var robot = (Robot)editor.Add(room, PieceKind.Robot, 700, 100);
        foreach (var kind in new[] { PieceKind.Terminal, PieceKind.Gadget, PieceKind.Door })
            editor.Add(room, kind, 300, 540);

        Assert.Equal(460, cabinet.Y);
        Assert.Equal(560, robot.Y);
        Assert.Equal("cabinet1", cabinet.Id);
        Assert.Empty(editor.Game.Validate());
    }

    [Fact]
    public void A_platform_carries_what_stands_on_it()
    {
        var (editor, room) = NewGame();
        var platform = (Platform)editor.Add(room, PieceKind.Platform, 400, 460);
        var robot = (Robot)editor.Add(room, PieceKind.Robot, 400, 450);
        editor.Move(room, platform, platform.X + 100, 360);
        Assert.Equal((500, 360, 400, 600), (robot.X, robot.Y, robot.From, robot.To));
        Assert.Same(robot, RoomEditor.HitTest(room, 500, 340));
    }

    [Fact]
    public void Deleting_removes_the_references_of_terminals()
    {
        var (editor, room) = NewGame();
        var robot = (Robot)editor.Add(room, PieceKind.Robot, 400, 560);
        var terminal = (Device)editor.Add(room, PieceKind.Terminal, 600, 560);
        terminal.Controls.Add(robot.Id);
        editor.Delete(room, robot);
        Assert.Empty(terminal.Controls);
        Assert.Empty(editor.Game.Validate());
    }

    [Fact]
    public void Storing_keeps_the_comments_of_untouched_files()
    {
        var files = new GameFiles
        {
            [GameDefinition.MainFile] = "# the game\nstart: a\n",
            [GameDefinition.RoomFile("a")] = "# the room\nname: A\nspawn: { x: 90, y: 560 }\nplatforms:\n- { x: 0, y: 560, width: 960 }\n",
        };
        var game = GameDefinition.Load(files, out var problems);
        Assert.Empty(problems);
        game.Info.Title = "New title";
        game.Store();
        Assert.StartsWith("# the room", files[GameDefinition.RoomFile("a")]);
        Assert.Contains("title: New title", files[GameDefinition.MainFile]);
    }
}
