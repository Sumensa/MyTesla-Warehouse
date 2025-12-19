using System;
using System.Collections.Generic;

namespace Maui_L_M_System.ViewModels
{
    /// <summary>
    /// 图表数据点
    /// </summary>
    public class ChartDataPoint
    {
        /// <summary>
        /// X轴值（通常是时间）
        /// </summary>
        public DateTime XValue { get; set; }

        /// <summary>
        /// Y轴值（数值）
        /// </summary>
        public double YValue { get; set; }

        /// <summary>
        /// 标签
        /// </summary>
        public string Label { get; set; } = string.Empty;
    }

    /// <summary>
    /// 统计图表数据
    /// </summary>
    public class StatisticsChartData
    {
        /// <summary>
        /// 标签
        /// </summary>
        public string Label { get; set; } = string.Empty;

        /// <summary>
        /// 数值
        /// </summary>
        public double Value { get; set; }

        /// <summary>
        /// 颜色
        /// </summary>
        public string Color { get; set; } = "#007ACC";
    }

    /// <summary>
    /// 趋势图表数据
    /// </summary>
    public class TrendChartData
    {
        /// <summary>
        /// 实际数据点
        /// </summary>
        public List<ChartDataPoint> ActualData { get; set; } = new List<ChartDataPoint>();

        /// <summary>
        /// 趋势线数据点
        /// </summary>
        public List<ChartDataPoint> TrendLineData { get; set; } = new List<ChartDataPoint>();

        /// <summary>
        /// 异常值数据点
        /// </summary>
        public List<ChartDataPoint> OutlierData { get; set; } = new List<ChartDataPoint>();
    }
}