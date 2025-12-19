using DB_Core.Interfaces;
using DB_Core.Models.Models;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace DB_Core.Models.Interfaces.Repositories
{
    /// <summary>
    /// 数据保存策略仓储接口
    /// </summary>
    public interface IDataRetentionPolicyRepository : IGenericRepository<DataRetentionPolicy, int>
    {
        /// <summary>
        /// 根据设备ID获取数据保存策略
        /// </summary>
        /// <param name="deviceId">设备ID</param>
        /// <returns>数据保存策略</returns>
        Task<DataRetentionPolicy> GetByDeviceIdAsync(int deviceId);
        
        /// <summary>
        /// 根据设备ID获取所有数据保存策略
        /// </summary>
        /// <param name="deviceId">设备ID</param>
        /// <returns>数据保存策略列表</returns>
        Task<IEnumerable<DataRetentionPolicy>> GetPoliciesByDeviceIdAsync(int deviceId);
        
        /// <summary>
        /// 获取所有启用的数据保存策略
        /// </summary>
        /// <returns>启用的数据保存策略列表</returns>
        Task<IEnumerable<DataRetentionPolicy>> GetEnabledPoliciesAsync();
        
        /// <summary>
        /// 根据设备ID删除数据保存策略
        /// </summary>
        /// <param name="deviceId">设备ID</param>
        /// <returns>是否删除成功</returns>
        Task<bool> DeleteByDeviceIdAsync(int deviceId);
        
        /// <summary>
        /// 检查设备是否已有数据保存策略
        /// </summary>
        /// <param name="deviceId">设备ID</param>
        /// <returns>是否存在</returns>
        Task<bool> ExistsByDeviceIdAsync(int deviceId);
        
        /// <summary>
        /// 获取需要清理数据的策略列表
        /// </summary>
        /// <returns>需要清理数据的策略列表</returns>
        Task<IEnumerable<DataRetentionPolicy>> GetPoliciesForCleanupAsync();
    }
}