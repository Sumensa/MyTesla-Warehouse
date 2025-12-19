using System.Collections.Generic;
using DB_Core.Models.Models;

namespace DB_Core.Models.DTOs
{
    /// <summary>
    /// 历史数据查询结果DTO
    /// </summary>
    public class HistoricalDataQueryResult
    {
        /// <summary>
        /// 历史数据列表
        /// </summary>
        public IEnumerable<HistoricalData> Data { get; set; } = new List<HistoricalData>();
        
        /// <summary>
        /// 总记录数
        /// </summary>
        public long TotalCount { get; set; }
        
        /// <summary>
        /// 当前页码
        /// </summary>
        public int PageNumber { get; set; }
        
        /// <summary>
        /// 页大小
        /// </summary>
        public int PageSize { get; set; }
        
        /// <summary>
        /// 总页数
        /// </summary>
        public int TotalPages => (int)System.Math.Ceiling((double)TotalCount / PageSize);
        
        /// <summary>
        /// 是否有下一页
        /// </summary>
        public bool HasNextPage => PageNumber < TotalPages;
        
        /// <summary>
        /// 是否有上一页
        /// </summary>
        public bool HasPreviousPage => PageNumber > 1;
        
        /// <summary>
        /// 是否启用了数据压缩
        /// </summary>
        public bool IsCompressed { get; set; }
        
        /// <summary>
        /// 压缩前的原始数据量
        /// </summary>
        public long OriginalCount { get; set; }
    }
}