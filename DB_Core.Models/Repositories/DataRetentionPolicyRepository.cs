using DB_Core.Interfaces;
using DB_Core.Models.Interfaces.Repositories;
using DB_Core.Models.Models;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace DB_Core.Models.Repositories
{
    /// <summary>
    /// 数据保存策略仓储实现
    /// </summary>
    public class DataRetentionPolicyRepository : BaseRepository<DataRetentionPolicy, int>, IDataRetentionPolicyRepository
    {
        public DataRetentionPolicyRepository(IGenericRepository<DataRetentionPolicy, int> genericRepository)
            : base(genericRepository)
        {
        }

        #region IDataRetentionPolicyRepository Implementation

        public async Task<DataRetentionPolicy> GetByDeviceIdAsync(int deviceId)
        {
            return await FirstOrDefaultAsync(drp => drp.DeviceId == deviceId);
        }

        public async Task<IEnumerable<DataRetentionPolicy>> GetPoliciesByDeviceIdAsync(int deviceId)
        {
            return await FindAsync(drp => drp.DeviceId == deviceId);
        }

        public async Task<IEnumerable<DataRetentionPolicy>> GetEnabledPoliciesAsync()
        {
            return await FindAsync(drp => drp.IsEnabled);
        }

        public async Task<bool> DeleteByDeviceIdAsync(int deviceId)
        {
            var policy = await GetByDeviceIdAsync(deviceId);
            if (policy == null)
                return false;

            return await DeleteAsync(policy.Id);
        }

        public async Task<bool> ExistsByDeviceIdAsync(int deviceId)
        {
            var policy = await GetByDeviceIdAsync(deviceId);
            return policy != null;
        }

        public async Task<IEnumerable<DataRetentionPolicy>> GetPoliciesForCleanupAsync()
        {
            // 获取启用的且保存天数不为-1（永久保存）的策略
            return await FindAsync(drp => drp.IsEnabled && drp.RetentionDays != -1);
        }

        #endregion
    }
}