using DB_Core.Models.Enums;
using System;
using System.Threading.Tasks;

namespace DB_Core.Models.Interfaces.Services
{
    /// <summary>
    /// 通讯服务接口 - 为业务层提供通讯功能的抽象
    /// </summary>
    public interface ICommunicationService
    {
        /// <summary>
        /// 创建设备连接
        /// </summary>
        /// <param name="deviceId">设备ID</param>
        /// <param name="protocolType">协议类型</param>
        /// <param name="connectionConfig">连接配置</param>
        /// <returns>连接结果</returns>
        Task<bool> CreateDeviceConnectionAsync(int deviceId, string protocolType, string connectionConfig);
        
        /// <summary>
        /// 断开设备连接
        /// </summary>
        /// <param name="deviceId">设备ID</param>
        /// <returns>断开结果</returns>
        Task<bool> DisconnectDeviceAsync(int deviceId);
        
        /// <summary>
        /// 读取设备数据
        /// </summary>
        /// <param name="deviceId">设备ID</param>
        /// <param name="address">地址</param>
        /// <param name="dataType">数据类型</param>
        /// <returns>读取结果</returns>
        Task<CommunicationResult> ReadDataAsync(int deviceId, int address, DataType dataType);
        
        /// <summary>
        /// 写入设备数据
        /// </summary>
        /// <param name="deviceId">设备ID</param>
        /// <param name="address">地址</param>
        /// <param name="value">数据值</param>
        /// <param name="dataType">数据类型</param>
        /// <returns>写入结果</returns>
        Task<CommunicationResult> WriteDataAsync(int deviceId, int address, object value, DataType dataType);
        
        /// <summary>
        /// 检查设备连接状态
        /// </summary>
        /// <param name="deviceId">设备ID</param>
        /// <returns>连接状态</returns>
        Task<bool> IsDeviceConnectedAsync(int deviceId);
        
        /// <summary>
        /// 数据接收事件
        /// </summary>
        event EventHandler<DeviceDataReceivedEventArgs> DataReceived;
        
        /// <summary>
        /// 连接状态变化事件
        /// </summary>
        event EventHandler<DeviceConnectionStatusChangedEventArgs> ConnectionStatusChanged;
        
        /// <summary>
        /// 通讯错误事件
        /// </summary>
        event EventHandler<DeviceCommunicationErrorEventArgs> ErrorOccurred;
    }
    
    /// <summary>
    /// 通讯结果
    /// </summary>
    public class CommunicationResult
    {
        public bool IsSuccess { get; set; }
        public object Value { get; set; }
        public string ErrorMessage { get; set; }
        public byte[] RawData { get; set; }
    }
    
    /// <summary>
    /// 设备数据接收事件参数
    /// </summary>
    public class DeviceDataReceivedEventArgs : EventArgs
    {
        public int DeviceId { get; set; }
        public int Address { get; set; }
        public object Value { get; set; }
        public byte[] RawData { get; set; }
        public DateTime Timestamp { get; set; }
        
        public DeviceDataReceivedEventArgs(int deviceId, int address, object value, byte[] rawData = null)
        {
            DeviceId = deviceId;
            Address = address;
            Value = value;
            RawData = rawData;
            Timestamp = DateTime.Now;
        }
    }
    
    /// <summary>
    /// 设备连接状态变化事件参数
    /// </summary>
    public class DeviceConnectionStatusChangedEventArgs : EventArgs
    {
        public int DeviceId { get; set; }
        public bool IsConnected { get; set; }
        public string Reason { get; set; }
        public DateTime Timestamp { get; set; }
        
        public DeviceConnectionStatusChangedEventArgs(int deviceId, bool isConnected, string reason = "")
        {
            DeviceId = deviceId;
            IsConnected = isConnected;
            Reason = reason;
            Timestamp = DateTime.Now;
        }
    }
    
    /// <summary>
    /// 设备通讯错误事件参数
    /// </summary>
    public class DeviceCommunicationErrorEventArgs : EventArgs
    {
        public int DeviceId { get; set; }
        public string ErrorMessage { get; set; }
        public Exception Exception { get; set; }
        public string ErrorType { get; set; }
        public DateTime Timestamp { get; set; }
        
        public DeviceCommunicationErrorEventArgs(int deviceId, string errorMessage, Exception exception = null, string errorType = "")
        {
            DeviceId = deviceId;
            ErrorMessage = errorMessage;
            Exception = exception;
            ErrorType = errorType;
            Timestamp = DateTime.Now;
        }
    }
}