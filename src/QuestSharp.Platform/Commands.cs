namespace QuestSharp.Platform;

/// <summary>Typed commands ("search the cabinet", "usa il terminale"): verb + the name or id of a thing in the room.</summary>
public static class Commands
{
    private static readonly Dictionary<string, string[]> Verbs = new()
    {
        [PlatformVerbs.Examine] = ["examine", "look", "read", "x", "esamina", "guarda", "leggi"],
        [PlatformVerbs.Search] = ["search", "rummage", "cerca", "fruga", "perquisisci"],
        [PlatformVerbs.Use] = ["use", "hack", "activate", "usa", "hackera", "attiva"],
        [PlatformVerbs.Open] = ["open", "enter", "apri", "entra", "esci"],
        [PlatformVerbs.Walk] = ["walk", "go", "vai", "cammina"],
        ["inventory"] = ["inventory", "i", "inv", "inventario"],
        ["help"] = ["help", "aiuto", "?"],
    };

    public static void Submit(PlatformGame game, string input)
    {
        var words = input.ToLowerInvariant().Split([' ', ',', '.', '!', '\'', ';', ':'], StringSplitOptions.RemoveEmptyEntries);
        if (words.Length == 0) return;
        var verb = Verbs.FirstOrDefault(v => v.Value.Contains(words[0])).Key;
        if (verb is null) { game.Say("I don't understand."); return; }
        if (verb == "help")
        {
            game.Say("Arrows move, space jumps, E uses what is near. Or pick a verb and click, or type: examine, search, use, open.");
            return;
        }
        if (verb == "inventory")
        {
            if (game.Inventory.Count == 0) game.Say("You are carrying nothing.");
            else game.Say("You are carrying: {0}.", string.Join(", ", game.Inventory.Select(game.Texts.T)));
            return;
        }
        if (words.Length == 1 && verb == PlatformVerbs.Examine) { game.Say(game.Room.Description); return; }

        var rest = " " + string.Join(' ', words[1..]) + " ";
        var target = game.Room.Elements()
            .SelectMany(e => new[] { e.Id, e.Name, game.NameOf(e) }.Where(n => n.Length > 0).Select(n => (Element: e, Name: n.ToLowerInvariant())))
            .Where(c => rest.Contains($" {c.Name} "))
            .OrderByDescending(c => c.Name.Length)
            .Select(c => c.Element)
            .FirstOrDefault();
        if (target is null) game.Say("You don't see that here.");
        else game.Command(verb == PlatformVerbs.Walk ? PlatformVerbs.Walk : verb, target);
    }
}
