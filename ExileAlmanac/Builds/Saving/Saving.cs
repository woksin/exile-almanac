using Cratis.Arc.Chronicle.ReadModels;
using ExileAlmanac.Builds.Listing;
using ExileAlmanac.Journal.Characters;
using ExileAlmanac.Journal.Characters.Listing;

namespace ExileAlmanac.Builds.Saving;

/// <summary>Saves how a character is built from a moment on, as Path of Building writes it.</summary>
/// <param name="BuildVersionId">The new version.</param>
/// <param name="Character">The character.</param>
/// <param name="Code">The code from Path of Building.</param>
/// <param name="Note">What the player changed and why, or empty.</param>
/// <param name="UsedFrom">When the character began to play like this, or nothing for now.</param>
[Command]
public record SaveBuild(BuildVersionId BuildVersionId, string Character, string Code, string Note, DateTimeOffset? UsedFrom)
{
    [Unprotected("Two identical versions saved in the same instant are harmless, and one of them can be removed.")]
    public async Task<Result<BuildSaved, ValidationResult>> Handle(BuildVersion? version, IReadModels models, TimeProvider clock)
    {
        if (version is not null)
            return ValidationResult.Error("This version is already saved.", [nameof(BuildVersionId)]);

        var now = clock.GetUtcNow();
        var from = UsedFrom ?? now;
        if (from > now)
            return ValidationResult.Error("The start cannot be in the future.", [nameof(UsedFrom)]);
        if (!(await models.GetInstances<ClaimedCharacter>()).Any(claim => !claim.Released && claim.Id.Value == Character))
            return ValidationResult.Error("This character is not marked as yours. Add it on the Game log page first.", [nameof(Character)]);

        var code = PobCode.Tidy(Code);
        var before = (await models.GetInstances<BuildVersion>()).Where(saved => saved.Character == Character && saved.UsedFrom <= from).MaxBy(saved => (saved.UsedFrom, saved.SavedAt));
        return before?.Code == code
            ? ValidationResult.Error("This is the same code as the version before it. Generate a new code after you change the build.", [nameof(Code)])
            : new BuildSaved(Character, PobCode.Read(code).Build!, code, Note.Trim(), from, now);
    }
}

public class SaveBuildValidator : CommandValidator<SaveBuild>
{
    public SaveBuildValidator()
    {
        RuleFor(command => command.BuildVersionId).NotNull().NotEqual(BuildVersionId.NotSet);
        RuleFor(command => command.Character).NotEmpty().WithMessage("Choose a character.").MaximumLength(CharacterName.MaximumLength).WithMessage("Choose a character.");
        RuleFor(command => command.Code).Custom((code, context) =>
        {
            if (PobCode.Read(code).Problem is { Length: > 0 } problem)
                context.AddFailure(problem);
        });
        RuleFor(command => command.Note).NotNull().MaximumLength(500).WithMessage("Use at most 500 characters.");
    }
}

[EventType("build-saved")]
public record BuildSaved(string Character, BuildSheet Build, string Code, string Note, DateTimeOffset UsedFrom, DateTimeOffset SavedAt);
