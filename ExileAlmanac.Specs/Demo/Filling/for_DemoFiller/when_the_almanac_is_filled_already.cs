using Cratis.Arc.Commands;
using Cratis.Chronicle.ReadModels;
using ExileAlmanac.Atlas.Drops.Listing;
using ExileAlmanac.Atlas.Waystones.Opened;
using ExileAlmanac.Demo;
using ExileAlmanac.Demo.Filling;
using ExileAlmanac.Demo.Showing;
using ExileAlmanac.Gear.Wanted.Listing;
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

public class when_the_almanac_is_filled_already : Specification
{
    readonly string _path = InventedLogFile.PathFor(new(2001, 2, 3, 20, 0, 0));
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
        models.GetInstances<WantedItem>().Returns([
            new(DemoFiller.WantedRing, null!, default, null, "", null),
            new(DemoFiller.WantedHelmet, null!, default, null, "", null),
            new(DemoFiller.WantedSpear, null!, default, null, "", null),
            new(DemoFiller.WantedBoots, null!, default, DateTimeOffset.UnixEpoch, "Boots", 0)]);
        models.GetInstances<SessionPlan>().Returns([new SessionPlan(DemoFiller.Plan, default, 90, [], [], null)]);
        models.GetInstances<Sale>().Returns([new Sale(DemoFiller.LastSale, "Invented", null!, SaleState.Offered, [], 0, null)]);
        models.GetInstances<SealedCapsule>().Returns([new SealedCapsule(DemoFiller.Capsule, "Invented", null!, default, null)]);
        models.GetInstances<Drop>().Returns([new Drop(DemoFiller.LastDrop, "Invented", null!, "", default)]);
        models.GetInstances<OpenedWaystone>().Returns([new OpenedWaystone(DemoFiller.LastWaystone, "Invented", "Rare", 15, false, false, [], [], default, null, null)]);
        _services = new ServiceCollection().AddSingleton(models).AddSingleton(_pipeline).BuildServiceProvider();
        var scopes = _services.GetRequiredService<IServiceScopeFactory>();
        _library = new(scopes, TimeProvider.System, NullLogger<LogLibrary>.Instance);
        _board = new();
        _filler = new(scopes, _library, _board, _progress, TimeProvider.System, Substitute.For<IHostApplicationLifetime>(), NullLogger<DemoFiller>.Instance);
    }

    Task Because() => _filler.Fill(CancellationToken.None);

    [Fact] void should_add_nothing() => _pipeline.ReceivedCalls().ShouldBeEmpty();
    [Fact] void should_write_the_log_again_when_it_was_cleared_away() => File.Exists(_path).ShouldBeTrue();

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
