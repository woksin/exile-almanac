using System.Buffers;
using System.IO.Pipelines;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using Cratis.Chronicle.Events;
using Cratis.Chronicle.EventSequences;
using ExileAlmanac.Keeping.Exporting;
using ExileAlmanac.Market.Prices.Collecting;

namespace ExileAlmanac.Keeping.Restoring;

internal enum RestoreRefusal
{
    Malformed,
    Incomplete,
    UnknownVersion,
    UnknownType,
    TooLarge,
    NotNew,
    Expired,
    NotSaved,
    StoppedPartway
}

internal record RestoreError(RestoreRefusal Kind, string Reason);
internal record ExportKind(string Type, int Count, bool Skipped);
internal record ExportPreview(int Version, DateTimeOffset ExportedAt, DateTimeOffset? First, DateTimeOffset? Last, bool Complete, ExportKind[] Kinds, int ToRestore);

/// <param name="Preview">What the file holds.</param>
/// <param name="Batches">The player's events in their order, in pieces that each fit in one request.</param>
internal record CheckedExport(ExportPreview Preview, IReadOnlyList<IReadOnlyList<EventForEventSourceId>> Batches);

/// <summary>Reads version 1 JSON Lines without trusting the file to choose CLR types.</summary>
internal static class ReadingExport
{
    // Feed prices are most of a long export. They are skipped while reading and never held in memory.
    internal const int MaximumUploadBytes = 512 * 1024 * 1024;
    const int MaximumLineBytes = 2 * 1024 * 1024;
    // One AppendMany uses one gRPC request (100 MiB by default on both ends). Leave room for wire metadata and escaping.
    const int MaximumBatchBytes = 8 * 1024 * 1024;
    internal const int MaximumBatchEvents = 5_000;

    // The player's own events are held until they are confirmed.
    const int MaximumPlayerBytes = 128 * 1024 * 1024;

    // The collector is the only writer at startup. League choices and watch history belong to the player.
    static readonly HashSet<Type> _automaticTypes = [typeof(PricesMoved)];

    internal static readonly RestoreError UploadLimit = new(RestoreRefusal.TooLarge, "The export is over 512 MiB.");

    internal static bool IsAutomatic(Type type) => _automaticTypes.Contains(type);

    internal static async Task<Result<CheckedExport, RestoreError>> Read(
        Stream stream, IReadOnlyDictionary<(string Id, uint Generation), Type> types, JsonSerializerOptions options, CancellationToken cancellationToken = default)
    {
        var json = new JsonSerializerOptions(options)
        {
            RespectRequiredConstructorParameters = true,
            RespectNullableAnnotations = true,
            UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
            NumberHandling = JsonNumberHandling.Strict,
            AllowDuplicateProperties = false,
            TypeInfoResolver = (options.TypeInfoResolver ?? new DefaultJsonTypeInfoResolver()).WithAddedModifier(AllowWhatWasEmpty)
        };
        var reader = PipeReader.Create(stream, new StreamPipeReaderOptions(leaveOpen: true));
        var export = new ExportInProgress(types, json);
        long bytes = 0;
        try
        {
            while (true)
            {
                var read = await reader.ReadAsync(cancellationToken);
                var remaining = read.Buffer;
                if (ReadLines(export, ref remaining, ref bytes) is { } error)
                    return error;
                if (read.IsCompleted)
                    return Finish(export, remaining);
                reader.AdvanceTo(remaining.Start, remaining.End);
            }
        }
        catch (BadHttpRequestException error) when (error.StatusCode == StatusCodes.Status413PayloadTooLarge)
        {
            return UploadLimit;
        }
        finally
        {
            await reader.CompleteAsync();
        }
    }

    static RestoreError? ReadLines(ExportInProgress export, ref ReadOnlySequence<byte> remaining, ref long bytes)
    {
        while (remaining.PositionOf((byte)'\n') is { } end)
        {
            var line = remaining.Slice(0, end);
            bytes += line.Length + 1;
            if ((CheckSize(bytes, line.Length) ?? export.ReadLine(line)) is { } error)
                return error;
            remaining = remaining.Slice(remaining.GetPosition(1, end));
        }
        return CheckSize(bytes + remaining.Length, remaining.Length);
    }

    static Result<CheckedExport, RestoreError> Finish(ExportInProgress export, ReadOnlySequence<byte> remaining) =>
        !remaining.IsEmpty && export.ReadLine(remaining) is { } error ? error : export.Finish();

    // The export leaves out what was empty, so only a value that can never be empty has to be there.
    static void AllowWhatWasEmpty(JsonTypeInfo type)
    {
        if (type.Kind != JsonTypeInfoKind.Object)
            return;
        foreach (var property in type.Properties.Where(property => property.IsRequired && property.IsSetNullable))
            property.IsRequired = false;
    }

    static RestoreError? CheckSize(long bytes, long lineBytes) => bytes > MaximumUploadBytes ? UploadLimit
        : lineBytes > MaximumLineBytes ? new(RestoreRefusal.TooLarge, "A line in the export is over 2 MiB.") : null;

