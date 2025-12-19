namespace DB_Core.Models.Enums
{
    /// <summary>
    /// 权限资源类型枚举
    /// </summary>
    public enum PermissionResource
    {
        /// <summary>
        /// 设备管理
        /// </summary>
        Device = 0,
        
        /// <summary>
        /// 数据点配置
        /// </summary>
        DataPoint = 1,
        
        /// <summary>
        /// 实时监控
        /// </summary>
        Monitoring = 2,
        
        /// <summary>
        /// 历史数据
        /// </summary>
        HistoricalData = 3,
        
        /// <summary>
        /// 数据分析
        /// </summary>
        Analysis = 4,
        
        /// <summary>
        /// 用户管理
        /// </summary>
        User = 5,
        
        /// <summary>
        /// 角色管理
        /// </summary>
        Role = 6,
        
        /// <summary>
        /// 权限管理
        /// </summary>
        Permission = 7,
        
        /// <summary>
        /// 系统配置
        /// </summary>
        SystemConfig = 8,
        
        /// <summary>
        /// 报警管理
        /// </summary>
        Alert = 9,
        
        /// <summary>
        /// 数据导出
        /// </summary>
        DataExport = 10
    }
}