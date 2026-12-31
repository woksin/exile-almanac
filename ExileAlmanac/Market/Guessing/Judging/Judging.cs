using ExileAlmanac.Market.Guessing.Finishing;

namespace ExileAlmanac.Market.Guessing.Judging;

/// <summary>A round the player finished.</summary>
/// <param name="Id">The round.</param>
/// <param name="Guesses">Every question with its answer.</param>
/// <param name="FinishedAt">When.</param>
[ReadModel]
public record PlayedRound(PriceRoundId Id, PriceGuess[] Guesses, DateTimeOffset FinishedAt)
{
    public static PlayedRound Reduce(PriceRoundFinished finished, PlayedRound? current, EventContext context) =>
        new(Guid.Parse(context.EventSourceId.Value), finished.Guesses, context.Occurred);
}

/// <summary>How the later half of the answers compares with the earlier half.</summary>
public enum JudgementChange
{
    TooFewAnswers = 0,
    AboutTheSame = 1,
    Better = 2,
    Worse = 3
}

/// <summary>How well the player judges prices in one category, over every round and league.</summary>
/// <param name="Id">The category.</param>
/// <param name="Answers">How many answers were about it.</param>
/// <param name="Right">How many were right.</param>
/// <param name="Earlier">How many are in the earlier half.</param>
/// <param name="EarlierRight">How many of those were right.</param>
/// <param name="Later">How many are in the later half.</param>
/// <param name="LaterRight">How many of those were right.</param>
/// <param name="Change">What the halves say about a change.</param>
[ReadModel]
public record CategoryJudgement(string Id, int Answers, int Right, int Earlier, int EarlierRight, int Later, int LaterRight, JudgementChange Change)
{
    // Our own limits: with fewer answers, or a smaller difference, luck explains the change too easily.
    const int FewestInHalf = 10;
    const double LeastDifference = 0.25;

    /// <summary>Every category the player was asked about, the one most often wrong first.</summary>
    /// <param name="models">The read models.</param>
    /// <returns>The categories, again after every round.</returns>
    public static ISubject<IEnumerable<CategoryJudgement>> JudgedCategories(IReadModels models) => models.Observe<PlayedRound>().Select(From).AsLiveQuery();

    internal static IEnumerable<CategoryJudgement> From(IEnumerable<PlayedRound> rounds) =>
        [.. rounds.OrderBy(round => round.FinishedAt).SelectMany(round => round.Guesses)
            .SelectMany(guess => guess.Categories().Select(category => (Category: category, IsRight: guess.TimesOff() <= 1)))
            .GroupBy(answer => answer.Category, answer => answer.IsRight)
            .Select(answers => Of(answers.Key, [.. answers]))
            .OrderBy(judged => (double)judged.Right / judged.Answers).ThenByDescending(judged => judged.Answers)];

    static CategoryJudgement Of(string category, bool[] answers)
    {
        var half = answers.Length / 2;
        var earlier = answers[..half].Count(right => right);
        var later = answers[half..].Count(right => right);
        return new(category, answers.Length, earlier + later, half, earlier, answers.Length - half, later, Compare(half, earlier, answers.Length - half, later));
    }

    static JudgementChange Compare(int earlier, int earlierRight, int later, int laterRight)
    {
        if (earlier < FewestInHalf) return JudgementChange.TooFewAnswers;
        return (((double)laterRight / later) - ((double)earlierRight / earlier)) switch
        {
            >= LeastDifference => JudgementChange.Better,
            <= -LeastDifference => JudgementChange.Worse,
            _ => JudgementChange.AboutTheSame
        };
    }
}
