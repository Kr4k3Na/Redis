using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace SmartHome.Models;

// ============================================================
// ENUMI
// ============================================================

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum DeviceType
{
    Thermostat,
    TemperatureSensor,
    HumiditySensor,
    SmartPlug,
    EnergyMeter,
    Other
}

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum DeviceStatus
{
    Online,
    Offline,
    Warning
}

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum MeasurementType
{
    Temperature,   // °C
    Humidity,      // %
    Power          // W
}

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum AlertType
{
    TemperatureThresholdExceeded,
    PowerThresholdExceeded,
    HumidityThresholdExceeded,
    DeviceOffline,
    DeviceBackOnline
}

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum AlertSeverity
{
    Info,
    Warning,
    Critical
}

// ============================================================
// DOMENSKI MODELI
// ============================================================

/// <summary>Metapodaci uređaja. Čuva se u Redis Hash: device:{id}</summary>
public class Device
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public DeviceType Type { get; set; }
    public string Room { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Ne čuva se u Hash-u, već se učitava iz String ključeva:
    // device:{id}:state i device:{id}:last_seen
    public DeviceStatus Status { get; set; } = DeviceStatus.Offline;
    public DateTime? LastSeen { get; set; }
}

/// <summary>Konfiguracija uređaja. Čuva se kao JSON: device:{id}:config</summary>
public class DeviceConfig
{
    public Thresholds Thresholds { get; set; } = new();
    public NotificationSettings Notifications { get; set; } = new();
}

public class Thresholds
{
    public double? MaxTemperature { get; set; } = 28;
    public double? MinTemperature { get; set; }
    public double? MaxHumidity { get; set; }
    public double? MaxPower { get; set; } = 2500;
}

public class NotificationSettings
{
    public bool Enabled { get; set; } = true;
}

/// <summary>Jedno merenje (Time Series ili fallback Sorted Set).</summary>
public class Measurement
{
    public string DeviceId { get; set; } = string.Empty;
    public MeasurementType Type { get; set; }
    public double Value { get; set; }
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
}

/// <summary>Poslednja poznata merenja uređaja (za dashboard).</summary>
public class LatestReadings
{
    public double? Temperature { get; set; }
    public double? Humidity { get; set; }
    public double? Power { get; set; }
    public DateTime? Timestamp { get; set; }
}

/// <summary>Događaj/upozorenje. Čuva se u Stream-u: stream:sensor-events</summary>
public class SensorEvent
{
    /// <summary>Redis Stream ID (npr. 1730000000000-0).</summary>
    public string Id { get; set; } = string.Empty;
    public string DeviceId { get; set; } = string.Empty;
    public AlertType Type { get; set; }
    public AlertSeverity Severity { get; set; } = AlertSeverity.Warning;
    public double? Value { get; set; }
    public double? Threshold { get; set; }
    public string Message { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;

    // Status obrade (čuva se odvojeno, npr. Hash alert:{id} ili Set alerts:acknowledged)
    public bool Acknowledged { get; set; }
    public DateTime? AcknowledgedAt { get; set; }
}

// ============================================================
// ANALITIKA
// ============================================================

/// <summary>Jedan red rang-liste (Sorted Set: ranking:energy:daily:{yyyy-MM-dd}).</summary>
public class EnergyRankingEntry
{
    public int Rank { get; set; }
    public string DeviceId { get; set; } = string.Empty;
    public string DeviceName { get; set; } = string.Empty;
    public double EnergyKWh { get; set; }
}

public class DailyEnergy
{
    public DateOnly Date { get; set; }
    public double TotalKWh { get; set; }
}

public class EnergyComparison
{
    public List<DailyEnergy> Days { get; set; } = new();
    public double AverageKWh { get; set; }
}

public class DashboardOverview
{
    public int TotalDevices { get; set; }
    public int OnlineDevices { get; set; }
    public int OfflineDevices { get; set; }
    public int WarningDevices { get; set; }
    public int UnacknowledgedAlerts { get; set; }
    public double? AverageTemperature { get; set; }
    public double? AverageHumidity { get; set; }
    public double TotalCurrentPowerW { get; set; }
}

// ============================================================
// DTO — ZAHTEVI (request)
// ============================================================

public class CreateDeviceRequest
{
    [Required, StringLength(100, MinimumLength = 1)]
    public string Name { get; set; } = string.Empty;

    [Required]
    public DeviceType Type { get; set; }
    public DeviceStatus Status { get; set; } = DeviceStatus.Online;

    [Required, StringLength(50)]
    public string Room { get; set; } = string.Empty;

    public Thresholds? Thresholds { get; set; }
    public bool NotificationsEnabled { get; set; } = true;
}

public class UpdateDeviceRequest
{
    [Required, StringLength(100, MinimumLength = 1)]
    public string Name { get; set; } = string.Empty;

    [Required]
    public DeviceType Type { get; set; }
    public DeviceStatus Status { get; set; }

