using System;
using System.Collections.Generic;

namespace DB_Core.Models.DTOs
{
    /// <summary>
    /// 统计分析结果DTO
    /// </summary>
    public class StatisticsResult
    {
        public StatisticsResult()
        {
            DeviceName = string.Empty;
            DataPointStats = new List<DataPointStatistics>();
        }
        /// <summary>
        /// 设备ID
        /// </summary>
        public int DeviceId { get; set; }
        
        /// <summary>
        /// 设备名称
        /// </summary>
        public string DeviceName { get; set; }
        
        /// <summary>
        /// 统计时间范围开始
        /// </summary>
        public DateTime StartTime { get; set; }
        
        /// <summary>
        /// 统计时间范围结束
        /// </summary>
        public DateTime EndTime { get; set; }
        
        /// <summary>
        /// 设备运行时长（小时）
        /// </summary>
        public double RunningHours { get; set; }
        
        /// <summary>
        /// 设备在线时长（小时）
        /// </summary>
        public double OnlineHours { get; set; }
        
        /// <summary>
        /// 设备离线时长（小时）
        /// </summary>
        public double OfflineHours { get; set; }
        
        /// <summary>
        /// 故障次数
        /// </summary>
        public int ErrorCount { get; set; }
        
        /// <summary>
        /// 故障时长（小时）
        /// </summary>
        public double ErrorHours { get; set; }
        
        /// <summary>
        /// 数据点统计信息
        /// </summary>
        public List<DataPointStatistics> DataPointStats { get; set; }
        
        /// <summary>
        /// 设备可用性百分比
        /// </summary>
        public double AvailabilityPercentage => RunningHours > 0 ? (OnlineHours / RunningHours) * 100 : 0;
        
        /// <summary>
        /// 数据质量百分比
        /// </summary>
        public double DataQualityPercentage { get; set; }
        
        /// <summary>
        /// 总数据点数量
        /// </summary>
        public long TotalDataPoints { get; set; }
        
        /// <summary>
        /// 良好数据点数量
        /// </summary>
        public long GoodDataPoints { get; set; }
    }
    
    /// <summary>
    /// 数据点统计信息
    /// </summary>
    public class DataPointStatistics
    {
        public DataPointStatistics()
        {
            Name = string.Empty;
            Unit = string.Empty;
        }
        /// <summary>
        /// 数据点ID
        /// </summary>
        public int DataPointId { get; set; }
        
        /// <summary>
        /// 数据点名称
        /// </summary>
        public string Name { get; set; }
        
        /// <summary>
        /// 数据点数量
        /// </summary>
        public long Count { get; set; }
        
        /// <summary>
        /// 平均值
        /// </summary>
        public double Average { get; set; }
        
        /// <summary>
        /// 最大值
        /// </summary>
        public double Maximum { get; set; }
        
        /// <summary>
        /// 最小值
        /// </summary>
        public double Minimum { get; set; }
        
        /// <summary>
        /// 最新值
        /// </summary>
        public string LatestValue { get; set; }
        
        /// <summary>
        /// 最新值时间戳
        /// </summary>
        public DateTime? LatestTimestamp { get; set; }
        
        /// <summary>
        /// 单位
        /// </summary>
        public string Unit { get; set; }
    }
}