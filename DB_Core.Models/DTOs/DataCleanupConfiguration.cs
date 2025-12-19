using System;

namespace DB_Core.Models.DTOs
{
    /// <summary>
    /// 数据清理配置
    /// </summary>
    public class DataCleanupConfiguration
    {
        /// <summary>
        /// 是否启用自动清理
        /// </summary>
        public bool Enabled { get; set; } = true;
        
        /// <summary>
        /// 清理间隔（小时）
        /// </summary>
        public int IntervalHours { get; set; } = 24;
        
        /// <summary>
        /// 启动延迟（分钟）
        /// </summary>
        public int StartupDelayMinutes { get; set; } = 5;
        
        /// <summary>
        /// 错误重试延迟（分钟）
        /// </summary>
        public int RetryDelayMinutes { get; set; } = 30;
        
        /// <summary>
        /// 是否记录详细日志
        /// </summary>
        public bool EnableDetailedLogging { get; set; } = false;
        
        /// <summary>
        /// 单次清理的最大记录数
        /// </summary>
        public int MaxRecordsPerCleanup { get; set; } = 10000;
        
        /// <summary>
        /// 是否在清理后发送通知
        /// </summary>
        public bool SendNotificationAfterCleanup { get; set; } = false;
    }
}