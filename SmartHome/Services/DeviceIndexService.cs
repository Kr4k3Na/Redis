using SmartHome.Models;
using StackExchange.Redis;

namespace SmartHome.Services
{
    public class DeviceIndexService
    {
        private readonly IDatabase _db;
        public DeviceIndexService(IDatabase db) => _db = db;

        public async Task AddDeviceAsync(string id, DeviceType type, DeviceStatus status)
        {
            await _db.SetAddAsync(RedisKeys.DevicesByType(type), id);
            await _db.SetAddAsync(RedisKeys.DevicesByStatus(status), id);
        }

        public async Task RemoveDeviceAsync(string id)
        {
            foreach (DeviceType type in Enum.GetValues<DeviceType>())
                await _db.SetRemoveAsync(RedisKeys.DevicesByType(type), id);

            foreach (DeviceStatus status in Enum.GetValues<DeviceStatus>())
                await _db.SetRemoveAsync(RedisKeys.DevicesByStatus(status), id);
        }

        public async Task UpdateTypeAsync(string id, DeviceType oldType, DeviceType newType)
        {
            if (oldType == newType)
                return;

            await _db.SetRemoveAsync(RedisKeys.DevicesByType(oldType), id);
            await _db.SetAddAsync(RedisKeys.DevicesByType(newType), id);
        }

        public async Task UpdateStatusAsync(string id, DeviceStatus oldStatus, DeviceStatus newStatus)
        {
            if (oldStatus == newStatus)
                return;

            await _db.SetRemoveAsync(RedisKeys.DevicesByStatus(oldStatus), id);
            await _db.SetAddAsync(RedisKeys.DevicesByStatus(newStatus), id);
        }

        public async Task<List<string>> GetByTypeAsync(DeviceType type)
        {
            var devices = await _db.SetMembersAsync(RedisKeys.DevicesByType(type));
            return devices.Select(x => x.ToString()).ToList();
        }

        public async Task<List<string>> GetByStatusAsync(DeviceStatus status)
        {
            var devices = await _db.SetMembersAsync(RedisKeys.DevicesByStatus(status));
            return devices.Select(x => x.ToString()).ToList();
        }

        public async Task<List<string>> GetByFiltersAsync(DeviceType? type, DeviceStatus? status)
        {
            if (type == null && status == null)
            {
                var devices = await _db.SetMembersAsync(RedisKeys.DeviceIds);
                return devices.Select(x => x.ToString()).ToList();
            }
            else if (type != null && status == null)
            {
                var devices = await _db.SetMembersAsync(RedisKeys.DevicesByType(type.Value));
                return devices.Select(x => x.ToString()).ToList();
            }
            else if (type == null && status != null)
            {
                var devices = await _db.SetMembersAsync(RedisKeys.DevicesByStatus(status.Value));
                return devices.Select(x => x.ToString()).ToList();
            }
            else
            {
                var devices = await _db.SetCombineAsync(
                    SetOperation.Intersect,
                    RedisKeys.DevicesByType(type!.Value),
                    RedisKeys.DevicesByStatus(status!.Value)
                );
                return devices.Select(x => x.ToString()).ToList();
            }
        }
    }
}