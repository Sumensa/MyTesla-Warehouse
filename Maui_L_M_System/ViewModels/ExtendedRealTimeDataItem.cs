using DB_Core.Models.DTOs;
using DB_Core.Models.Enums;
using Microsoft.Maui.Graphics;
using System;

namespace Maui_L_M_System.ViewModels
{
    /// <summary>
    /// 扩展的实时数据项，包含趋势信息
    /// </summary>
    public class ExtendedRealTimeDataItem : RealTimeDataItem
    {
        private string _previousValue;
        private DateTime _previousTimestamp;

        /// <summary>
        /// 趋势指示器文本
        /// </summary>
        public string TrendIndicator { get; set; } = "";

        /// <summary>
        /// 趋势颜色
        /// </summary>
        public Color TrendColor { get; set; } = Colors.Gray;

        /// <summary>
        /// 上一个值
        /// </summary>
        public string PreviousValue
        {
            get => _previousValue;
            set => _previousValue = value;
        }

        /// <summary>
        /// 上一个时间戳
        /// </summary>
        public DateTime PreviousTimestamp
        {
            get => _previousTimestamp;
            set => _previousTimestamp = value;
        }

        /// <summary>
        /// 更新趋势信息
        /// </summary>
        public void UpdateTrend()
        {
            if (string.IsNullOrEmpty(PreviousValue))
            {
                TrendIndicator = "—";
                TrendColor = Colors.Gray;
                return;
            }

            // 尝试比较数值
            if (double.TryParse(Value?.ToString(), out double currentVal) && 
                double.TryParse(PreviousValue, out double previousVal))
            {
                if (currentVal > previousVal)
                {
                    TrendIndicator = "↗";
                    TrendColor = Colors.Green;
                }
                else if (currentVal < previousVal)
                {
                    TrendIndicator = "↘";
                    TrendColor = Colors.Red;
                }
                else
                {
                    TrendIndicator = "→";
                    TrendColor = Colors.Blue;
                }
            }
            else
            {
                // 对于非数值类型，比较字符串
                if (Value?.ToString() != PreviousValue)
                {
                    TrendIndicator = "※";
                    TrendColor = Colors.Orange;
                }
                else
                {
                    TrendIndicator = "→";
                    TrendColor = Colors.Blue;
                }
            }
        }

        /// <summary>
        /// 设置新值并更新趋势
        /// </summary>
        public void SetNewValue(object newValue)
        {
            PreviousValue = Value?.ToString();
            PreviousTimestamp = Timestamp;
            Value = newValue;
            Timestamp = DateTime.Now;
            UpdateTrend();
        }
    }
}