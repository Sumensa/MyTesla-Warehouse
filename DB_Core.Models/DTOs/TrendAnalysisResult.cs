using System;
using System.Collections.Generic;

namespace DB_Core.Models.DTOs
{
    /// <summary>
    /// 趋势分析结果DTO
    /// </summary>
    public class TrendAnalysisResult
    {
        public TrendAnalysisResult()
        {
            DataPointName = string.Empty;
            TrendPoints = new List<TrendDataPoint>();
            PredictedPoints = new List<TrendDataPoint>();
            Outliers = new List<OutlierPoint>();
        }
        /// <summary>
        /// 数据点ID
        /// </summary>
        public int DataPointId { get; set; }
        
        /// <summary>
        /// 数据点名称
        /// </summary>
        public string DataPointName { get; set; }
        
        /// <summary>
        /// 分析时间范围开始
        /// </summary>
        public DateTime StartTime { get; set; }
        
        /// <summary>
        /// 分析时间范围结束
        /// </summary>
        public DateTime EndTime { get; set; }
        
        /// <summary>
        /// 趋势类型
        /// </summary>
        public TrendType TrendType { get; set; }
        
        /// <summary>
        /// 趋势强度（-1到1之间，负值表示下降趋势，正值表示上升趋势）
        /// </summary>
        public double TrendStrength { get; set; }
        
        /// <summary>
        /// 线性回归斜率
        /// </summary>
        public double Slope { get; set; }
        
        /// <summary>
        /// 线性回归截距
        /// </summary>
        public double Intercept { get; set; }
        
        /// <summary>
        /// 相关系数（R²）
        /// </summary>
        public double CorrelationCoefficient { get; set; }
        
        /// <summary>
        /// 数据点数量
        /// </summary>
        public int DataPointCount { get; set; }
        
        /// <summary>
        /// 趋势数据点（用于绘制趋势线）
        /// </summary>
        public List<TrendDataPoint> TrendPoints { get; set; }
        
        /// <summary>
        /// 预测值（基于趋势的未来预测）
        /// </summary>
        public List<TrendDataPoint> PredictedPoints { get; set; }
        
        /// <summary>
        /// 异常值检测结果
        /// </summary>
        public List<OutlierPoint> Outliers { get; set; }
    }
    
    /// <summary>
    /// 趋势类型枚举
    /// </summary>
    public enum TrendType
    {
        /// <summary>
        /// 稳定
        /// </summary>
        Stable = 0,
        
        /// <summary>
        /// 上升
        /// </summary>
        Rising = 1,
        
        /// <summary>
        /// 下降
        /// </summary>
        Falling = 2,
        
        /// <summary>
        /// 波动
        /// </summary>
        Volatile = 3
    }
    
    /// <summary>
    /// 趋势数据点
    /// </summary>
    public class TrendDataPoint
    {
        /// <summary>
        /// 时间戳
        /// </summary>
        public DateTime Timestamp { get; set; }
        
        /// <summary>
        /// 值
        /// </summary>
        public double Value { get; set; }
    }
    
    /// <summary>
    /// 异常值点
    /// </summary>
    public class OutlierPoint
    {
        /// <summary>
        /// 时间戳
        /// </summary>
        public DateTime Timestamp { get; set; }
        
        /// <summary>
        /// 实际值
        /// </summary>
        public double ActualValue { get; set; }
        
        /// <summary>
        /// 期望值
        /// </summary>
        public double ExpectedValue { get; set; }
        
        /// <summary>
        /// 偏差程度
        /// </summary>
        public double DeviationScore { get; set; }
    }
}