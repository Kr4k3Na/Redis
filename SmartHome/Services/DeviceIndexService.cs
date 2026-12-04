using System.Data.Common;
using SmartHome.Models;
using StackExchange.Redis;

namespace SmartHome.Services
{
    public class DeviceIndexService
    {
        private readonly IDatabase _db;
        public DeviceIndexService(IDatabase db) => _db = db;

        public void AddDevice(string id, DeviceType type, DeviceStatus status)
        {
            _db.SetAdd(RedisKeys.DevicesByType(type), id);
            _db.SetAdd(RedisKeys.DevicesByStatus(status), id);
        }

        public void RemoveDevice(string id)
        {
            foreach (DeviceType type in Enum.GetValues<DeviceType>())
            {
                _db.SetRemove(RedisKeys.DevicesByType(type), id);
            }
            foreach (DeviceStatus status in Enum.GetValues<DeviceStatus>())
            {
                _db.SetRemove(RedisKeys.DevicesByStatus(status), id);
            }
        }

        public void UpdateType(string id, DeviceType oldType, DeviceType newType)
        {
            if (oldType == newType)
                return;
            foreach (DeviceType type in Enum.GetValues<DeviceType>())
            {
                _db.SetRemove(RedisKeys.DevicesByType(type), id);
            }
            foreach (DeviceType type in Enum.GetValues<DeviceType>())
            {
                _db.SetAdd(RedisKeys.DevicesByType(type), id);
            }
        }

        public void UpdateStatus(string id, DeviceStatus oldStatus, DeviceStatus newStatus)
        {
            if (oldStatus == newStatus)
                return;
            foreach (DeviceStatus status in Enum.GetValues<DeviceStatus>())
            {
                _db.SetRemove(RedisKeys.DevicesByStatus(status), id);
            }
            foreach (DeviceStatus status in Enum.GetValues<DeviceStatus>())
            {
                _db.SetAdd(RedisKeys.DevicesByStatus(status), id);
            }
        }

        public List<string> GetByType(DeviceType type)
        {
            return _db.SetMembers(RedisKeys.DevicesByType(type)).Select(x => x.ToString()).ToList();
        }

        public List<string> GetByStatus(DeviceStatus status)
        {
            return _db.SetMembers(RedisKeys.DevicesByStatus(status)).Select(x => x.ToString()).ToList();
        }

        public List<string> GetByFilters(DeviceType? type, DeviceStatus? status)
        {
            if (type == null && status == null)
                return _db.SetMembers(RedisKeys.DeviceIds)
                .Select(x => x.ToString())
                .ToList();
            else if (type != null && status == null)
                return _db.SetMembers(RedisKeys.DevicesByType(type.Value))
                .Select(x => x.ToString())
                .ToList();
            else if (type == null && status != null)
                return _db.SetMembers(RedisKeys.DevicesByStatus(status.Value))
                .Select(x => x.ToString())
                .ToList();
            else
                return _db.SetCombine(
                    SetOperation.Intersect,
                    RedisKeys.DevicesByType(type!.Value),
                    RedisKeys.DevicesByStatus(status!.Value)
                    )
                    .Select(x => x.ToString())
                    .ToList();
        }
    }
}