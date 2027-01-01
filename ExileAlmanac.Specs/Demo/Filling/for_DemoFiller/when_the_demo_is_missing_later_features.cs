using Cratis.Arc.Commands;
using Cratis.Chronicle.ReadModels;
using ExileAlmanac.Atlas.Drops.Listing;
using ExileAlmanac.Atlas.Waystones.Opened;
using ExileAlmanac.Atlas.Waystones.Opening;
using ExileAlmanac.Atlas.Waystones.Toll;
using ExileAlmanac.Demo;
using ExileAlmanac.Demo.Filling;
using ExileAlmanac.Demo.Showing;
using ExileAlmanac.Gear.Wanted.Finding;
using ExileAlmanac.Gear.Wanted.Listing;
using ExileAlmanac.Gear.Wanted.Wanting;
using ExileAlmanac.Journal.LogFile.Choosing;
using ExileAlmanac.Journal.LogFile.Following;
using ExileAlmanac.Journal.Plans.Listing;
using ExileAlmanac.Market.Prices.Collecting;
using ExileAlmanac.Recap.Capsules.Listing;
using ExileAlmanac.Vault.Sales.Listing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;

namespace ExileAlmanac.Specs.Demo.Filling.for_DemoFiller;

public class when_the_demo_is_missing_later_features : Specification
{
    readonly string _path = InventedLogFile.PathFor(new(2001, 2, 4, 20, 0, 0));
    readonly ICommandPipeline _pipeline = Substitute.For<ICommandPipeline>();
    LogLibrary _library = null!;
    PriceBoard _board = null!;
    readonly DemoProgress _progress = new(new(true));
    ServiceProvider _services = null!;
    DemoFiller _filler = null!;

    void Establish()
    {
        var models = Substitute.For<IReadModels>();
        models.GetInstances<ChosenLogFile>().Returns([new ChosenLogFile("this-machine", _path)]);
        WantedItem existing = new(DemoFiller.WantedRing, null!, default, null, "", null);
        WantedItem boots = new(DemoFiller.WantedBoots, null!, default, null, "", null);
        models.GetInstances<WantedItem>().Returns([existing], [existing, boots]);
        models.GetInstances<SessionPlan>().Returns([new SessionPlan(DemoFiller.Plan, default, 90, [], [], null)]);
        models.GetInstances<Sale>().Returns([new Sale(DemoFiller.LastSale, "Invented", null!, SaleState.Offered, [], 0, null)]);
        models.GetInstances<SealedCapsule>().Returns([new SealedCapsule(DemoFiller.Capsule, "Invented", null!, default, null)]);
        models.GetInstances<Drop>().Returns([new Drop(DemoFiller.LastDrop, "Invented", null!, "", default)]);
        models.GetInstances<OpenedWaystone>().Returns([]);
        _pipeline.Execute(new object(), cancellationToken: CancellationToken.None).ReturnsForAnyArgs(new CommandResult());
        _services = new ServiceCollection().AddSingleton(models).AddSingleton(_pipeline).BuildServiceProvider();
        var scopes = _services.GetRequiredService<IServiceScopeFactory>();
        _library = new(scopes, TimeProvider.System, NullLogger<LogLibrary>.Instance);
        _board = new();
        _filler = new(scopes, _library, _board, _progress, TimeProvider.System, Substitute.For<IHostApplicationLifetime>(), NullLogger<DemoFiller>.Instance);
    }

    Task Because() => _filler.Fill(CancellationToken.None);

    object?[] Commands => [.. _pipeline.ReceivedCalls().Select(call => call.GetArguments()[0])];
    OpenWaystone[] Waystones => [.. Commands.OfType<OpenWaystone>()];

    [Fact] void should_add_only_the_missing_wishes() => Commands.OfType<WantItem>().Select(wish => wish.WishId)
        .ShouldContainOnly(DemoFiller.WantedHelmet, DemoFiller.WantedSpear, DemoFiller.WantedBoots);
    [Fact] void should_record_what_the_demo_player_found() => Commands.OfType<FindWantedItem>().Single().WishId.ShouldEqual(DemoFiller.WantedBoots);
    [Fact] void should_add_nothing_else() => Commands.Length.ShouldEqual(Waystones.Length + 4);
    [Fact] void should_end_with_the_mark() => Waystones[^1].WaystoneId.Value.ShouldEqual(DemoFiller.LastWaystone);
    [Fact] void should_give_enough_to_compare_every_modifier() => Waystones.SelectMany(waystone => waystone.Modifiers).CountBy(line => line)
        .ShouldEachConformTo(line => line.Value >= ModifierToll.LeastRuns && Waystones.Length - line.Value >= ModifierToll.LeastRuns);

    void Destroy()
    {
        Directory.Delete(Path.GetDirectoryName(_path)!, true);
        _filler.Dispose();
        _library.Dispose();
        _board.Dispose();
        _progress.Dispose();
        _services.Dispose();
    }
}
