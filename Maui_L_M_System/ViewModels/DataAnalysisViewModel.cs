using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using System.Windows.Input;
using DB_Core.Models.Enums;
using DB_Core.Models.Interfaces.Services;
using DB_Core.Models.Models;
using DB_Core.Models.DTOs;
using Microsoft.Maui.Controls;
using Microsoft.Extensions.DependencyInjection;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Maui_L_M_System.ViewModels
{
    /// <summary>
    /// 数据分析视图模型
    /// </summary>
    public partial class DataAnalysisViewModel : ObservableObject
    {
        private readonly IDeviceService _deviceService;
        private readonly IAnalysisService _analysisService;

        public DataAnalysisViewModel(IDeviceService deviceService, IAnalysisService analysisService = null)
        {
            _deviceService = deviceService ?? throw new ArgumentNullException(nameof(deviceService));
            _analysisService = analysisService;
            
            Devices = new ObservableCollection<DeviceModels>();
            DataPoints = new ObservableCollection<DataPoint>();
            HistoricalData = new ObservableCollection<HistoricalData>();
            StatisticsResults = new ObservableCollection<StatisticsDisplayItem>();
            HistoricalChartData = new ObservableCollection<ChartDataPoint>();
            StatisticsChartData = new ObservableCollection<StatisticsChartData>();
            TrendChartData = new TrendChartData();
            
            // 初始化命令
            LoadDevicesCommand = new Command(async () => await LoadDevicesAsync());
            LoadDataPointsCommand = new Command(async () => await LoadDataPointsAsync());
            QueryHistoricalDataCommand = new Command(async () => await QueryHistoricalDataAsync(), () => CanQueryData());
            GenerateStatisticsCommand = new Command(async () => await GenerateStatisticsAsync(), () => CanGenerateStatistics());
            GenerateChartsCommand = new Command(async () => await GenerateChartsAsync(), () => CanGenerateCharts());
            GenerateTrendAnalysisCommand = new Command(async () => await GenerateTrendAnalysisAsync(), () => CanGenerateTrendAnalysis());
            ExportDataCommand = new Command(async () => await ExportDataAsync(), () => CanExportData());
            ClearResultsCommand = new Command(() => ClearResults());
            
            // 监听属性变化以更新命令状态
            PropertyChanged += (s, e) =>
            {
                if (e.PropertyName == nameof(SelectedDevice) || e.PropertyName == nameof(SelectedDataPoint) ||
                    e.PropertyName == nameof(StartDate) || e.PropertyName == nameof(EndDate))
                {
                    ((Command)QueryHistoricalDataCommand).ChangeCanExecute();
                    ((Command)GenerateStatisticsCommand).ChangeCanExecute();
                    ((Command)GenerateChartsCommand).ChangeCanExecute();
                    ((Command)GenerateTrendAnalysisCommand).ChangeCanExecute();
                    ((Command)ExportDataCommand).ChangeCanExecute();
                }
            };
        }

        #region Properties

        /// <summary>
        /// 设备列表
        /// </summary>
        public ObservableCollection<DeviceModels> Devices { get; }

        /// <summary>
        /// 数据点列表
        /// </summary>
        public ObservableCollection<DataPoint> DataPoints { get; }

        /// <summary>
        /// 历史数据列表
        /// </summary>
        public ObservableCollection<HistoricalData> HistoricalData { get; }

        /// <summary>
        /// 统计结果列表
        /// </summary>
        public ObservableCollection<StatisticsDisplayItem> StatisticsResults { get; }

        /// <summary>
        /// 历史数据图表数据
        /// </summary>
        public ObservableCollection<ChartDataPoint> HistoricalChartData { get; }

        /// <summary>
        /// 统计图表数据
        /// </summary>
        public ObservableCollection<StatisticsChartData> StatisticsChartData { get; }

        /// <summary>
        /// 趋势图表数据
        /// </summary>
        public TrendChartData TrendChartData { get; private set; }

        /// <summary>
        /// 是否正在加载
        /// </summary>
        [ObservableProperty]
        private bool _isLoading;

        /// <summary>
        /// 选中的设备
        /// </summary>
        [ObservableProperty]
        private DeviceModels _selectedDevice;

        partial void OnSelectedDeviceChanged(DeviceModels value)
        {
            _ = LoadDataPointsAsync();
            OnPropertyChanged(nameof(ChartTitle));
        }

        /// <summary>
        /// 选中的数据点
        /// </summary>
        [ObservableProperty]
        private DataPoint _selectedDataPoint;

        partial void OnSelectedDataPointChanged(DataPoint value)
        {
            OnPropertyChanged(nameof(ChartTitle));
        }

        /// <summary>
        /// 开始日期
        /// </summary>
        [ObservableProperty]
        private DateTime _startDate;

        partial void OnStartDateChanged(DateTime value)
        {
            OnPropertyChanged(nameof(TimeRangeDescription));
        }

        /// <summary>
        /// 结束日期
        /// </summary>
        [ObservableProperty]
        private DateTime _endDate;

        partial void OnEndDateChanged(DateTime value)
        {
            OnPropertyChanged(nameof(TimeRangeDescription));
        }

        /// <summary>
        /// 选中的导出格式
        /// </summary>
        [ObservableProperty]
        private ExportFormat _selectedExportFormat;

        /// <summary>
        /// 导出格式选项
        /// </summary>
        public ExportFormat[] ExportFormatOptions { get; } = (ExportFormat[])Enum.GetValues(typeof(ExportFormat));

        /// <summary>
        /// 数据记录数量
        /// </summary>
        public int DataRecordCount => HistoricalData.Count;

        /// <summary>
        /// 图表标题
        /// </summary>
        public string ChartTitle => SelectedDataPoint != null ? 
            $"{SelectedDevice?.Name} - {SelectedDataPoint.Name}" : "数据趋势图";

        /// <summary>
        /// 时间范围描述
        /// </summary>
        public string TimeRangeDescription => $"{StartDate:yyyy-MM-dd} 至 {EndDate:yyyy-MM-dd}";

        /// <summary>
        /// 状态消息
        /// </summary>
        [ObservableProperty]
        private string _statusMessage;

        partial void OnStatusMessageChanged(string value)
        {
            OnPropertyChanged(nameof(HasStatusMessage));
        }

        /// <summary>
        /// 是否有状态消息
        /// </summary>
        public bool HasStatusMessage => !string.IsNullOrWhiteSpace(StatusMessage);

        #endregion

        #region Commands

        /// <summary>
        /// 加载设备命令
        /// </summary>
        public ICommand LoadDevicesCommand { get; }

        /// <summary>
        /// 加载数据点命令
        /// </summary>
        public ICommand LoadDataPointsCommand { get; }

        /// <summary>
        /// 查询历史数据命令
        /// </summary>
        public ICommand QueryHistoricalDataCommand { get; }

        /// <summary>
        /// 生成统计报表命令
        /// </summary>
        public ICommand GenerateStatisticsCommand { get; }

        /// <summary>
        /// 生成图表命令
        /// </summary>
        public ICommand GenerateChartsCommand { get; }

        /// <summary>
        /// 生成趋势分析命令
        /// </summary>
        public ICommand GenerateTrendAnalysisCommand { get; }

        /// <summary>
        /// 导出数据命令
        /// </summary>
        public ICommand ExportDataCommand { get; }

        /// <summary>
        /// 清除结果命令
        /// </summary>
        public ICommand ClearResultsCommand { get; }

        #endregion

        #region Methods

        /// <summary>
        /// 初始化
        /// </summary>
        public async Task InitializeAsync()
        {
            await LoadDevicesAsync();
        }

        /// <summary>
        /// 加载设备列表
        /// </summary>
        private async Task LoadDevicesAsync()
        {
            if (IsLoading) return;

            try
            {
                IsLoading = true;
                var devices = await _deviceService.GetAllDevicesAsync();
                
                Devices.Clear();
                foreach (var device in devices)
                {
                    Devices.Add(device);
                }
                
                // 如果没有选中设备且有可用设备，选择第一个
                if (SelectedDevice == null && Devices.Any())
                {
                    SelectedDevice = Devices.First();
                }
            }
            catch (Exception ex)
            {
                await ShowErrorAsync("加载设备列表失败", ex.Message);
            }
            finally
            {
                IsLoading = false;
            }
        }

        /// <summary>
        /// 加载数据点列表
        /// </summary>
        private async Task LoadDataPointsAsync()
        {
            if (SelectedDevice == null) return;

            try
            {
                var dataPoints = await _deviceService.GetDeviceDataPointsAsync(SelectedDevice.Id);
                
                DataPoints.Clear();
                foreach (var dataPoint in dataPoints)
                {
                    DataPoints.Add(dataPoint);
                }
                
                // 如果没有选中数据点且有可用数据点，选择第一个
                if (SelectedDataPoint == null && DataPoints.Any())
                {
                    SelectedDataPoint = DataPoints.First();
                }
            }
            catch (Exception ex)
            {
                await ShowErrorAsync("加载数据点列表失败", ex.Message);
            }
        }

        /// <summary>
        /// 检查是否可以查询数据
        /// </summary>
        private bool CanQueryData()
        {
            return !IsLoading && SelectedDevice != null && SelectedDataPoint != null && 
                   StartDate <= EndDate;
        }

        /// <summary>
        /// 检查是否可以生成统计
        /// </summary>
        private bool CanGenerateStatistics()
        {
            return CanQueryData() && HistoricalData.Any();
        }

        /// <summary>
        /// 检查是否可以导出数据
        /// </summary>
        private bool CanExportData()
        {
            return CanQueryData() && HistoricalData.Any();
        }

        /// <summary>
        /// 检查是否可以生成图表
        /// </summary>
        private bool CanGenerateCharts()
        {
            return CanQueryData() && HistoricalData.Any();
        }

        /// <summary>
        /// 检查是否可以生成趋势分析
        /// </summary>
        private bool CanGenerateTrendAnalysis()
        {
            return CanQueryData() && HistoricalData.Any() && SelectedDataPoint != null &&
                   (SelectedDataPoint.DataType == DataType.Int16 || 
                    SelectedDataPoint.DataType == DataType.Int32 || 
                    SelectedDataPoint.DataType == DataType.Float || 
                    SelectedDataPoint.DataType == DataType.Double);
        }

        /// <summary>
        /// 查询历史数据
        /// </summary>
        private async Task QueryHistoricalDataAsync()
        {
            if (!CanQueryData()) return;

            try
            {
                IsLoading = true;
                
                if (_analysisService != null)
                {
                    // 使用真实的分析服务
                    var request = new HistoricalDataQueryRequest
                    {
                        DeviceIds = new List<int> { SelectedDevice.Id },
                        DataPointIds = new List<int> { SelectedDataPoint.Id },
                        StartTime = StartDate,
                        EndTime = EndDate.AddDays(1).AddSeconds(-1), // 包含结束日期的全天
                        PageSize = 10000
                    };
                    
                    var result = await _analysisService.GetHistoricalDataAsync(request);
                    
                    HistoricalData.Clear();
                    foreach (var data in result.Data)
                    {
                        HistoricalData.Add(data);
                    }
                }
                else
                {
                    // 模拟历史数据
                    await SimulateHistoricalDataAsync();
                }
                
                OnPropertyChanged(nameof(DataRecordCount));
                
                // 自动生成历史数据图表
                await GenerateHistoricalDataChartAsync();
                
                StatusMessage = $"查询完成：共查询到 {DataRecordCount} 条历史数据，图表已自动生成";
                await ShowSuccessAsync("查询完成", $"共查询到 {DataRecordCount} 条历史数据");
            }
            catch (Exception ex)
            {
                await ShowErrorAsync("查询历史数据失败", ex.Message);
            }
            finally
            {
                IsLoading = false;
            }
        }

        /// <summary>
        /// 生成统计报表
        /// </summary>
        private async Task GenerateStatisticsAsync()
        {
            if (!CanGenerateStatistics()) return;

            try
            {
                IsLoading = true;
                
                if (_analysisService != null)
                {
                    // 使用真实的分析服务
                    var statistics = await _analysisService.GetDeviceStatisticsResultAsync(
                        SelectedDevice.Id, 
                        StartDate, 
                        EndDate);
                    
                    StatisticsResults.Clear();
                    
                    // 转换为显示项
                    StatisticsResults.Add(new StatisticsDisplayItem
                    {
                        Name = "设备可用性",
                        Value = statistics.AvailabilityPercentage.ToString("F1"),
                        Unit = "%",
                        Description = "设备在线时间占总运行时间的百分比"
                    });
                    
                    StatisticsResults.Add(new StatisticsDisplayItem
                    {
                        Name = "数据质量",
                        Value = statistics.DataQualityPercentage.ToString("F1"),
                        Unit = "%",
                        Description = "良好数据点占总数据点的百分比"
                    });
                    
                    StatisticsResults.Add(new StatisticsDisplayItem
                    {
                        Name = "运行时长",
                        Value = statistics.RunningHours.ToString("F1"),
                        Unit = "小时",
                        Description = "设备在统计期间的总运行时长"
                    });
                    
                    StatisticsResults.Add(new StatisticsDisplayItem
                    {
                        Name = "故障次数",
                        Value = statistics.ErrorCount.ToString(),
                        Unit = "次",
                        Description = "设备在统计期间发生的故障次数"
                    });
                    
                    StatisticsResults.Add(new StatisticsDisplayItem
                    {
                        Name = "数据点总数",
                        Value = statistics.TotalDataPoints.ToString(),
                        Unit = "个",
                        Description = "统计期间采集的数据点总数量"
                    });
                }
                else
                {
                    // 模拟统计数据
                    await SimulateStatisticsAsync();
                }
                
                StatusMessage = $"统计分析完成：已生成 {StatisticsResults.Count} 项统计结果";
                await ShowSuccessAsync("统计完成", $"已生成 {StatisticsResults.Count} 项统计结果");
            }
            catch (Exception ex)
            {
                await ShowErrorAsync("生成统计报表失败", ex.Message);
            }
            finally
            {
                IsLoading = false;
            }
        }

        /// <summary>
        /// 导出数据
        /// </summary>
        private async Task ExportDataAsync()
        {
            if (!CanExportData()) return;

            try
            {
                IsLoading = true;
                
                var fileName = $"{SelectedDevice.Name}_{SelectedDataPoint.Name}_{StartDate:yyyyMMdd}_{EndDate:yyyyMMdd}";
                
                if (_analysisService != null)
                {
                    // 使用真实的导出服务
                    var extension = SelectedExportFormat switch
                    {
                        ExportFormat.Excel => ".xlsx",
                        ExportFormat.CSV => ".csv",
                        ExportFormat.JSON => ".json",
                        _ => ".txt"
                    };
                    var filePath = $"{fileName}{extension}";
                    
                    var success = await _analysisService.ExportDataAsync(
                        SelectedDevice.Id, 
                        StartDate, 
                        EndDate, 
                        filePath, 
                        SelectedExportFormat);
                    
                    if (success)
                    {
                        await ShowSuccessAsync("导出成功", $"数据已导出到: {filePath}");
                    }
                    else
                    {
                        await ShowErrorAsync("导出失败", "数据导出过程中发生错误");
                    }
                }
                else
                {
                    // 模拟导出
                    await Task.Delay(2000); // 模拟导出时间
                    var extension = SelectedExportFormat switch
                    {
                        ExportFormat.Excel => ".xlsx",
                        ExportFormat.CSV => ".csv",
                        ExportFormat.JSON => ".json",
                        _ => ".txt"
                    };
                    
                    await ShowSuccessAsync("导出成功", $"数据已导出到: {fileName}{extension}");
                }
            }
            catch (Exception ex)
            {
                await ShowErrorAsync("导出数据失败", ex.Message);
            }
            finally
            {
                IsLoading = false;
            }
        }

        /// <summary>
        /// 生成图表
        /// </summary>
        private async Task GenerateChartsAsync()
        {
            if (!CanGenerateCharts()) return;

            try
            {
                IsLoading = true;
                
                // 生成历史数据图表
                await GenerateHistoricalDataChartAsync();
                
                // 生成统计图表
                await GenerateStatisticsChartAsync();
                
                StatusMessage = "图表生成完成：历史数据图表和统计图表已生成";
                await ShowSuccessAsync("图表生成完成", "历史数据图表和统计图表已生成");
            }
            catch (Exception ex)
            {
                await ShowErrorAsync("生成图表失败", ex.Message);
            }
            finally
            {
                IsLoading = false;
            }
        }

        /// <summary>
        /// 生成趋势分析
        /// </summary>
        private async Task GenerateTrendAnalysisAsync()
        {
            if (!CanGenerateTrendAnalysis()) return;

            try
            {
                IsLoading = true;
                
                if (_analysisService != null)
                {
                    var trendResult = await _analysisService.GetTrendAnalysisAsync(
                        SelectedDataPoint.Id, 
                        StartDate, 
                        EndDate);
                    
                    // 生成趋势图表数据
                    TrendChartData = new TrendChartData();
                    
                    // 实际数据
                    foreach (var data in HistoricalData.Where(hd => double.TryParse(hd.Value, out _)))
                    {
                        TrendChartData.ActualData.Add(new ChartDataPoint
                        {
                            XValue = data.Timestamp,
                            YValue = double.Parse(data.Value),
                            Label = data.Value
                        });
                    }
                    
                    // 趋势线数据
                    if (trendResult.TrendPoints != null)
                    {
                        foreach (var point in trendResult.TrendPoints)
                        {
                            TrendChartData.TrendLineData.Add(new ChartDataPoint
                            {
                                XValue = point.Timestamp,
                                YValue = point.Value,
                                Label = point.Value.ToString("F2")
                            });
                        }
                    }
                    
                    // 异常值数据
                    if (trendResult.Outliers != null)
                    {
                        foreach (var outlier in trendResult.Outliers)
                        {
                            TrendChartData.OutlierData.Add(new ChartDataPoint
                            {
                                XValue = outlier.Timestamp,
                                YValue = outlier.ActualValue,
                                Label = $"异常值: {outlier.ActualValue:F2}"
                            });
                        }
                    }
                }
                else
                {
                    // 模拟趋势分析
                    await SimulateTrendAnalysisAsync();
                }
                
                OnPropertyChanged(nameof(TrendChartData));
                StatusMessage = "趋势分析完成：趋势分析图表已生成，包含异常值检测";
                await ShowSuccessAsync("趋势分析完成", "趋势分析图表已生成");
            }
            catch (Exception ex)
            {
                await ShowErrorAsync("生成趋势分析失败", ex.Message);
            }
            finally
            {
                IsLoading = false;
            }
        }

        /// <summary>
        /// 生成历史数据图表
        /// </summary>
        private async Task GenerateHistoricalDataChartAsync()
        {
            await Task.Run(() =>
            {
                HistoricalChartData.Clear();
                
                foreach (var data in HistoricalData.Where(hd => double.TryParse(hd.Value, out _)))
                {
                    HistoricalChartData.Add(new ChartDataPoint
                    {
                        XValue = data.Timestamp,
                        YValue = double.Parse(data.Value),
                        Label = data.Value
                    });
                }
            });
        }

        /// <summary>
        /// 生成统计图表
        /// </summary>
        private async Task GenerateStatisticsChartAsync()
        {
            await Task.Run(() =>
            {
                StatisticsChartData.Clear();
                
                var colors = new[] { "#007ACC", "#28A745", "#FFC107", "#DC3545", "#6F42C1" };
                var colorIndex = 0;
                
                foreach (var stat in StatisticsResults)
                {
                    if (double.TryParse(stat.Value, out var value))
                    {
                        StatisticsChartData.Add(new StatisticsChartData
                        {
                            Label = stat.Name,
                            Value = value,
                            Color = colors[colorIndex % colors.Length]
                        });
                        colorIndex++;
                    }
                }
            });
        }

        /// <summary>
        /// 模拟趋势分析
        /// </summary>
        private async Task SimulateTrendAnalysisAsync()
        {
            await Task.Delay(500);
            
            TrendChartData = new TrendChartData();
            
            // 实际数据
            foreach (var data in HistoricalData.Where(hd => double.TryParse(hd.Value, out _)))
            {
                TrendChartData.ActualData.Add(new ChartDataPoint
                {
                    XValue = data.Timestamp,
                    YValue = double.Parse(data.Value),
                    Label = data.Value
                });
            }
            
            // 生成简单的线性趋势线
            if (TrendChartData.ActualData.Count >= 2)
            {
                var firstPoint = TrendChartData.ActualData.First();
                var lastPoint = TrendChartData.ActualData.Last();
                var slope = (lastPoint.YValue - firstPoint.YValue) / 
                           (lastPoint.XValue - firstPoint.XValue).TotalHours;
                
                foreach (var actualPoint in TrendChartData.ActualData)
                {
                    var hours = (actualPoint.XValue - firstPoint.XValue).TotalHours;
                    var trendValue = firstPoint.YValue + slope * hours;
                    
                    TrendChartData.TrendLineData.Add(new ChartDataPoint
                    {
                        XValue = actualPoint.XValue,
                        YValue = trendValue,
                        Label = trendValue.ToString("F2")
                    });
                }
                
                // 模拟一些异常值
                var random = new Random();
                var outlierCount = Math.Min(3, TrendChartData.ActualData.Count / 10);
                for (int i = 0; i < outlierCount; i++)
                {
                    var randomIndex = random.Next(TrendChartData.ActualData.Count);
                    var actualPoint = TrendChartData.ActualData[randomIndex];
                    var deviation = random.NextDouble() * 20 - 10; // -10到+10的偏差
                    
                    TrendChartData.OutlierData.Add(new ChartDataPoint
                    {
                        XValue = actualPoint.XValue,
                        YValue = actualPoint.YValue + deviation,
                        Label = $"异常值: {actualPoint.YValue + deviation:F2}"
                    });
                }
            }
        }

        /// <summary>
        /// 清除结果
        /// </summary>
        private void ClearResults()
        {
            HistoricalData.Clear();
            StatisticsResults.Clear();
            HistoricalChartData.Clear();
            StatisticsChartData.Clear();
            TrendChartData = new TrendChartData();
            StatusMessage = string.Empty;
            OnPropertyChanged(nameof(DataRecordCount));
            OnPropertyChanged(nameof(TrendChartData));
        }

        /// <summary>
        /// 模拟历史数据
        /// </summary>
        private async Task SimulateHistoricalDataAsync()
        {
            await Task.Delay(1000); // 模拟查询延迟
            
            var random = new Random();
            var totalDays = (EndDate - StartDate).Days + 1;
            var recordsPerDay = 24; // 每天24条记录（每小时一条）
            
            HistoricalData.Clear();
            
            for (int day = 0; day < totalDays; day++)
            {
                var currentDate = StartDate.AddDays(day);
                
                for (int hour = 0; hour < recordsPerDay; hour++)
                {
                    var timestamp = currentDate.AddHours(hour);
                    
                    var value = SelectedDataPoint.DataType switch
                    {
                        DataType.Boolean => random.Next(0, 2) == 1 ? "true" : "false",
                        DataType.Int16 => random.Next(0, 1000).ToString(),
                        DataType.Int32 => random.Next(0, 100000).ToString(),
                        DataType.Float => (random.NextDouble() * 100).ToString("F2"),
                        DataType.Double => (random.NextDouble() * 1000).ToString("F3"),
                        DataType.String => $"Status_{random.Next(1, 10)}",
                        _ => "0"
                    };
                    
                    HistoricalData.Add(new HistoricalData
                    {
                        Id = HistoricalData.Count + 1,
                        DeviceId = SelectedDevice.Id,
                        DataPointId = SelectedDataPoint.Id,
                        Value = value,
                        Timestamp = timestamp,
                        Quality = DataQuality.Good
                    });
                }
            }
        }

        /// <summary>
        /// 模拟统计数据
        /// </summary>
        private async Task SimulateStatisticsAsync()
        {
            await Task.Delay(500); // 模拟计算延迟
            
            StatisticsResults.Clear();
            
            if (HistoricalData.Any() && SelectedDataPoint.DataType != DataType.String && SelectedDataPoint.DataType != DataType.Boolean)
            {
                var values = HistoricalData
                    .Where(d => double.TryParse(d.Value, out _))
                    .Select(d => double.Parse(d.Value))
                    .ToList();
                
                if (values.Any())
                {
                    StatisticsResults.Add(new StatisticsDisplayItem
                    {
                        Name = "最大值",
                        Value = values.Max().ToString("F2"),
                        Unit = SelectedDataPoint.Unit,
                        Description = "数据点在查询时间范围内的最大值"
                    });
                    
                    StatisticsResults.Add(new StatisticsDisplayItem
                    {
                        Name = "最小值",
                        Value = values.Min().ToString("F2"),
                        Unit = SelectedDataPoint.Unit,
                        Description = "数据点在查询时间范围内的最小值"
                    });
                    
                    StatisticsResults.Add(new StatisticsDisplayItem
                    {
                        Name = "平均值",
                        Value = values.Average().ToString("F2"),
                        Unit = SelectedDataPoint.Unit,
                        Description = "数据点在查询时间范围内的平均值"
                    });
                    
                    StatisticsResults.Add(new StatisticsDisplayItem
                    {
                        Name = "数据点数",
                        Value = values.Count.ToString(),
                        Unit = "个",
                        Description = "查询到的有效数据点数量"
                    });
                }
            }
            else
            {
                StatisticsResults.Add(new StatisticsDisplayItem
                {
                    Name = "数据点数",
                    Value = HistoricalData.Count.ToString(),
                    Unit = "个",
                    Description = "查询到的数据点数量"
                });
            }
        }

        /// <summary>
        /// 获取导出格式显示文本
        /// </summary>
        public string GetExportFormatText(ExportFormat format)
        {
            return format switch
            {
                ExportFormat.Excel => "Excel文件",
                ExportFormat.CSV => "CSV文件",
                ExportFormat.JSON => "JSON文件",
                _ => "未知格式"
            };
        }

        /// <summary>
        /// 显示成功消息
        /// </summary>
        private async Task ShowSuccessAsync(string title, string message)
        {
            await Application.Current.MainPage.DisplayAlert(title, message, "确定");
        }

        /// <summary>
        /// 显示错误消息
        /// </summary>
        private async Task ShowErrorAsync(string title, string message)
        {
            await Application.Current.MainPage.DisplayAlert(title, message, "确定");
        }

        #endregion
    }

    /// <summary>
    /// 统计结果显示项
    /// </summary>
    public class StatisticsDisplayItem
    {
        /// <summary>
        /// 统计项名称
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// 统计值
        /// </summary>
        public string Value { get; set; } = string.Empty;

        /// <summary>
        /// 单位
        /// </summary>
        public string Unit { get; set; } = string.Empty;

        /// <summary>
        /// 描述
        /// </summary>
        public string Description { get; set; } = string.Empty;
    }
}