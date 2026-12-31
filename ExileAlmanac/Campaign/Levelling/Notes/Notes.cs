using ExileAlmanac.Campaign.Levelling.Noting;
using ExileAlmanac.Campaign.Levelling.Removing;
using ExileAlmanac.Journal.Sessions;

namespace ExileAlmanac.Campaign.Levelling.Notes;

/// <summary>What the player wrote about an area.</summary>
/// <param name="Id">The area.</param>
/// <param name="Text">The note.</param>
[ReadModel]
public record AreaNote(AreaCode Id, string Text)
{
    /// <summary>Every note.</summary>
    /// <param name="models">The read models.</param>
    /// <returns>The notes, again after every change.</returns>
    public static ISubject<IEnumerable<AreaNote>> AllAreaNotes(IReadModels models) =>
        models.Observe<AreaNote>().AsLiveQuery();

    /// <summary>The note on the area the player was last seen in, whoever is played.</summary>
    /// <param name="models">The read models.</param>
    /// <returns>At most one, again after every change.</returns>
    public static ISubject<IEnumerable<AreaNote>> NoteOnThisArea(IReadModels models) =>
        Timeline.Observe(models).CombineLatest(models.Observe<AreaNote>(), OnLastArea).AsLiveQuery();

    internal static IEnumerable<AreaNote> OnLastArea(Visit[] visits, IEnumerable<AreaNote> notes) =>
        visits.Length == 0 ? [] : [.. notes.Where(note => note.Id.Value == visits[^1].Area.Code)];

    public static AreaNote Reduce(AreaNoted noted, AreaNote? current, EventContext context) => new(context.EventSourceId.Value, noted.Note);

    public static AreaNote? Reduce(AreaNoteRemoved removed, AreaNote? current) => null;
}
