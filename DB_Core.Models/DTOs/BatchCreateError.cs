namespace DB_Core.Models.DTOs
{
    /// <summary>
    /// 批量创建错误信息
    /// </summary>
    public class BatchCreateError
    {
        /// <summary>
        /// 数据点名称
        /// </summary>
        public string DataPointName { get; set; } = string.Empty;
        
        /// <summary>
        /// 数据点地址
        /// </summary>
        public int Address { get; set; } = 1;
        
        /// <summary>
        /// 错误消息
        /// </summary>
        public string ErrorMessage { get; set; } = string.Empty;
        
        /// <summary>
        /// 错误代码
        /// </summary>
        public string ErrorCode { get; set; }
        
        /// <summary>
        /// 行号（如果是从文件导入）
        /// </summary>
        public int? LineNumber { get; set; }
    }
}