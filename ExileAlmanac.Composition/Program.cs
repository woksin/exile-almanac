using Aspire.Hosting.Utils;
using Cratis.Chronicle.Aspire;

var builder = DistributedApplication.CreateBuilder(args);

// Every database choice runs the Chronicle development image: it creates the development client
// credentials the backend connects with and a self-signed certificate. Do not use it in production.

// Chronicle's SQLite files live in a named volume only the container opens. A SQLite file shared between a container
// and this machine gets corrupted under concurrent use, so the backend reads through Chronicle's API instead.
var chronicle = builder
    .AddCratisChronicle(configure: chronicleBuilder => chronicleBuilder.WithSqlite("Data Source=/data/chronicle.db"))
    .WithImageTag("19.286.0-development");
chronicle.WithVolume(VolumeNameGenerator.Generate(chronicle, "data"), "/data");

// The Chronicle client reads Cratis:Chronicle:ConnectionString rather than Aspire's ConnectionStrings,
// so hand it the address Aspire assigned, with the development client credentials.
var chronicleGrpc = chronicle.GetEndpoint("grpc");

// A fixed address, so it can be bookmarked and the frontend development server knows where to find it.
var almanac = builder.AddDotnetProject("backend", "../ExileAlmanac/ExileAlmanac.csproj")
    .WithHttpEndpoint(port: 5210)
    .WithReference(chronicle)
    .WithEnvironment(
        "Cratis__Chronicle__ConnectionString",
        ReferenceExpression.Create($"chronicle://chronicle-dev-client:chronicle-dev-secret@{chronicleGrpc.Property(EndpointProperty.Host)}:{chronicleGrpc.Property(EndpointProperty.Port)}"))
    .WithEnvironment("ASPNETCORE_ENVIRONMENT", "Development")
    .WithEnvironment("Almanac__Demo", builder.Configuration["Almanac:Demo"] ?? "false")
    .WithEnvironment("Ask__Endpoint", builder.Configuration["Ask:Endpoint"] ?? string.Empty)
    .WithEnvironment("Ask__Model", builder.Configuration["Ask:Model"] ?? string.Empty)
    .WaitFor(chronicle);

// A secret parameter, so that Aspire's dashboard masks it.
if (builder.Configuration["Ask:Key"] is { Length: > 0 } askKey)
    almanac.WithEnvironment("Ask__Key", builder.AddParameter("ask-key", askKey, secret: true));

builder.Build().Run();