    [Required, StringLength(50)]
    public string Room { get; set; } = string.Empty;

    public Thresholds? Thresholds { get; set; }
    public bool? NotificationsEnabled { get; set; }
}

public class AddMeasurementRequest
{
    [Required]
    public MeasurementType Type { get; set; }

    [Required]
    public double Value { get; set; }

    /// <summary>Ako nije prosleđeno, koristi se trenutno UTC vreme.</summary>
    public DateTime? Timestamp { get; set; }
}

public class MeasurementQuery
{
    public MeasurementType Type { get; set; } = MeasurementType.Temperature;
    public DateTime? From { get; set; }
    public DateTime? To { get; set; }

    /// <summary>Opciona agregacija (npr. 60 = prosek po minutu).</summary>
    public int? BucketSeconds { get; set; }
}

// ============================================================
// DTO — ODGOVORI (response)
// ============================================================

public class DeviceDto
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public DeviceType Type { get; set; }
    public string Room { get; set; } = string.Empty;
    public DeviceStatus Status { get; set; }
    public DateTime? LastSeen { get; set; }
    public LatestReadings? Latest { get; set; }
}

public class DeviceDetailsDto : DeviceDto
{
    public DeviceConfig Config { get; set; } = new();
    public DateTime CreatedAt { get; set; }
}

public class MeasurementPointDto
{
    public DateTime Timestamp { get; set; }
    public double Value { get; set; }
}

public class MeasurementSeriesDto
{
    public string DeviceId { get; set; } = string.Empty;
    public MeasurementType Type { get; set; }
    public string Unit { get; set; } = string.Empty;
    public List<MeasurementPointDto> Points { get; set; } = new();
}

public class AlertDto
{
    public string Id { get; set; } = string.Empty;
    public string DeviceId { get; set; } = string.Empty;
    public string DeviceName { get; set; } = string.Empty;
    public AlertType Type { get; set; }
    public AlertSeverity Severity { get; set; }
    public string Message { get; set; } = string.Empty;
    public double? Value { get; set; }
    public double? Threshold { get; set; }
    public DateTime Timestamp { get; set; }
    public bool Acknowledged { get; set; }
}

// ============================================================
// SIGNALR PORUKE (hub: /hubs/smarthome)
// ============================================================

/// <summary>Klijent: connection.on("DeviceStateChanged", ...)</summary>
public record DeviceStateChangedMessage(
    string DeviceId,
    DeviceStatus Status,
    DateTime? LastSeen);

/// <summary>Klijent: connection.on("MeasurementReceived", ...)</summary>
public record MeasurementReceivedMessage(
    string DeviceId,
    MeasurementType Type,
    double Value,
    DateTime Timestamp);

/// <summary>Klijent: connection.on("AlertRaised", ...)</summary>
public record AlertRaisedMessage(AlertDto Alert);

/// <summary>Klijent: connection.on("AlertAcknowledged", ...)</summary>
public record AlertAcknowledgedMessage(string AlertId);

// ============================================================
// KONFIGURACIJA I REDIS KLJUČEVI
// ============================================================

public class RedisOptions
{
    public const string SectionName = "Redis";

    /// <summary>Čitati iz environment varijable, ne iz Git-a.</summary>
    public string ConnectionString { get; set; } = "localhost:6379";

    /// <summary>Da li Redis podržava TimeSeries i JSON module.</summary>
    public bool UseTimeSeries { get; set; } = true;
    public bool UseRedisJson { get; set; } = true;
}

public class SimulatorOptions
{
    public const string SectionName = "Simulator";
    public int IntervalSeconds { get; set; } = 5;
}

public class DeviceMonitorOptions
{
    public const string SectionName = "DeviceMonitor";
    public int OfflineTimeoutSeconds { get; set; } = 30;
    public int CheckIntervalSeconds { get; set; } = 10;
}

public static class RedisKeys
{
    public const string DeviceIds = "devices:ids";                  // Set svih ID-jeva
    public const string DeviceIdCounter = "devices:next-id";        // String (INCR)
    public const string SensorEventsStream = "stream:sensor-events";
    public const string AlertsConsumerGroup = "alerts-group";

    public static string Device(string id) => $"device:{id}";
    public static string DevicesByType(DeviceType type) => $"devices:type:{type}";
    public static string DevicesByStatus(DeviceStatus status) => $"devices:status:{status}";
    public static string State(string id) => $"device:{id}:state";
    public static string LastSeen(string id) => $"device:{id}:last_seen";
    public static string Config(string id) => $"device:{id}:config";


    public static string Measurements(string id, MeasurementType type) =>
        $"measurements:device:{id}:{type.ToString().ToLowerInvariant()}";

    public static string EnergyRankingDaily(DateOnly date) =>
        $"ranking:energy:daily:{date:yyyy-MM-dd}";

    public static string Alert(string id) => $"alert:{id}";          // Hash sa statusom obrade
    public static string ProcessedEvent(string id) => $"processed:{id}"; // idempotentnost
}