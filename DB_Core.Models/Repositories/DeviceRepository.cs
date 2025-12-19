using DB_Core.Interfaces;
using DB_Core.Models.Enums;
using DB_Core.Models.Interfaces.Repositories;
using DB_Core.Models.Models;
using System;
using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;

namespace DB_Core.Models.Repositories
{
    /// <summary>
    /// 设备仓储实现
    /// </summary>
    public class DeviceRepository : BaseRepository<DeviceModels, int>, IDeviceRepository
    {
        public DeviceRepository(IGenericRepository<DeviceModels, int> genericRepository)
            : base(genericRepository)
        {
        }

        /// <summary>
        /// 创建设备的兼容性方法
        /// </summary>
        /// <param name="entity">设备实体</param>
        /// <returns>创建的设备ID</returns>
        public Task<int> CreateAsync(DeviceModels entity)
        {
            return AddAsync(entity);
        }

        #region IDeviceRepository Implementation

        public async Task<IEnumerable<DeviceModels>> GetDevicesByProtocolAsync(string protocolType)
        {
            return await FindAsync(d => d.ProtocolType == protocolType);
        }

        public async Task<IEnumerable<DeviceModels>> GetDevicesByStatusAsync(DeviceStatus status)
        {
            return await FindAsync(d => d.Status == status);
        }

        public async Task<IEnumerable<DeviceModels>> GetDevicesByNameAsync(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
                return new List<DeviceModels>();

            return await FindAsync(d => d.Name.Contains(name));
        }

        public async Task<bool> ExistsBySerialNumberAsync(string serialNumber)
        {
            if (string.IsNullOrWhiteSpace(serialNumber))
                return false;

            var device = await FirstOrDefaultAsync(d => d.SerialNumber == serialNumber);
            return device != null;
        }

        public async Task<int> GetOnlineDeviceCountAsync()
        {
            return await CountAsync(d => d.Status == DeviceStatus.Online);
        }

        #endregion
    }
}