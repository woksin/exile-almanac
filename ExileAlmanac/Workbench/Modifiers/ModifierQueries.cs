using Cratis.Arc.Chronicle.ReadModels;
using ExileAlmanac.Gear.Notebook;

namespace ExileAlmanac.Workbench.Modifiers;

/// <summary>A read-only question with a body, since copied text can be too long for a query address.</summary>
[Command]
public record ReadItemModifiers(string Text)
{
    [Unprotected("The answer follows from the copy alone. Nothing is recorded.")]
    public ModifierAnswer Handle() => ModifierReader.Read(Text);
}

/// <summary>Keeps the request within the clipboard reader's size limit.</summary>
public class ReadItemModifiersValidator : CommandValidator<ReadItemModifiers>
{
    public ReadItemModifiersValidator() => RuleFor(command => command.Text).MaximumLength(Vault.Items.ItemText.MaximumLength);
}

/// <summary>Reads tiers from the notebook without adding them to the notebook's stored facts.</summary>
[ReadModel]
public record NotebookModifiers(ModifierAnswer? Item)
{
    /// <summary>Reads the item that a player opened from the notebook.</summary>
    public static ISubject<NotebookModifiers> ModifiersFromItem(string itemId, IReadModels models) =>
        models.Observe<NotebookItem>().Select(items => new NotebookModifiers(
            items.FirstOrDefault(item => !item.Discarded && item.Id.Value.ToString() == itemId) is { } found ? ModifierReader.Read(found.Text) : null)).AsLiveQuery();
}

/// <summary>The selectors for browsing a base, without transferring spawn data.</summary>
[ReadModel]
public record ModifierChoices(string DataDate, ModifierBase[] Bases)
{
    /// <summary>The catalog is fixed until the next data update.</summary>
    public static ISubject<ModifierChoices> Equipment() => LiveQueries.Always(new ModifierChoices(ModifierCatalog.Current.Date, ModifierCatalog.Current.Choices)).AsLiveQuery();
}
