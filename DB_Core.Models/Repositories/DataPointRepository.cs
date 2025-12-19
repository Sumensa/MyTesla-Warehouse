using DB_Core.Interfaces;
using DB_Core.Models.Enums;
using DB_Core.Models.Interfaces.Repositories;
using DB_Core.Models.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace DB_Core.Models.Repositories
{
    /// <summary>
    /// 数据点仓储实现
    /// </summary>
    public class DataPointRepository : BaseRepository<DataPoint, int>, IDataPointRepository
    {
        public DataPointRepository(IGenericRepository<DataPoint, int> genericRepository)
            : base(genericRepository)
        {
        }

        #region IDataPointRepository Implementation

        public async Task<IEnumerable<DataPoint>> GetDataPointsByDeviceIdAsync(int deviceId)
        {
            return await FindAsync(dp => dp.DeviceId == deviceId);
        }

        public async Task<IEnumerable<DataPoint>> GetDataPointsByDeviceAndAccessTypeAsync(int deviceId, AccessType accessType)
        {
            return await FindAsync(dp => dp.DeviceId == deviceId && dp.AccessType == accessType);
        }

        public async Task<IEnumerable<DataPoint>> GetDataPointsByDeviceAndDataTypeAsync(int deviceId, DataType dataType)
        {
            return await FindAsync(dp => dp.DeviceId == deviceId && dp.DataType == dataType);
        }

        public async Task<bool> IsAddressUniqueInDeviceAsync(int deviceId, int address, int? excludeId = null)
        {


            var existingDataPoint = excludeId.HasValue
                ? await FirstOrDefaultAsync(dp => dp.DeviceId == deviceId && dp.Address == address && dp.Id != excludeId.Value)
                : await FirstOrDefaultAsync(dp => dp.DeviceId == deviceId && dp.Address == address);

            return existingDataPoint == null;
        }

        public async Task<int> DeleteByDeviceIdAsync(int deviceId)
        {
            var dataPoints = await GetDataPointsByDeviceIdAsync(deviceId);
            var ids = dataPoints.Select(dp => dp.Id);
            return await DeleteRangeAsync(ids);
        }

        #endregion
    }
}