using DB_Core.Models.Models;
using DB_Core.Models.Enums;
using DB_Core.Models.DTOs;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace DB_Core.Models.Interfaces.Services
{
    /// <summary>
    /// 设备管理服务接口
    /// </summary>
    public interface IDeviceService
    {
        /// <summary>
        /// 获取所有设备
        /// </summary>
        /// <returns>设备列表</returns>
        Task<IEnumerable<DeviceModels>> GetAllDevicesAsync();
        
        /// <summary>
        /// 根据ID获取设备
        /// </summary>
        /// <param name="id">设备ID</param>
        /// <returns>设备信息</returns>
        Task<DeviceModels> GetDeviceByIdAsync(int id);
        
        /// <summary>
        /// 创建设备
        /// </summary>
        /// <param name="device">设备信息</param>
        /// <returns>创建的设备ID</returns>
        Task<int> CreateDeviceAsync(DeviceModels device);
        
        /// <summary>
        /// 更新设备
        /// </summary>
        /// <param name="device">设备信息</param>
        /// <returns>更新结果</returns>
        Task<bool> UpdateDeviceAsync(DeviceModels device);
        
        /// <summary>
        /// 删除设备
        /// </summary>
        /// <param name="id">设备ID</param>
        /// <returns>删除结果</returns>
        Task<bool> DeleteDeviceAsync(int id);
        
        /// <summary>
        /// 获取设备的数据点
        /// </summary>
        /// <param name="deviceId">设备ID</param>
        /// <returns>数据点列表</returns>
        Task<IEnumerable<DataPoint>> GetDeviceDataPointsAsync(int deviceId);
        
        /// <summary>
        /// 根据ID获取数据点
        /// </summary>
        /// <param name="id">数据点ID</param>
        /// <returns>数据点信息</returns>
        Task<DataPoint> GetDataPointByIdAsync(int id);
        
        /// <summary>
        /// 创建数据点
        /// </summary>
        /// <param name="dataPoint">数据点信息</param>
        /// <returns>创建的数据点ID</returns>
        Task<int> CreateDataPointAsync(DataPoint dataPoint);
        
        /// <summary>
        /// 更新数据点
        /// </summary>
        /// <param name="dataPoint">数据点信息</param>
        /// <returns>更新结果</returns>
        Task<bool> UpdateDataPointAsync(DataPoint dataPoint);
        
        /// <summary>
        /// 删除数据点
        /// </summary>
        /// <param name="id">数据点ID</param>
        /// <returns>删除结果</returns>
        Task<bool> DeleteDataPointAsync(int id);
        
        /// <summary>
        /// 验证数据点地址格式
        /// </summary>
        /// <param name="protocolType">协议类型</param>
        /// <param name="address">地址</param>
        /// <param name="dataType">数据类型</param>
        /// <returns>验证结果</returns>
        ValidationResult ValidateDataPointAddress(string protocolType, string address, DataType dataType);
        
        /// <summary>
        /// 获取协议支持的数据类型
        /// </summary>
        /// <param name="protocolType">协议类型</param>
        /// <returns>支持的数据类型列表</returns>
        IEnumerable<DataType> GetSupportedDataTypes(string protocolType);
    }
}