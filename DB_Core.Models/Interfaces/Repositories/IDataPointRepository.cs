using DB_Core.Interfaces;
using DB_Core.Models.Enums;
using DB_Core.Models.Models;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace DB_Core.Models.Interfaces.Repositories
{
    /// <summary>
    /// 数据点仓储接口
    /// </summary>
    public interface IDataPointRepository : IGenericRepository<DataPoint, int>
    {
        /// <summary>
        /// 根据设备ID获取数据点列表
        /// </summary>
        /// <param name="deviceId">设备ID</param>
        /// <returns>数据点列表</returns>
        Task<IEnumerable<DataPoint>> GetDataPointsByDeviceIdAsync(int deviceId);
        
        /// <summary>
        /// 根据设备ID和访问类型获取数据点列表
        /// </summary>
        /// <param name="deviceId">设备ID</param>
        /// <param name="accessType">访问类型</param>
        /// <returns>数据点列表</returns>
        Task<IEnumerable<DataPoint>> GetDataPointsByDeviceAndAccessTypeAsync(int deviceId, AccessType accessType);
        
        /// <summary>
        /// 根据设备ID和数据类型获取数据点列表
        /// </summary>
        /// <param name="deviceId">设备ID</param>
        /// <param name="dataType">数据类型</param>
        /// <returns>数据点列表</returns>
        Task<IEnumerable<DataPoint>> GetDataPointsByDeviceAndDataTypeAsync(int deviceId, DataType dataType);
        
        /// <summary>
        /// 检查数据点地址是否在设备中唯一
        /// </summary>
        /// <param name="deviceId">设备ID</param>
        /// <param name="address">地址</param>
        /// <param name="excludeId">排除的数据点ID（用于更新时检查）</param>
        /// <returns>是否唯一</returns>
        Task<bool> IsAddressUniqueInDeviceAsync(int deviceId, int address, int? excludeId = null);
        
        /// <summary>
        /// 根据设备ID删除所有数据点
        /// </summary>
        /// <param name="deviceId">设备ID</param>
        /// <returns>删除的数据点数量</returns>
        Task<int> DeleteByDeviceIdAsync(int deviceId);
    }
}