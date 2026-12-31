namespace ExileAlmanac.Ask.Answering;

/// <summary>What the page may say about the model that answers. It never tells of a key.</summary>
/// <param name="Name">The model's name, or empty when asking is off.</param>
/// <param name="Destination">Where a question and its figures go.</param>
/// <param name="Problem">What is wrong with the settings, or empty.</param>
[ReadModel]
public record ModelInUse(string Name, string Destination, string Problem)
{
    /// <summary>Tells which model is set up.</summary>
    /// <param name="configuration">The almanac's settings.</param>
    /// <returns>The model, or that there is none.</returns>
    public static ModelInUse FindModelInUse(IConfiguration configuration)
    {
        var chosen = ChosenModel.In(configuration);
        if (chosen.TryGetError(out var problem))
            return new(string.Empty, string.Empty, problem);
        var model = chosen.GetResult();
        return new(model.Name, model.Destination, string.Empty);
    }
}
