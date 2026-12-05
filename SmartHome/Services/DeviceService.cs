using System.Text.Json;
using SmartHome.Models;
using StackExchange.Redis;

namespace SmartHome.Services;

public class DeviceService
{
    private readonly IDatabase _db;
    private readonly DeviceIndexService _indexService;
    public DeviceService(
        IDatabase db,
        DeviceIndexService indexService
        )
    {
        _db = db;
        _indexService = indexService;
    }

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    #region CRUD

    public DeviceDto Create(CreateDeviceRequest dto)
    {
        var id = _db.StringIncrement(RedisKeys.DeviceIdCounter).ToString();

        var type = dto.Type.ToString();

        _db.HashSet(RedisKeys.Device(id), [
            new("name", dto.Name),
            new("type", type),
            new("room", dto.Room),
        ]);

        var config = new DeviceConfig
        {
            Thresholds = dto.Thresholds ?? new Thresholds(),
            Notifications = new NotificationSettings
            {
                Enabled = dto.NotificationsEnabled
            }
        };

        _db.StringSet(
            RedisKeys.Config(id),
            JsonSerializer.Serialize(config)
        );

        _db.SetAdd(RedisKeys.DeviceIds, id);

        _indexService.AddDevice(id, dto.Type, dto.Status);

        return new DeviceDto
        {
            Id = id,
            Name = dto.Name,
            Type = dto.Type,
            Status = dto.Status,
            Room = dto.Room
        };
    }

    public DeviceDto Read(string id)
    {
        HashEntry[] entries = _db.HashGetAll(RedisKeys.Device(id));

        if (entries.Length == 0)
            throw new KeyNotFoundException($"Device with ID {id} not found.");

        var json = _db.StringGet(RedisKeys.Config(id));

        var config = JsonSerializer.Deserialize<DeviceConfig>(
            json.ToString(),
            JsonOptions
        ) ?? new DeviceConfig();

        return new DeviceDetailsDto
        {
            Id = id,
            Name = entries.FirstOrDefault(e => e.Name == "name").Value!,
            Type = Enum.Parse<DeviceType>(
                entries.FirstOrDefault(e => e.Name == "type").Value.ToString()
            ),
            Room = entries.FirstOrDefault(e => e.Name == "room").Value!,

            Config = config
        };
    }

    public IList<DeviceDto> ReadAll(int skip, int take)
    {
        var ids = _db.SetMembers(RedisKeys.DeviceIds)
        .Select(id => id.ToString())
        .Skip(skip)
        .Take(take);

        var devices = new List<DeviceDto>();

        foreach (var id in ids)
        {
            var entries = _db.HashGetAll(RedisKeys.Device(id));

            if (entries.Length == 0)
                continue;

            devices.Add(new DeviceDto
            {
                Id = id,
                Name = entries.FirstOrDefault(e => e.Name == "name").Value.ToString(),
                Type = Enum.Parse<DeviceType>(
                    entries.FirstOrDefault(e => e.Name == "type").Value.ToString()
                ),
                Room = entries.FirstOrDefault(e => e.Name == "room").Value.ToString()
            });
        }

        return devices;
    }

    public async Task<DeviceDto> Update(string id, UpdateDeviceRequest dto)
    {
        HashEntry[] entries = _db.HashGetAll(RedisKeys.Device(id));

        if (entries.Length == 0)
            throw new KeyNotFoundException($"Device with ID {id} not found.");

        var oldType = Enum.Parse<DeviceType>(
            entries.FirstOrDefault(e => e.Name == "type").Value.ToString()
        );

        var oldStatus = Enum.Parse<DeviceStatus>(
            entries.FirstOrDefault(e => e.Name == "status").Value.ToString()
        );

        var newEntries = new HashEntry[]
        {
            new ("name", dto.Name),
            new ("type", dto.Type.ToString()),
            new ("room", dto.Room),
        };

        await _db.HashSetAsync(
            RedisKeys.Device(id),
            newEntries
        );

        var configJson = _db.StringGet(RedisKeys.Config(id));

        var config = string.IsNullOrEmpty(configJson)
        ? new DeviceConfig()
        : JsonSerializer.Deserialize<DeviceConfig>(
            configJson.ToString(), JsonOptions
        ) ?? new DeviceConfig();

        if (dto.Thresholds != null)
            config.Thresholds = dto.Thresholds;

        if (dto.NotificationsEnabled.HasValue)
            config.Notifications.Enabled = dto.NotificationsEnabled.Value;

        _db.StringSet(
            RedisKeys.Config(id),
            JsonSerializer.Serialize(config)
        );

        _indexService.UpdateType(id, oldType, dto.Type);

        _indexService.UpdateStatus(id, oldStatus, dto.Status);

        return new DeviceDetailsDto
        {
            Id = id,
            Name = dto.Name,
            Type = dto.Type,
            Room = dto.Room,
            Config = config
        };
    }

    public bool Delete(string id)
    {
        if (!_db.KeyExists(RedisKeys.Device(id)))
            return false;

        _db.KeyDelete([
            RedisKeys.Device(id),
        RedisKeys.Config(id),
        RedisKeys.State(id),
        RedisKeys.LastSeen(id)
        ]);

        _db.SetRemove(RedisKeys.DeviceIds, id);

        _indexService.RemoveDevice(id);

        return true;
    }

    #endregion

    public IList<string> ReadTypeAll(DeviceType type)
    {
        return _indexService.GetByType(type);
    }

    public IList<string> ReadStatusAll(DeviceStatus status)
    {
        return _indexService.GetByStatus(status);
    }

    public IList<string> ReadFilterAll(DeviceType type, DeviceStatus status)
    {
        return _indexService.GetByFilters(type, status);
    }

    public DeviceConfig ReadConfig(string id)
    {
        var data = _db.StringGet(RedisKeys.Config(id));
        
        if(data.IsNullOrEmpty)
            throw new KeyNotFoundException($"Config uredjaja '{id}' ne postoji u Redisu.");

        var result = JsonSerializer.Deserialize<DeviceConfig>(data.ToString());

        if(result == null)
            return new DeviceConfig();

        return result;
    }
}