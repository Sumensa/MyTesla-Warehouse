namespace DB_Core.Models.Enums
{
    /// <summary>
    /// 设备状态枚举
    /// </summary>
    public enum DeviceStatus
    {
        /// <summary>
        /// 离线
        /// </summary>
        Offline = 0,
        
        /// <summary>
        /// 在线
        /// </summary>
        Online = 1,
        
        /// <summary>
        /// 错误
        /// </summary>
        Error = 2,
        
        /// <summary>
        /// 维护中
        /// </summary>
        Maintenance = 3,
        Unknown = 4
    }
}