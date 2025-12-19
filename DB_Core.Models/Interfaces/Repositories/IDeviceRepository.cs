using DB_Core.Interfaces;
using DB_Core.Models.Enums;
using DB_Core.Models.Models;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace DB_Core.Models.Interfaces.Repositories
{
    /// <summary>
    /// 设备仓储接口
    /// </summary>
    public interface IDeviceRepository : IGenericRepository<DeviceModels, int>
    {
        /// <summary>
        /// 根据协议类型获取设备列表
        /// </summary>
        /// <param name="protocolType">协议类型</param>
        /// <returns>设备列表</returns>
        Task<IEnumerable<DeviceModels>> GetDevicesByProtocolAsync(string protocolType);
        
        /// <summary>
        /// 根据设备状态获取设备列表
        /// </summary>
        /// <param name="status">设备状态</param>
        /// <returns>设备列表</returns>
        Task<IEnumerable<DeviceModels>> GetDevicesByStatusAsync(DeviceStatus status);
        
        /// <summary>
        /// 根据设备名称模糊查询设备
        /// </summary>
        /// <param name="name">设备名称关键字</param>
        /// <returns>设备列表</returns>
        Task<IEnumerable<DeviceModels>> GetDevicesByNameAsync(string name);
        
        /// <summary>
        /// 检查设备是否存在（根据序列号）
        /// </summary>
        /// <param name="serialNumber">序列号</param>
        /// <returns>是否存在</returns>
        Task<bool> ExistsBySerialNumberAsync(string serialNumber);
        
        /// <summary>
        /// 获取在线设备数量
        /// </summary>
        /// <returns>在线设备数量</returns>
        Task<int> GetOnlineDeviceCountAsync();
    }
}