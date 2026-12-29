using System.Globalization;

namespace QuestSharp.Platform;

/// <summary>
/// Logic is English; texts can be any language. A game translates with <c>lang/{code}.yaml</c> (English text: translation);
/// the runtime's own messages and verbs are built in for English and Italian.
/// </summary>
public sealed class Texts
{
    private readonly Dictionary<string, string> map = new(StringComparer.Ordinal);

    public Texts(GameFiles files, string? language, IReadOnlyDictionary<string, string>? more = null)
    {
        Language = string.IsNullOrWhiteSpace(language) ? "en" : language.ToLower(CultureInfo.InvariantCulture);
        if (Language == "en") return;
        foreach (var (k, v) in more ?? new Dictionary<string, string>()) map[k] = v;
        if (Language == "it")
            foreach (var (k, v) in Italian) map[k] = v;
        if (Language.All(char.IsLetter) && files[$"lang/{Language}.yaml"] is { } text)
            foreach (var (k, v) in Yaml.Read<Dictionary<string, string>>(text)) map[k] = v;
    }

    public string Language { get; }

    public string T(string text) => map.GetValueOrDefault(text, text);

    private static readonly Dictionary<string, string> Italian = new()
    {
        ["You are too far from the {0}."] = "Sei troppo lontano: {0}.",
        ["You search the {0}..."] = "Stai frugando: {0}...",
        ["Nothing useful."] = "Niente di utile.",
        ["You already searched it."] = "L'hai già frugato.",
        ["Taken: {0}."] = "Preso: {0}.",
        ["You need: {0}."] = "Ti serve: {0}.",
        ["The door is locked."] = "La porta è chiusa.",
        ["It wants a code: open it from a terminal with Unlock(code)."] = "Vuole un codice: aprila da un terminale con Unlock(codice).",
        ["The {0} opens."] = "Si apre: {0}.",
        ["The {0} closes."] = "Si chiude: {0}.",
        ["{0} stops."] = "{0} si ferma.",
        ["{0} starts again."] = "{0} riparte.",
        ["The lock wants a code: use Unlock(code)."] = "La serratura vuole un codice: usa Unlock(codice).",
        ["Wrong code."] = "Codice errato.",
        ["A robot catches you!"] = "Un robot ti ha preso!",
        ["You did it: you are out."] = "Ce l'hai fatta: sei fuori.",
        ["You are carrying: {0}."] = "Hai con te: {0}.",
        ["You are carrying nothing."] = "Non hai nulla.",
        ["You don't see that here."] = "Qui non c'è.",
        ["I don't understand."] = "Non capisco.",
        ["Arrows move, space jumps, E uses what is near. Or pick a verb and click, or type: examine, search, use, open."] =
            "Frecce per muoverti, spazio per saltare, E per usare ciò che è vicino. Oppure scegli un verbo e clicca, o scrivi: esamina, cerca, usa, apri.",
        ["Program finished."] = "Programma terminato.",
        ["Time: {0}"] = "Tempo: {0}",
        ["Times caught: {0}"] = "Volte catturato: {0}",
        ["Play again"] = "Gioca ancora",
        ["Look back"] = "Riguarda",
        ["You did it!"] = "Ce l'hai fatta!",
        ["The End"] = "Fine",
        ["Moves"] = "Mosse",
        ["what do you want to do?"] = "cosa vuoi fare?",
        ["Game view"] = "Scena di gioco",
        ["Actions"] = "Azioni",
        ["Examine"] = "Esamina",
        ["Search"] = "Cerca",
        ["Use"] = "Usa",
        ["Open"] = "Apri",
        ["Room log"] = "Registro",
        ["Inventory"] = "Inventario",
        ["Empty"] = "Vuoto",
        ["Command"] = "Comando",
        ["Type a command"] = "Scrivi un comando",
        ["Enter"] = "Invia",
        ["Move"] = "Muovi",
        ["Space"] = "Spazio",
        ["Jump"] = "Salta",
        ["Click to walk or act"] = "Clicca per camminare o interagire",
        ["Run"] = "Esegui",
        ["Close"] = "Chiudi",
        ["Controls"] = "Controlla",
        ["Room paused"] = "Stanza in pausa",
        ["Room active"] = "Stanza attiva",
        ["Program"] = "Programma",
        ["Program output"] = "Output del programma",
        ["Save / Load"] = "Salva / Carica",
        ["Saved games"] = "Partite salvate",
        ["Automatic"] = "Automatico",
        ["Slot {0}"] = "Posizione {0}",
        ["Save"] = "Salva",
        ["Load"] = "Carica",
        ["New game"] = "Nuova partita",
        ["Click again to start over"] = "Clicca ancora per ricominciare",
        ["Game saved."] = "Partita salvata.",
        ["Game loaded."] = "Partita caricata.",
        ["The game could not be saved."] = "Non è stato possibile salvare la partita.",
        ["This saved game does not match the game any more."] = "Questa partita salvata non corrisponde più al gioco.",
    };
}
