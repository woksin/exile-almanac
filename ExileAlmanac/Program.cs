using Cratis.Arc;
using Cratis.Chronicle;
using ExileAlmanac.Ask.Answering;
using ExileAlmanac.Demo;
using ExileAlmanac.Demo.Filling;
using ExileAlmanac.Demo.Showing;
using ExileAlmanac.Journal.LogFile.Following;
using ExileAlmanac.Journal.LogFile.Importing;
using ExileAlmanac.Keeping.Exporting;
using ExileAlmanac.Keeping.Restoring;
using ExileAlmanac.Market.Prices.Collecting;

var builder = WebApplication.CreateBuilder(args);

// Everything here belongs to the person at this machine, so listen on loopback unless told otherwise.
if (string.IsNullOrWhiteSpace(builder.Configuration["urls"]) && !builder.Configuration.GetSection("Kestrel:Endpoints").Exists())
    builder.WebHost.UseUrls("http://localhost:5210");

var demo = new DemoMode(builder.Configuration.GetValue(DemoMode.Setting, false));
if (demo.On)
    builder.Configuration["Cratis:Chronicle:EventStore"] = DemoMode.EventStore;

builder.AddServiceDefaults();
builder.AddCratis();

// Keep route skipping paired with CratisProxiesSegmentsToSkip in the project file.
builder.Services.PostConfigure<ArcOptions>(o => o.GeneratedApis.SegmentsToSkipForRoute = "ExileAlmanac".Split('.').Length);

// An empty list accepts only the almanac's own pages; without it any website could open a live query on this machine.
builder.Services.PostConfigure<ArcOptions>(o => o.Query.AllowedWebSocketOrigins ??= []);

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton(demo);
builder.Services.AddSingleton<DemoProgress>();
if (demo.On)
    builder.Services.AddHostedService<DemoFiller>();
builder.Services.AddSingleton<LogLibrary>();
builder.Services.AddHostedService<LogFollower>();
builder.Services.AddSingleton<PriceBoard>();
builder.Services.AddSingleton<ReviewedExport>();
builder.Services.AddScoped(services =>
{
    var store = services.GetRequiredService<IEventStore>();
    return new RestoreAlmanac(store.EventLog, store.EventTypes, services.GetRequiredService<TimeProvider>());
});
builder.Services.AddHostedService<PriceCollector>();
builder.Services.AddHttpClient<ExchangeFeed>(client =>
{
    client.BaseAddress = new("https://web.poecdn.com/api/currency-exchange/poe2/");
    client.DefaultRequestHeaders.UserAgent.ParseAdd("ExileAlmanac/0.1 (local companion app; contact: github.com/woksin/exile-almanac)");
}).ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler { AutomaticDecompression = System.Net.DecompressionMethods.All });

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options => options.AddConcepts());

var app = builder.Build();

// The names in /assets change with their content. Everything else is asked for again, or a browser keeps showing the almanac from before an upgrade.
StaticFileOptions pages = new()
{
    OnPrepareResponse = file => file.Context.Response.Headers.CacheControl =
        file.Context.Request.Path.StartsWithSegments("/assets") ? "public, max-age=31536000, immutable" : "no-cache"
};
app.UseRouting();
app.UseDefaultFiles();
app.UseStaticFiles(pages);
app.UseWebSockets();
app.MapLogImport();
app.MapExport();
app.MapRestore();
app.MapAsk();
app.UseCratis();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.MapDefaultEndpoints();
app.MapFallbackToFile("/index.html", pages);

await app.RunAsync();