    sealed record EventLine(ulong Sequence, string Type, uint Generation, string Source, DateTimeOffset RecordedAt, JsonElement Content);

    sealed class ExportInProgress(IReadOnlyDictionary<(string Id, uint Generation), Type> types, JsonSerializerOptions json)
    {
        readonly List<List<EventForEventSourceId>> _batches = [];
        readonly Dictionary<string, ExportKind> _kinds = new(StringComparer.Ordinal);
        ExportHeader? _header;
        DateTimeOffset? _first;
        DateTimeOffset? _last;
        ulong? _sequence;
        int _count;
        int _line;
        long _playerBytes;
        long _batchBytes;
        bool _complete;

        internal RestoreError? ReadLine(ReadOnlySequence<byte> line)
        {
            _line++;
            try
            {
                using var document = JsonDocument.Parse(line, new JsonDocumentOptions { AllowDuplicateProperties = false });
                var root = document.RootElement;
                if (root.ValueKind != JsonValueKind.Object || _complete)
                    return Malformed();
                if (_header is null)
                    return ReadHeader(root);
                return root.TryGetProperty("events", out _) ? ReadFooter(root) : ReadEvent(root, line.Length);
            }
            catch (Exception error) when (error is JsonException or FormatException or OverflowException or ArgumentException)
            {
                // Concept and enum converters can report malformed input without wrapping it in JsonException.
                return Malformed();
            }
        }

        internal Result<CheckedExport, RestoreError> Finish() => !_complete || _header is null
            ? new RestoreError(RestoreRefusal.Incomplete, "The export has no complete footer. It may have been cut short.")
            : new CheckedExport(new(_header.Version, _header.ExportedAt, _first, _last, true, [.. _kinds.Values.OrderBy(kind => kind.Type, StringComparer.Ordinal)], _batches.Sum(batch => batch.Count)), _batches);

        RestoreError? ReadHeader(JsonElement root)
        {
            var header = root.Deserialize<ExportHeader>(json);
            if (header is null || header.Format != AlmanacExport.Format)
                return new(RestoreRefusal.Malformed, "This is not an Exile Almanac export.");
            if (header.Version != AlmanacExport.Version)
                return new(RestoreRefusal.UnknownVersion, $"Export format version {header.Version} is not supported.");
            _header = header;
            return null;
        }

        RestoreError? ReadFooter(JsonElement root)
        {
            var footer = root.Deserialize<ExportFooter>(json);
            if (root.EnumerateObject().Count() != 1 || footer is null || footer.Events < 0)
                return Malformed();
            if (footer.Events != _count)
                return new(RestoreRefusal.Incomplete, "The footer count does not match the events in the file.");
            _complete = true;
            return null;
        }

        RestoreError? ReadEvent(JsonElement root, long lineBytes)
        {
            var entry = root.Deserialize<EventLine>(json);
            if (entry is null || !ValidEnvelope(entry))
                return Malformed();
            if (!types.TryGetValue((entry.Type, entry.Generation), out var type))
                return new(RestoreRefusal.UnknownType, $"The event type '{entry.Type}' (generation {entry.Generation}) on line {_line} is not known.");
            if (entry.Content.Deserialize(type, json) is not { } content)
                return Malformed();

            var skipped = IsAutomatic(type);
            if (!skipped && Keep(entry, content, lineBytes) is { } refusal)
                return refusal;
            Count(entry, skipped);
            return null;
        }

        bool ValidEnvelope(EventLine entry) =>
            !string.IsNullOrWhiteSpace(entry.Source) && entry.Source.Length <= 1024 && !entry.Source.Contains('\0') &&
            !string.IsNullOrWhiteSpace(entry.Type) && entry.Type.Length <= 200 && entry.Content.ValueKind == JsonValueKind.Object &&
            (_sequence is null || entry.Sequence > _sequence);

        RestoreError? Keep(EventLine entry, object content, long lineBytes)
        {
            _playerBytes += lineBytes;
            if (_playerBytes > MaximumPlayerBytes)
                return new(RestoreRefusal.TooLarge, "The player history in the export is over 128 MiB. Nothing was restored.");
            if (_batches.Count == 0 || _batches[^1].Count == MaximumBatchEvents || _batchBytes + lineBytes > MaximumBatchBytes)
            {
                _batches.Add([]);
                _batchBytes = 0;
            }
            _batchBytes += lineBytes;
            _batches[^1].Add(new(entry.Source, content) { Occurred = entry.RecordedAt });
            return null;
        }

        void Count(EventLine entry, bool skipped)
        {
            _kinds[entry.Type] = _kinds.TryGetValue(entry.Type, out var kind) ? kind with { Count = kind.Count + 1 } : new(entry.Type, 1, skipped);
            _sequence = entry.Sequence;
            _count++;
            if (_first is null || entry.RecordedAt < _first)
                _first = entry.RecordedAt;
            if (_last is null || entry.RecordedAt > _last)
                _last = entry.RecordedAt;
        }

        RestoreError Malformed() => new(RestoreRefusal.Malformed, $"Line {_line} is not a readable export line.");
    }
}
