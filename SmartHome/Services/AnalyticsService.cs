using SmartHome.Models;
using StackExchange.Redis;
using System.Globalization;

namespace SmartHome.Services;

public class AnalyticsService
{
    private readonly IDatabase _db;

    public AnalyticsService(IDatabase db)
    {
        _db = db;
    }

    #region Measurement

    private static readonly TimeSpan Retention = TimeSpan.FromHours(48);

    public async Task AddMeasurement(string deviceId, AddMeasurementRequest dto)
    {
        if (!await _db.KeyExistsAsync(RedisKeys.Device(deviceId)))
            throw new KeyNotFoundException($"Device with ID {deviceId} not found");

        var ts = new DateTimeOffset(dto.Timestamp ?? DateTime.UtcNow, TimeSpan.Zero).ToUnixTimeMilliseconds();

        var key = RedisKeys.Measurements(deviceId, dto.Type);

        var member = $"{ts}:{dto.Value.ToString(CultureInfo.InvariantCulture)}";

        var batch = _db.CreateBatch();
        var add = batch.SortedSetAddAsync(key, member, ts);
        var trim = batch.SortedSetRemoveRangeByScoreAsync(
            key, double.NegativeInfinity,
            DateTimeOffset.UtcNow.Subtract(Retention).ToUnixTimeMilliseconds()
        );
        var last = batch.StringSetAsync(RedisKeys.LastSeen(deviceId), ts);
        batch.Execute();

        await Task.WhenAll(add, trim, last);
    }

    public async Task<List<MeasurementPointDto>> GetAsync(
        string deviceId, MeasurementType type, DateTime from, DateTime to)
    {
        var key = RedisKeys.Measurements(deviceId, type);
        var min = new DateTimeOffset(from, TimeSpan.Zero).ToUnixTimeMilliseconds();
        var max = new DateTimeOffset(to, TimeSpan.Zero).ToUnixTimeMilliseconds();

        var entries = await _db.SortedSetRangeByScoreAsync(key, min, max);

        return entries.Select(e =>
        {
            var parts = e.ToString().Split(':');
            return new MeasurementPointDto
            {
                Timestamp = DateTimeOffset.FromUnixTimeMilliseconds(long.Parse(parts[0])).UtcDateTime,
                Value = double.Parse(parts[1], CultureInfo.InvariantCulture)
            };
        }).ToList();
    }

    public record MergedPointDto(long T, double? Temperature, double? Humidity, double? Power);

    private static string Unit(MeasurementType t) => t switch
    {
        MeasurementType.Temperature => "°C",
        MeasurementType.Humidity => "%",
        _ => "W"
    };

    public async Task<MeasurementSeriesDto> GetSeriesAsync(
        string deviceId, MeasurementType type, DateTime from, DateTime to)
    {
        await EnsureDeviceAsync(deviceId);
        return new MeasurementSeriesDto
        {
            DeviceId = deviceId,
            Type = type,
            Unit = Unit(type),
            Points = await GetAsync(deviceId, type, from, to)
        };
    }

    public async Task<List<MergedPointDto>> GetMergedAsync(
        string deviceId, DateTime from, DateTime to)
    {
        await EnsureDeviceAsync(deviceId);

        var temp = GetAsync(deviceId, MeasurementType.Temperature, from, to);
        var hum = GetAsync(deviceId, MeasurementType.Humidity, from, to);
        var power = GetAsync(deviceId, MeasurementType.Power, from, to);
        await Task.WhenAll(temp, hum, power);

        static long Ms(MeasurementPointDto p) => new DateTimeOffset(p.Timestamp, TimeSpan.Zero).ToUnixTimeMilliseconds();

        var t = temp.Result.ToDictionary(Ms, p => p.Value);
        var h = hum.Result.ToDictionary(Ms, p => p.Value);
        var w = power.Result.ToDictionary(Ms, p => p.Value);

        return t.Keys.Union(h.Keys).Union(w.Keys).OrderBy(k => k)
            .Select(k => new MergedPointDto(
                k,
                t.TryGetValue(k, out var a) ? a : null,
                h.TryGetValue(k, out var b) ? b : null,
                w.TryGetValue(k, out var c) ? c : null))
            .ToList();
    }

    private async Task EnsureDeviceAsync(string id)
    {
        if (!await _db.KeyExistsAsync(RedisKeys.Device(id)))
            throw new KeyNotFoundException($"Device with ID {id} not found.");
    }

    #endregion
}