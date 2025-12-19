namespace DB_Core.Models.Enums
{
    /// <summary>
    /// 报警类型枚举
    /// </summary>
    public enum AlertType
    {
        /// <summary>
        /// 设备离线
        /// </summary>
        DeviceOffline = 0,
        
        /// <summary>
        /// 设备错误
        /// </summary>
        DeviceError = 1,
        
        /// <summary>
        /// 连接超时
        /// </summary>
        ConnectionTimeout = 2,
        
        /// <summary>
        /// 数据质量异常
        /// </summary>
        DataQuality = 3,
        
        /// <summary>
        /// 通信错误
        /// </summary>
        CommunicationError = 4,
        
        /// <summary>
        /// 数据范围异常
        /// </summary>
        DataRange = 5,
        
        /// <summary>
        /// 设备维护
        /// </summary>
        DeviceMaintenance = 6,
        
        /// <summary>
        /// 系统异常
        /// </summary>
        SystemError = 7,
        
        /// <summary>
        /// 自定义报警
        /// </summary>
        Custom = 99
    }
}