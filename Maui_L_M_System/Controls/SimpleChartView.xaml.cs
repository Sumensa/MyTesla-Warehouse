using System.Collections.ObjectModel;
using Maui_L_M_System.ViewModels;

namespace Maui_L_M_System.Controls;

/// <summary>
/// 简单图表视图控件
/// </summary>
public partial class SimpleChartView : ContentView
{
    /// <summary>
    /// 图表标题绑定属性
    /// </summary>
    public static readonly BindableProperty ChartTitleProperty = 
        BindableProperty.Create(nameof(ChartTitle), typeof(string), typeof(SimpleChartView), string.Empty);

    /// <summary>
    /// 图表数据绑定属性
    /// </summary>
    public static readonly BindableProperty ChartDataProperty = 
        BindableProperty.Create(nameof(ChartData), typeof(ObservableCollection<ChartDataPoint>), typeof(SimpleChartView), null);

    /// <summary>
    /// 数据点数量绑定属性
    /// </summary>
    public static readonly BindableProperty DataPointCountProperty = 
        BindableProperty.Create(nameof(DataPointCount), typeof(int), typeof(SimpleChartView), 0);

    /// <summary>
    /// 时间范围绑定属性
    /// </summary>
    public static readonly BindableProperty TimeRangeProperty = 
        BindableProperty.Create(nameof(TimeRange), typeof(string), typeof(SimpleChartView), string.Empty);

    public SimpleChartView()
    {
        InitializeComponent();
        BindingContext = this;
    }

    /// <summary>
    /// 图表标题
    /// </summary>
    public string ChartTitle
    {
        get => (string)GetValue(ChartTitleProperty);
        set => SetValue(ChartTitleProperty, value);
    }

    /// <summary>
    /// 图表数据
    /// </summary>
    public ObservableCollection<ChartDataPoint> ChartData
    {
        get => (ObservableCollection<ChartDataPoint>)GetValue(ChartDataProperty);
        set => SetValue(ChartDataProperty, value);
    }

    /// <summary>
    /// 数据点数量
    /// </summary>
    public int DataPointCount
    {
        get => (int)GetValue(DataPointCountProperty);
        set => SetValue(DataPointCountProperty, value);
    }

    /// <summary>
    /// 时间范围
    /// </summary>
    public string TimeRange
    {
        get => (string)GetValue(TimeRangeProperty);
        set => SetValue(TimeRangeProperty, value);
    }
}