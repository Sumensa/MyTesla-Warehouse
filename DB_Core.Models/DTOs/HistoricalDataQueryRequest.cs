using System;
using System.Collections.Generic;
using DB_Core.Models.Enums;

namespace DB_Core.Models.DTOs
{
    /// <summary>
    /// 历史数据查询请求DTO
    /// </summary>
    public class HistoricalDataQueryRequest
    {
        /// <summary>
        /// 设备ID列表（可选，为空则查询所有设备）
        /// </summary>
        public List<int> DeviceIds { get; set; }
        
        /// <summary>
        /// 数据点ID列表（可选，为空则查询所有数据点）
        /// </summary>
        public List<int> DataPointIds { get; set; }
        
        /// <summary>
        /// 开始时间
        /// </summary>
        public DateTime StartTime { get; set; }
        
        /// <summary>
        /// 结束时间
        /// </summary>
        public DateTime EndTime { get; set; }
        
        /// <summary>
        /// 数据质量筛选（可选）
        /// </summary>
        public DataQuality? Quality { get; set; }
        
        /// <summary>
        /// 页码（从1开始）
        /// </summary>
        public int PageNumber { get; set; } = 1;
        
        /// <summary>
        /// 页大小
        /// </summary>
        public int PageSize { get; set; } = 100;
        
        /// <summary>
        /// 是否启用数据压缩（相同值的连续数据点只保留首尾）
        /// </summary>
        public bool EnableCompression { get; set; } = false;
        
        /// <summary>
        /// 排序字段
        /// </summary>
        public string SortBy { get; set; } = "Timestamp";
        
        /// <summary>
        /// 排序方向（true为升序，false为降序）
        /// </summary>
        public bool SortAscending { get; set; } = false;
    }
}