namespace DB_Core.Models.Enums
{
    /// <summary>
    /// 报警严重程度枚举
    /// </summary>
    public enum AlertSeverity
    {
        /// <summary>
        /// 信息
        /// </summary>
        Info = 0,
        
        /// <summary>
        /// 低级
        /// </summary>
        Low = 1,
        
        /// <summary>
        /// 中级
        /// </summary>
        Medium = 2,
        
        /// <summary>
        /// 警告
        /// </summary>
        Warning = 3,
        
        /// <summary>
        /// 高级
        /// </summary>
        High = 4,
        
        /// <summary>
        /// 严重
        /// </summary>
        Critical = 5,

        /// <summary>
        /// 严重
        /// </summary>
        Error = 6
    }
}