using ExileAlmanac.Market.Guessing.Judging;

namespace ExileAlmanac.Market.Guessing.Finishing;

/// <summary>Keeps a finished round, with the prices it was played at.</summary>
/// <param name="RoundId">The round.</param>
/// <param name="League">The league the prices were from.</param>
/// <param name="PricedAt">The hour the prices were from.</param>
/// <param name="Guesses">Every question with its answer, in order.</param>
[Command]
public record FinishPriceRound(PriceRoundId RoundId, string League, DateTimeOffset PricedAt, PriceGuess[] Guesses)
{
    public Result<PriceRoundFinished, ValidationResult> Handle(PlayedRound? played) => played is null
        ? new PriceRoundFinished(League, PricedAt, Guesses)
        : ValidationResult.Error("This round is already kept.", [nameof(RoundId)]);
}

public class FinishPriceRoundValidator : CommandValidator<FinishPriceRound>
{
    public FinishPriceRoundValidator()
    {
        RuleFor(command => command.RoundId).NotNull().NotEqual(PriceRoundId.NotSet);
        RuleFor(command => command.League).NotEmpty();
        RuleFor(command => command.Guesses).NotEmpty().WithMessage("Answer the questions first.");
        RuleForEach(command => command.Guesses).Must(IsAnswered).WithMessage("An answer in this round does not fit its question.");
    }

    static bool IsAnswered(PriceGuess guess) =>
        guess is { First.Divine: > 0, Second.Divine: > 0, Edges: not null, Chosen: >= 0 } &&
        guess.Chosen < (guess.Kind == QuestionKind.WorthMore ? 2 : guess.Edges.Length + 1);
}

[EventType("price-round-finished")]
public record PriceRoundFinished(string League, DateTimeOffset PricedAt, PriceGuess[] Guesses);
