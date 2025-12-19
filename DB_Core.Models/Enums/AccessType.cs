namespace DB_Core.Models.Enums
{
    /// <summary>
    /// 访问类型枚举
    /// </summary>
    public enum AccessType
    {
        /// <summary>
        /// 只读
        /// </summary>
        ReadOnly = 0,
        
        /// <summary>
        /// 只写
        /// </summary>
        WriteOnly = 1,
        
        /// <summary>
        /// 读写
        /// </summary>
        ReadWrite = 2
    }
}