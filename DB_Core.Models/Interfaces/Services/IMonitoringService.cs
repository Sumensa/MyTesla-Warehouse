using DB_Core.Models.DTOs;
using DB_Core.Models.Events;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace DB_Core.Models.Interfaces.Services
{
    /// <summary>
    /// 监控服务接口
    /// </summary>
    public interface IMonitoringService
    {
        /// <summary>
        /// 开始监控设备
        /// </summary>
        /// <param name="deviceId">设备ID</param>
        /// <returns>启动结果</returns>
        Task<bool> StartMonitoringAsync(int deviceId);
        
        /// <summary>
        /// 停止监控设备
        /// </summary>
        /// <param name="deviceId">设备ID</param>
        /// <returns>停止结果</returns>
        Task<bool> StopMonitoringAsync(int deviceId);
        
        /// <summary>
        /// 检查是否正在监控设备
        /// </summary>
        /// <param name="deviceId">设备ID</param>
        /// <returns>监控状态</returns>
        Task<bool> IsMonitoringAsync(int deviceId);
        
        /// <summary>
        /// 获取设备实时数据
        /// </summary>
        /// <param name="deviceId">设备ID</param>
        /// <returns>实时数据字典</returns>
        Task<Dictionary<string, object>> GetRealTimeDataAsync(int deviceId);
        
        /// <summary>
        /// 写入数据到设备
        /// </summary>
        /// <param name="deviceId">设备ID</param>
        /// <param name="address">地址</param>
        /// <param name="value">数据值</param>
        /// <returns>写入结果</returns>
        Task<bool> WriteDataAsync(int deviceId, int address, object value);
        
        /// <summary>
        /// 刷新设备实时数据缓存
        /// </summary>
        /// <param name="deviceId">设备ID</param>
        /// <returns>刷新结果</returns>
        Task<bool> RefreshRealTimeDataCacheAsync(int deviceId);
        
        /// <summary>
        /// 设备数据变化事件
        /// </summary>
        event EventHandler<DeviceDataChangedEventArgs> DeviceDataChanged;
        
        /// <summary>
        /// 设备状态变化事件
        /// </summary>
        event EventHandler<DeviceStatusChangedEventArgs> DeviceStatusChanged;
    }
}