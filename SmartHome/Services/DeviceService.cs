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
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true
    };

    #region CRUD

    public async Task<DeviceDto> CreateAsync(CreateDeviceRequest dto)
    {
        var idAsync = await _db.StringIncrementAsync(RedisKeys.DeviceIdCounter);
        var id = idAsync.ToString();

        var type = dto.Type.ToString();
        var status = dto.Status.ToString();

        await _db.HashSetAsync(RedisKeys.Device(id), [
            new("name", dto.Name),
            new("type", type),
            new("status", status),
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

        await _db.StringSetAsync(
            RedisKeys.Config(id),
            JsonSerializer.Serialize(
                config,
                JsonOptions
            )
        );

        await _db.SetAddAsync(RedisKeys.DeviceIds, id);

        await _indexService.AddDeviceAsync(id, dto.Type, dto.Status);

        return new DeviceDto
        {
            Id = id,
            Name = dto.Name,
            Type = dto.Type,
            Status = dto.Status,
            Room = dto.Room
        };
    }

    public async Task<DeviceDto> ReadAsync(string id)
    {
        HashEntry[] entries = await _db.HashGetAllAsync(RedisKeys.Device(id));

        if (entries.Length == 0)
            throw new KeyNotFoundException($"Device with ID {id} not found.");

        var configJson = await _db.StringGetAsync(RedisKeys.Config(id));

        var config = string.IsNullOrEmpty(configJson)
        ? new DeviceConfig()
        : JsonSerializer.Deserialize<DeviceConfig>(
            configJson.ToString(), JsonOptions
        ) ?? new DeviceConfig();

        return new DeviceDetailsDto
        {
            Id = id,
            Name = entries.FirstOrDefault(e => e.Name == "name").Value!,
            Type = Enum.Parse<DeviceType>(
                entries.FirstOrDefault(e => e.Name == "type").Value.ToString()
            ),
            Status = Enum.Parse<DeviceStatus>(
                entries.FirstOrDefault(e => e.Name == "status").Value.ToString()
            ),
            Room = entries.FirstOrDefault(e => e.Name == "room").Value!,

            Config = config
        };
    }

    public async Task<IList<DeviceDto>> ReadAllAsync(int skip, int take)
    {
        var idsAsync = await _db.SetMembersAsync(RedisKeys.DeviceIds);
        var ids = idsAsync.Select(id => id.ToString()).Skip(skip).Take(take);

        var devices = new List<DeviceDto>();

        foreach (var id in ids)
        {
            var entries = await _db.HashGetAllAsync(RedisKeys.Device(id));

            if (entries.Length == 0)
                continue;

            devices.Add(new DeviceDto
            {
                Id = id,
                Name = entries.FirstOrDefault(e => e.Name == "name").Value.ToString(),
                Type = Enum.Parse<DeviceType>(
                    entries.FirstOrDefault(e => e.Name == "type").Value.ToString()
                ),
                Status = Enum.Parse<DeviceStatus>(
                    entries.FirstOrDefault(e => e.Name == "status").Value.ToString()
                ),
                Room = entries.FirstOrDefault(e => e.Name == "room").Value.ToString()
            });
        }

        return devices;
    }

    public async Task<DeviceDto> UpdateAsync(string id, UpdateDeviceRequest dto)
    {
        HashEntry[] entries = await _db.HashGetAllAsync(RedisKeys.Device(id));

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
            new ("status", dto.Status.ToString()),
            new ("room", dto.Room),
        };

        await _db.HashSetAsync(
            RedisKeys.Device(id),
            newEntries
        );

        var configJson = await _db.StringGetAsync(RedisKeys.Config(id));

        var config = string.IsNullOrEmpty(configJson)
        ? new DeviceConfig()
        : JsonSerializer.Deserialize<DeviceConfig>(
            configJson.ToString(), JsonOptions
        ) ?? new DeviceConfig();

        if (dto.Thresholds != null)
            config.Thresholds = dto.Thresholds;

        if (dto.NotificationsEnabled.HasValue)
            config.Notifications.Enabled = dto.NotificationsEnabled.Value;

        await _db.StringSetAsync(
            RedisKeys.Config(id),
            JsonSerializer.Serialize(
                config,
                JsonOptions
            )
        );

        await _indexService.UpdateTypeAsync(id, oldType, dto.Type);

        await _indexService.UpdateStatusAsync(id, oldStatus, dto.Status);

        return new DeviceDetailsDto
        {
            Id = id,
            Name = dto.Name,
            Type = dto.Type,
            Status = dto.Status,
            Room = dto.Room,
            Config = config
        };
    }

    public async Task<bool> DeleteAsync(string id)
    {
        if (!await _db.KeyExistsAsync(RedisKeys.Device(id)))
            return false;

        await _db.KeyDeleteAsync([
            RedisKeys.Device(id),
        RedisKeys.Config(id),
        RedisKeys.State(id),
        RedisKeys.LastSeen(id)
        ]);

        await _db.SetRemoveAsync(RedisKeys.DeviceIds, id);

        await _indexService.RemoveDeviceAsync(id);

        return true;
    }

    #endregion

    public async Task<IList<string>> ReadTypeAllAsync(DeviceType type)
    {
        return await _indexService.GetByTypeAsync(type);
    }

    public async Task<IList<string>> ReadStatusAllAsync(DeviceStatus status)
    {
        return await _indexService.GetByStatusAsync(status);
    }

    public async Task<IList<string>> ReadFilterAllAsync(DeviceType type, DeviceStatus status)
    {
        return await _indexService.GetByFiltersAsync(type, status);
    }

    public async Task<DeviceConfig> ReadConfigAsync(string id)
    {
        var data = await _db.StringGetAsync(RedisKeys.Config(id));

        if (data.IsNullOrEmpty)
            throw new KeyNotFoundException($"Config uredjaja '{id}' ne postoji u Redisu.");

        var result = JsonSerializer.Deserialize<DeviceConfig>(
            data.ToString(),
            JsonOptions
        );

        if (result == null)
            return new DeviceConfig();

        return result;
    }
}