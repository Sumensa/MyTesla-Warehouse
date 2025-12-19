using System.Collections.Generic;

namespace DB_Core.Models.DTOs
{
    /// <summary>
    /// 批量创建结果
    /// </summary>
    public class BatchCreateResult
    {
        /// <summary>
        /// 成功创建的数量
        /// </summary>
        public int SuccessCount { get; set; }
        
        /// <summary>
        /// 失败的数量
        /// </summary>
        public int FailureCount { get; set; }
        
        /// <summary>
        /// 总数量
        /// </summary>
        public int TotalCount => SuccessCount + FailureCount;
        
        /// <summary>
        /// 是否全部成功
        /// </summary>
        public bool IsAllSuccess => FailureCount == 0;
        
        /// <summary>
        /// 创建成功的ID列表
        /// </summary>
        public List<int> CreatedIds { get; set; } = new List<int>();
        
        /// <summary>
        /// 错误列表
        /// </summary>
        public List<BatchCreateError> Errors { get; set; } = new List<BatchCreateError>();
    }
}