using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows.Input;
using DB_Core.Models.Enums;
using DB_Core.Models.Interfaces.Services;
using DB_Core.Models.Models;
using DB_Core.Models.DTOs;
using DB_Core.Models.Events;
using Microsoft.Maui.Controls;
using CommunicationLibrary.Interfaces;
using CommunicationLibrary.Factories;
using CommunicationLibrary.Configuration;
using CommunicationLibrary.Enums;
using Common.UtilitiesLibrary.Const;
using Common.UtilitiesLibrary.Model;
using Maui_L_M_System.Services;
using Maui_L_M_System.Examples;
using CommunityToolkit.Mvvm.ComponentModel;
using Maui_L_M_System.Global;
using DataType = DB_Core.Models.Enums.DataType;

namespace Maui_L_M_System.ViewModels
{
 
    /// <summary>
    /// 实时监控视图模型
    /// </summary>
    public partial class MonitoringViewModel : BaseRefreshableViewModel
    {
        private readonly IDeviceService _deviceService;
        private readonly IMonitoringService _monitoringService;

        // 通讯相关
        private ICommunicationProtocol _communicationProtocol;
        private readonly ICommunicationProtocolFactory _protocolFactory;
        private bool _disposed = false;
        
        // 设备状态管理
        private readonly Dictionary<int, DeviceMonitoringState> _deviceStates = new();
        private readonly Dictionary<int, ICommunicationProtocol> _deviceConnections = new();

        public MonitoringViewModel(IDeviceService deviceService, GlobalBackgroundUpdateService backgroundUpdateService, IMonitoringService monitoringService = null, ICommunicationProtocolFactory protocolFactory = null) 
            : base(backgroundUpdateService)
        {
            IsMonitoring = false;
            _deviceService = deviceService ?? throw new ArgumentNullException(nameof(deviceService));
            _monitoringService = monitoringService;
            _protocolFactory = protocolFactory;
            
            Devices = new ObservableCollection<DeviceModels>();
            RealTimeData = new ObservableCollection<ExtendedRealTimeDataItem>();
            Alerts = new ObservableCollection<Alert>();
            DataRetentionOptions = new ObservableCollection<string>
            {
                "7天", "30天", "90天", "永久保存"
            };
            
            // 初始化命令
            LoadDevicesCommand = new Command(async () => await LoadDevicesAsync());
            CoreAction.MonitoringViewModelLoadDevicesAsync += () => { LoadDevicesAsync(); };
            StartMonitoringCommand = new Command(async () => await StartMonitoringAsync());
            StopMonitoringCommand = new Command(async () => await StopMonitoringAsync());
            RefreshDataCommand = new Command(async () => await RefreshDataAsync());
            ClearAlertsCommand = new Command(() => ClearAlerts());
            ShowConfigurationCommand = new Command(async () => await ShowConfigurationAsync());
            ExportDataCommand = new Command(async () => await ExportDataAsync());
            
            // 监听属性变化以更新命令状态
            PropertyChanged += (s, e) =>
            {
                if (e.PropertyName == nameof(SelectedDevice) || e.PropertyName == nameof(IsMonitoring) || 
                    e.PropertyName == nameof(IsLoading))
                {
                    ((Command)StartMonitoringCommand).ChangeCanExecute();
                    ((Command)StopMonitoringCommand).ChangeCanExecute();
                    ((Command)RefreshDataCommand).ChangeCanExecute();
                }

                
                if (e.PropertyName == nameof(SelectedDevice))
                {
                    // 当选择设备变化时，只更新显示状态
                    _ = Task.Run(async () =>
                    {
                        await UpdateDeviceDisplayInfoAsync();
                        //MainThread.BeginInvokeOnMainThread(() => RefreshCommandStates());
                    });
                }

                if (e.PropertyName == nameof(RefreshInterval) && IsMonitoring)
                {
                    // 当刷新间隔变化时，重启自动刷新
                    StartAutoRefresh();
                }
            };
            
            // 注册后台更新任务，初始间隔为5秒，但默认不启用
            RegisterBackgroundUpdate(5, false);
        }

        #region Properties

        /// <summary>
        /// 设备列表
        /// </summary>
        public ObservableCollection<DeviceModels> Devices { get; }

        /// <summary>
        /// 实时数据列表
        /// </summary>
        public ObservableCollection<ExtendedRealTimeDataItem> RealTimeData { get; }

        /// <summary>
        /// 报警信息列表
        /// </summary>
        public ObservableCollection<Alert> Alerts { get; }

        /// <summary>
        /// 数据保存策略选项
        /// </summary>
        public ObservableCollection<string> DataRetentionOptions { get; }

        /// <summary>
        /// 是否正在加载
        /// </summary>
        [ObservableProperty]
        private bool _IsLoading;

        /// <summary>
        /// 是否正在监控
        /// </summary>
        bool _IsMonitoring = false;


        /// <summary>
        /// 是否正在监控
        /// </summary>
        public bool IsMonitoring
        {
            get => _IsMonitoring;
            set
            {
                _IsMonitoring = value;
                OnPropertyChanged();
                if (_IsMonitoring)
                {
                    MonitoringStatusText = "监控中...";
                    MonitoringStatusColor = Colors.Green;
                }
                else
                {
                    MonitoringStatusText = "未监控";
                    MonitoringStatusColor = Colors.Gray;
                } 
            }
        }

        /// <summary>
        /// 选中的设备
        /// </summary>
        DeviceModels _SelectedDevice;

        /// <summary>
        /// 选中的设备
        /// </summary>
        public DeviceModels SelectedDevice
        {
            get => _SelectedDevice;
            set {
                SetProperty(ref _SelectedDevice, value);
                
                if (SelectedDevice == null) DeviceConnectionStatus = "未选择设备";
                DeviceConnectionStatus = DeviceConnected ? "已连接" : "未连接";
            }
               //=> SetProperty(ref _selectedDevice, value);
        }
         
        /// <summary>
        /// 数据保存天数
        /// </summary>
        [ObservableProperty]
        int _DataRetentionDays;

        /// <summary>
        /// 刷新间隔（秒）
        /// </summary>
        [ObservableProperty]
        int _RefreshInterval;

        /// <summary>
        /// 监控状态文本
        /// </summary>
        [ObservableProperty]
        string _MonitoringStatusText;

        /// <summary>
        /// 监控状态颜色
        /// </summary>
        [ObservableProperty]
        Color _MonitoringStatusColor = Colors.Gray;

        /// <summary>
        /// 自动刷新是否启用 (使用基类机制)
        /// </summary>
        public bool AutoRefreshEnabled
        {
            get => IsMonitoring; // 简化实现，监控中即启用自动刷新
            set
            {
                if (value != IsMonitoring)
                {
                    if (value)
                    {
                        // 启用自动刷新即启动监控
                        _ = Task.Run(async () =>
                        {
                            if (StartMonitoringCommand.CanExecute(null))
                            {
                                await MainThread.InvokeOnMainThreadAsync(async () =>
                                {
                                    await ((Command)StartMonitoringCommand).ExecuteAsync(null);
                                });
                            }
                        });
                    }
                    else
                    {
                        // 禁用自动刷新即停止监控
                        _ = Task.Run(async () =>
                        {
                            if (StopMonitoringCommand.CanExecute(null))
                            {
                                await MainThread.InvokeOnMainThreadAsync(async () =>
                                {
                                    await ((Command)StopMonitoringCommand).ExecuteAsync(null);
                                });
                            }
                        });
                    }
                }
            }
        }


        /// <summary>
        /// 选中的数据保存策略
        /// </summary>
        [ObservableProperty]
        private string _SelectedDataRetentionOption = "30天";

        partial void OnSelectedDataRetentionOptionChanged(string value)
        {
            // 更新数据保存天数
            DataRetentionDays = value switch
            {
                "7天" => 7,
                "30天" => 30,
                "90天" => 90,
                "永久保存" => -1,
                _ => 30
            };
        }

        /// <summary>
        /// 设备连接状态
        /// </summary>
        [ObservableProperty]
        string _DeviceConnectionStatus;


        /// <summary>
        /// 设备连接状态颜色
        /// </summary>
        public Color DeviceConnectionStatusColor
        {
            get
            {
                if (SelectedDevice == null) return Colors.Gray;
                return DeviceConnected ? Colors.Green : Colors.Red;
            }
        }
        [ObservableProperty]
        private bool _DeviceConnected;
        /// <summary>
        /// 监控持续时间
        /// </summary>
        public string MonitoringDuration
        {
            get
            {
                if (!IsMonitoring) return "未监控";
                var duration = DateTime.Now - MonitoringStartTime;
                return $"{duration.Hours:D2}:{duration.Minutes:D2}:{duration.Seconds:D2}";
            }
        }

        [ObservableProperty]
        private DateTime _MonitoringStartTime;

        /// <summary>
        /// 最后更新时间
        /// </summary>
        [ObservableProperty]
        private DateTime _LastUpdateTime;

        /// <summary>
        /// 良好质量数据点数量
        /// </summary>
        public int GoodQualityCount => RealTimeData.Count(d => d.Quality == DataQuality.Good);

        /// <summary>
        /// 异常质量数据点数量
        /// </summary>
        public int BadQualityCount => RealTimeData.Count(d => d.Quality == DataQuality.Bad);

        /// <summary>
        /// 不确定质量数据点数量
        /// </summary>
        public int UncertainQualityCount => RealTimeData.Count(d => d.Quality == DataQuality.Uncertain);

        /// <summary>
        /// 是否有任何设备正在监控
        /// </summary>
        public bool HasAnyDeviceMonitoring => _deviceStates.Values.Any(state => state.IsMonitoring);

        /// <summary>
        /// 正在监控的设备数量
        /// </summary>
        public int MonitoringDeviceCount => _deviceStates.Values.Count(state => state.IsMonitoring);

        #endregion

        #region Commands

        /// <summary>
        /// 加载设备命令
        /// </summary>
        public ICommand LoadDevicesCommand { get; }

        /// <summary>
        /// 开始监控命令
        /// </summary>
        public ICommand StartMonitoringCommand { get; }

        /// <summary>
        /// 停止监控命令
        /// </summary>
        public ICommand StopMonitoringCommand { get; }

        /// <summary>
        /// 刷新数据命令
        /// </summary>
        public ICommand RefreshDataCommand { get; }

        /// <summary>
        /// 清除报警命令
        /// </summary>
        public ICommand ClearAlertsCommand { get; }

        /// <summary>
        /// 显示配置命令
        /// </summary>
        public ICommand ShowConfigurationCommand { get; }

        /// <summary>
        /// 导出数据命令
        /// </summary>
        public ICommand ExportDataCommand { get; }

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
                foreach (var device in devices.Where(d => d.Status == DeviceStatus.Online))
                {
                    Devices.Add(device);
                }
                
                // 如果当前选中的设备存在于新列表中，更新其状态
                if (SelectedDevice != null)
                {
                    var updatedDevice = Devices.FirstOrDefault(d => d.Id == SelectedDevice.Id);
                    if (updatedDevice != null)
                    {
                        SelectedDevice = updatedDevice; // 这会触发属性变化和命令状态更新
                    }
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
        /// 检查是否可以开始监控
        /// </summary>
        private bool CanStartMonitoring()
        {
            var canStart = !IsLoading && !IsMonitoring && SelectedDevice != null && SelectedDevice.Status == DeviceStatus.Online;
            System.Diagnostics.Debug.WriteLine($"CanStartMonitoring: {canStart}, IsLoading: {IsLoading}, IsMonitoring: {IsMonitoring}, SelectedDevice: {SelectedDevice?.Name}, Status: {SelectedDevice?.Status}");
            return canStart;
        }

        /// <summary>
        /// 检查是否可以停止监控
        /// </summary>
        private bool CanStopMonitoring()
        {
            return !IsLoading && IsMonitoring;
        }
         
        /// <summary>
        /// 开始监控
        /// </summary>
        private async Task StartMonitoringAsync()
        {
            if (!CanStartMonitoring()) return;

            try
            {
                IsLoading = true;
                
                // 为当前设备建立连接
                await EnsureDeviceConnectionAsync(SelectedDevice.Id);
                
                if (_monitoringService != null)
                {
                    // 先订阅数据更新事件，确保能接收到StartMonitoringAsync内部触发的事件
                    _monitoringService.DeviceDataChanged += OnDeviceDataChanged;
                    _monitoringService.DeviceStatusChanged += OnDeviceStatusChanged;
                    
                    // 使用真实的监控服务
                    bool TK = await _monitoringService.StartMonitoringAsync(SelectedDevice.Id);
                    if (TK)
                    {
                        IsMonitoring = true;
                    }
                    else
                    {
                        IsMonitoring = false;
                        // 如果启动失败，取消订阅事件
                        _monitoringService.DeviceDataChanged -= OnDeviceDataChanged;
                        _monitoringService.DeviceStatusChanged -= OnDeviceStatusChanged;
                        return;
                    }
                }
                else
                {
                    // 模拟监控数据
                    await SimulateMonitoringAsync();
                }
                
                IsMonitoring = true;
                MonitoringStartTime = DateTime.Now;
                LastUpdateTime = DateTime.Now;
                
                // 启动自动刷新
                if (AutoRefreshEnabled)
                {
                    StartAutoRefresh();
                }
                
                await ShowSuccessAsync("监控启动", $"已开始监控设备 '{SelectedDevice.Name}'");
            }
            catch (Exception ex)
            {
                await ShowErrorAsync("启动监控失败", ex.Message);
            }
            finally
            {
                IsLoading = false;
            }
        }

        /// <summary>
        /// 停止监控
        /// </summary>
        private async Task StopMonitoringAsync()
        {
            if (!CanStopMonitoring()) return;

            try
            {
                IsLoading = true;
                
                if (SelectedDevice != null)
                {
                    // 停止当前设备的监控
                    var deviceState = GetOrCreateDeviceState(SelectedDevice.Id);
                    deviceState.IsMonitoring = false;
                    deviceState.MonitoringStartTime = null;
                    
                    if (_monitoringService != null)
                    {
                        await _monitoringService.StopMonitoringAsync(SelectedDevice.Id);
                        
                        // 取消订阅事件
                        _monitoringService.DeviceDataChanged -= OnDeviceDataChanged;
                        _monitoringService.DeviceStatusChanged -= OnDeviceStatusChanged;
                    }
                }
                
                // 停止自动刷新（只针对当前设备）
                StopAutoRefresh();
                
                IsMonitoring = false;
                
                await ShowSuccessAsync("监控停止", $"设备 '{SelectedDevice?.Name}' 监控已停止");
            }
            catch (Exception ex)
            {
                await ShowErrorAsync("停止监控失败", ex.Message);
            }
            finally
            {
                IsLoading = false;
            }
        }

        /// <summary>
        /// 刷新数据
        /// </summary>
        private async Task RefreshDataAsync()
        {
            if (IsLoading || !IsMonitoring || SelectedDevice == null) 
            {
                System.Diagnostics.Debug.WriteLine($"跳过数据刷新 - IsLoading: {IsLoading}, IsMonitoring: {IsMonitoring}, SelectedDevice: {SelectedDevice?.Name}");
                return;
            }

            try
            {
                System.Diagnostics.Debug.WriteLine($"开始刷新设备 {SelectedDevice.Name} ({SelectedDevice.Id}) 的数据");
                IsLoading = true;
                
                if (_communicationProtocol != null && _communicationProtocol.IsConnected)
                {
                    System.Diagnostics.Debug.WriteLine("使用ModbusTCP读取实际数据");
                    // 使用ModbusTCP读取实际数据
                    await RefreshModbusDataAsync();
                }
                else if (_monitoringService != null)
                {
                    System.Diagnostics.Debug.WriteLine("使用监控服务获取实时数据");
                    // 获取最新的实时数据
                    var realTimeDataDict = await _monitoringService.GetRealTimeDataAsync(SelectedDevice.Id);
                    
                    System.Diagnostics.Debug.WriteLine($"从监控服务获取到 {realTimeDataDict.Count} 个数据点");
                    
                    RealTimeData.Clear();
                    foreach (var kvp in realTimeDataDict)
                    {
                        System.Diagnostics.Debug.WriteLine($"添加数据点: {kvp.Key} = {kvp.Value}");
                        RealTimeData.Add(new ExtendedRealTimeDataItem
                        {
                            Name = kvp.Key.ToString(),
                            Value = kvp.Value?.ToString() ?? "N/A",
                            Timestamp = DateTime.Now,
                            Quality = DB_Core.Models.Enums.DataQuality.Good
                        });
                    }
                }
                else
                {
                    System.Diagnostics.Debug.WriteLine("使用模拟数据刷新");
                    // 模拟刷新数据
                    await SimulateDataRefreshAsync();
                }
                
                LastUpdateTime = DateTime.Now;
                OnPropertyChanged(nameof(MonitoringDuration));
                UpdateQualityStatistics();
                
                System.Diagnostics.Debug.WriteLine("数据刷新完成");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"刷新数据失败: {ex.Message}");
                await ShowErrorAsync("刷新数据失败", ex.Message);
            }
            finally
            {
                IsLoading = false;
            }
        }

        /// <summary>
        /// 使用ModbusTCP刷新数据
        /// </summary>
        private async Task RefreshModbusDataAsync()
        {
            if (_communicationProtocol == null || !_communicationProtocol.IsConnected || SelectedDevice == null)
                return;

            try
            {
                // 获取设备的数据点配置
                var dataPoints = await _deviceService.GetDeviceDataPointsAsync(SelectedDevice.Id);
                
                // 按寄存器类型分组读取
                var holdingRegisterPoints = dataPoints.Where(dp => dp.FunctionType == FunctionType.ReadHoldingRegisters).ToList();
                var inputRegisterPoints = dataPoints.Where(dp => dp.FunctionType == FunctionType.ReadInputRegisters).ToList();
                var coilPoints = dataPoints.Where(dp => dp.FunctionType == FunctionType.ReadCoils).ToList();

                // 读取保持寄存器
                await ReadHoldingRegistersAsync(holdingRegisterPoints);
                
                // 读取输入寄存器
                await ReadInputRegistersAsync(inputRegisterPoints);
                
                // 读取线圈
                await ReadCoilsAsync(coilPoints);
            }
            catch (Exception ex)
            {
                // 添加读取失败的报警
                Alerts.Add(new Alert
                {
                    Id = Guid.NewGuid().ToString(),
                    DeviceId = SelectedDevice.Id,
                    Message = $"ModbusTCP数据读取失败: {ex.Message}",
                    Severity = AlertSeverity.Error,
                    TriggeredAt = DateTime.Now,
                    IsAcknowledged = false
                });
                
                throw; // 重新抛出异常以便上层处理
            }
        }

        /// <summary>
        /// 读取保持寄存器数据
        /// </summary>
        private async Task ReadHoldingRegistersAsync(List<DataPoint> dataPoints)
        {
            if (!dataPoints.Any()) return;

            try
            {
                // 按地址分组，优化读取效率
                var addressGroups = GroupDataPointsByAddress(dataPoints);
                
                foreach (var group in addressGroups)
                {
                    var startAddress = group.Key;
                    var count = group.Value.Count;
                    
                    // 读取寄存器数据
                    var result = await _communicationProtocol.ReadAsync(startAddress, CommunicationLibrary.Enums.DataType.Int16);
                    if (!result.IsSuccess)
                    {
                        System.Diagnostics.Debug.WriteLine($"读取保持寄存器失败: {result.ErrorMessage}");
                        continue;
                    }
                    var values = new ushort[] { (ushort)result.Value };
                    
                    // 更新数据点值
                    for (int i = 0; i < Math.Min(values.Length, group.Value.Count); i++)
                    {
                        var dataPoint = group.Value[i];
                        var rawValue = values[i];
                        var convertedValue = ConvertRawValue(rawValue, dataPoint);
                        
                        UpdateRealTimeDataItem(dataPoint, convertedValue, DataQuality.Good);
                    }
                }
            }
            catch (Exception ex)
            {
                // 标记相关数据点为异常质量
                foreach (var dataPoint in dataPoints)
                {
                    UpdateRealTimeDataItem(dataPoint, "读取失败", DataQuality.Bad);
                }
                throw;
            }
        }

        /// <summary>
        /// 读取输入寄存器数据
        /// </summary>
        private async Task ReadInputRegistersAsync(List<DataPoint> dataPoints)
        {
            if (!dataPoints.Any()) return;

            try
            {
                var addressGroups = GroupDataPointsByAddress(dataPoints);
                
                foreach (var group in addressGroups)
                {
                    var startAddress = group.Key;
                    var count = group.Value.Count;
                    
                    var result = await _communicationProtocol.ReadAsync(startAddress, CommunicationLibrary.Enums.DataType.Int16);
                    if (!result.IsSuccess)
                    {
                        System.Diagnostics.Debug.WriteLine($"读取输入寄存器失败: {result.ErrorMessage}");
                        continue;
                    }
                    var values = new ushort[] { (ushort)result.Value };
                    
                    for (int i = 0; i < Math.Min(values.Length, group.Value.Count); i++)
                    {
                        var dataPoint = group.Value[i];
                        var rawValue = values[i];
                        var convertedValue = ConvertRawValue(rawValue, dataPoint);
                        
                        UpdateRealTimeDataItem(dataPoint, convertedValue, DataQuality.Good);
                    }
                }
            }
            catch (Exception ex)
            {
                foreach (var dataPoint in dataPoints)
                {
                    UpdateRealTimeDataItem(dataPoint, "读取失败", DataQuality.Bad);
                }
                throw;
            }
        }

        /// <summary>
        /// 读取线圈数据
        /// </summary>
        private async Task ReadCoilsAsync(List<DataPoint> dataPoints)
        {
            if (!dataPoints.Any()) return;

            try
            {
                var addressGroups = GroupDataPointsByAddress(dataPoints);
                
                foreach (var group in addressGroups)
                {
                    var startAddress = group.Key;
                    var count = group.Value.Count;
                    
                    var result = await _communicationProtocol.ReadAsync(startAddress, CommunicationLibrary.Enums.DataType.Boolean);
                    if (!result.IsSuccess)
                    {
                        System.Diagnostics.Debug.WriteLine($"读取线圈失败: {result.ErrorMessage}");
                        continue;
                    }
                    var values = new bool[] { (bool)result.Value };
                    
                    for (int i = 0; i < Math.Min(values.Length, group.Value.Count); i++)
                    {
                        var dataPoint = group.Value[i];
                        var boolValue = values[i];
                        
                        UpdateRealTimeDataItem(dataPoint, boolValue.ToString(), DataQuality.Good);
                    }
                }
            }
            catch (Exception ex)
            {
                foreach (var dataPoint in dataPoints)
                {
                    UpdateRealTimeDataItem(dataPoint, "读取失败", DataQuality.Bad);
                }
                throw;
            }
        }

        /// <summary>
        /// 按地址分组数据点，优化读取效率
        /// </summary>
        private Dictionary<int, List<DataPoint>> GroupDataPointsByAddress(List<DataPoint> dataPoints)
        {
            var groups = new Dictionary<int, List<DataPoint>>();
            
            foreach (var dataPoint in dataPoints.OrderBy(dp => dp.Address))
            {
                var address = dataPoint.Address;
                if (!groups.ContainsKey(address))
                {
                    groups[address] = new List<DataPoint>();
                }
                groups[address].Add(dataPoint);
            }
            
            return groups;
        }

        /// <summary>
        /// 转换原始值
        /// </summary>
        private string ConvertRawValue(ushort rawValue, DataPoint dataPoint)
        {
            try
            {
                return dataPoint.DataType switch
                {
                    DataType.Boolean => (rawValue != 0).ToString(),
                    DataType.Int16 => ((short)rawValue).ToString(),
                    DataType.Int32 => rawValue.ToString(),
                    DataType.Float => rawValue.ToString("F2"),
                    DataType.Double => rawValue.ToString("F3"),
                    DataType.String => rawValue.ToString(),
                    _ => rawValue.ToString()
                };
            }
            catch
            {
                return rawValue.ToString();
            }
        }

        /// <summary>
        /// 更新实时数据项
        /// </summary>
        private void UpdateRealTimeDataItem(DataPoint dataPoint, string value, DataQuality quality)
        {
            var existingItem = RealTimeData.FirstOrDefault(rd => rd.DataPointId == dataPoint.Id);
            
            if (existingItem != null)
            {
                // 更新现有项
                existingItem.SetNewValue(value);
                existingItem.Quality = quality;
                existingItem.Timestamp = DateTime.Now;
            }
            else
            {
                // 添加新项
                var newItem = new ExtendedRealTimeDataItem
                {
                    DeviceId = SelectedDevice.Id,
                    DataPointId = dataPoint.Id,
                    Name = dataPoint.Name,
                    Value = value,
                    Unit = dataPoint.Unit,
                    Timestamp = DateTime.Now,
                    Quality = quality
                };
                
                newItem.UpdateTrend();
                RealTimeData.Add(newItem);
            }
        }

        /// <summary>
        /// 清除报警
        /// </summary>
        private void ClearAlerts()
        {
            Alerts.Clear();
        }

        /// <summary>
        /// 显示配置对话框
        /// </summary>
        private async Task ShowConfigurationAsync()
        {
            try
            {
                await Shell.Current.GoToAsync("MonitoringConfiguration");
            }
            catch (Exception ex)
            {
                // 如果导航失败，显示简单的配置选项
                var result = await Application.Current.MainPage.DisplayActionSheet(
                    "监控配置", 
                    "取消", 
                    null, 
                    "数据保存策略", 
                    "刷新间隔设置", 
                    "报警设置");

                switch (result)
                {
                    case "数据保存策略":
                        await ShowDataRetentionConfigAsync();
                        break;
                    case "刷新间隔设置":
                        await ShowRefreshIntervalConfigAsync();
                        break;
                    case "报警设置":
                        await ShowAlertConfigAsync();
                        break;
                }
            }
        }

        /// <summary>
        /// 显示数据保存策略配置
        /// </summary>
        private async Task ShowDataRetentionConfigAsync()
        {
            var result = await Application.Current.MainPage.DisplayActionSheet(
                "选择数据保存策略", 
                "取消", 
                null, 
                "7天", "30天", "90天", "永久保存");

            if (!string.IsNullOrEmpty(result) && result != "取消")
            {
                SelectedDataRetentionOption = result;
                await ShowSuccessAsync("配置更新", $"数据保存策略已设置为: {result}");
            }
        }

        /// <summary>
        /// 显示刷新间隔配置
        /// </summary>
        private async Task ShowRefreshIntervalConfigAsync()
        {
            var result = await Application.Current.MainPage.DisplayPromptAsync(
                "刷新间隔设置", 
                "请输入刷新间隔（秒）:", 
                "确定", 
                "取消", 
                RefreshInterval.ToString(), 
                keyboard: Keyboard.Numeric);

            if (!string.IsNullOrEmpty(result) && int.TryParse(result, out int interval) && interval > 0)
            {
                RefreshInterval = interval;
                await ShowSuccessAsync("配置更新", $"刷新间隔已设置为: {interval}秒");
            }
        }

        /// <summary>
        /// 显示报警配置
        /// </summary>
        private async Task ShowAlertConfigAsync()
        {
            await Application.Current.MainPage.DisplayAlert(
                "报警设置", 
                "报警配置功能将在后续版本中提供", 
                "确定");
        }

        /// <summary>
        /// 导出数据
        /// </summary>
        private async Task ExportDataAsync()
        {
            if (RealTimeData.Count == 0)
            {
                await ShowErrorAsync("导出失败", "没有可导出的数据");
                return;
            }

            try
            {
                var result = await Application.Current.MainPage.DisplayActionSheet(
                    "选择导出格式", 
                    "取消", 
                    null, 
                    "CSV格式", 
                    "JSON格式", 
                    "文本格式");

                if (string.IsNullOrEmpty(result) || result == "取消")
                    return;

                string exportData = result switch
                {
                    "CSV格式" => GenerateCsvData(),
                    "JSON格式" => GenerateJsonData(),
                    "文本格式" => GenerateTextData(),
                    _ => GenerateCsvData()
                };

                // 在实际应用中，这里应该保存到文件或分享
                // 现在只是显示数据预览
                await Application.Current.MainPage.DisplayAlert(
                    "导出预览", 
                    $"导出格式: {result}\n\n数据预览:\n{exportData.Substring(0, Math.Min(200, exportData.Length))}...", 
                    "确定");

                await ShowSuccessAsync("导出成功", $"已生成 {result} 格式的数据，包含 {RealTimeData.Count} 条记录");
            }
            catch (Exception ex)
            {
                await ShowErrorAsync("导出失败", ex.Message);
            }
        }

        /// <summary>
        /// 生成CSV格式数据
        /// </summary>
        private string GenerateCsvData()
        {
            var csv = "设备ID,数据点ID,数据点名称,数值,单位,时间戳,数据质量\n";
            foreach (var data in RealTimeData)
            {
                csv += $"{data.DeviceId},{data.DataPointId},{data.Name},{data.Value},{data.Unit},{data.Timestamp:yyyy-MM-dd HH:mm:ss},{data.Quality}\n";
            }
            return csv;
        }

        /// <summary>
        /// 生成JSON格式数据
        /// </summary>
        private string GenerateJsonData()
        {
            var json = "[\n";
            for (int i = 0; i < RealTimeData.Count; i++)
            {
                var data = RealTimeData[i];
                json += $"  {{\n";
                json += $"    \"DeviceId\": {data.DeviceId},\n";
                json += $"    \"DataPointId\": {data.DataPointId},\n";
                json += $"    \"Name\": \"{data.Name}\",\n";
                json += $"    \"Value\": \"{data.Value}\",\n";
                json += $"    \"Unit\": \"{data.Unit}\",\n";
                json += $"    \"Timestamp\": \"{data.Timestamp:yyyy-MM-dd HH:mm:ss}\",\n";
                json += $"    \"Quality\": \"{data.Quality}\"\n";
                json += $"  }}{(i < RealTimeData.Count - 1 ? "," : "")}\n";
            }
            json += "]";
            return json;
        }

        /// <summary>
        /// 生成文本格式数据
        /// </summary>
        private string GenerateTextData()
        {
            var text = $"实时监控数据导出\n";
            text += $"导出时间: {DateTime.Now:yyyy-MM-dd HH:mm:ss}\n";
            text += $"设备: {SelectedDevice?.Name ?? "未知"}\n";
            text += $"数据点数量: {RealTimeData.Count}\n";
            text += new string('=', 50) + "\n\n";

            foreach (var data in RealTimeData)
            {
                text += $"数据点: {data.Name}\n";
                text += $"  数值: {data.Value} {data.Unit}\n";
                text += $"  时间: {data.Timestamp:yyyy-MM-dd HH:mm:ss}\n";
                text += $"  质量: {data.Quality}\n";
                text += new string('-', 30) + "\n";
            }

            return text;
        }
         

        /// <summary>
        /// 获取设备状态显示文本
        /// </summary>
        public string GetDeviceStatusText(DeviceStatus status)
        {
            return status switch
            {
                DeviceStatus.Online => "在线",
                DeviceStatus.Offline => "离线",
                DeviceStatus.Error => "错误",
                DeviceStatus.Maintenance => "维护中",
                _ => "未知"
            };
        }

        /// <summary>
        /// 获取数据质量显示文本
        /// </summary>
        public string GetDataQualityText(DataQuality quality)
        {
            return quality switch
            {
                DataQuality.Good => "良好",
                DataQuality.Bad => "异常",
                DataQuality.Uncertain => "不确定",
                _ => "未知"
            };
        }

        /// <summary>
        /// 获取数据质量颜色
        /// </summary>
        public Color GetDataQualityColor(DataQuality quality)
        {
            return quality switch
            {
                DataQuality.Good => Colors.Green,
                DataQuality.Bad => Colors.Red,
                DataQuality.Uncertain => Colors.Orange,
                _ => Colors.Gray
            };
        }

        /// <summary>
        /// 获取报警严重程度显示文本
        /// </summary>
        public string GetAlertSeverityText(AlertSeverity severity)
        {
            return severity switch
            {
                AlertSeverity.Info => "信息",
                AlertSeverity.Warning => "警告",
                AlertSeverity.Error => "错误",
                AlertSeverity.Critical => "严重",
                _ => "未知"
            };
        }

        /// <summary>
        /// 获取报警严重程度颜色
        /// </summary>
        public Color GetAlertSeverityColor(AlertSeverity severity)
        {
            return severity switch
            {
                AlertSeverity.Info => Colors.Blue,
                AlertSeverity.Warning => Colors.Orange,
                AlertSeverity.Error => Colors.Red,
                AlertSeverity.Critical => Colors.DarkRed,
                _ => Colors.Gray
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

        /// <summary>
        /// 更新设备显示信息
        /// </summary>
        private async Task UpdateDeviceDisplayInfoAsync()
        {
            if (SelectedDevice == null) return;

            try
            {
                // 先保存当前设备状态（如果有的话）
                SaveCurrentDeviceState();
                
                // 获取或创建新设备状态
                var deviceState = GetOrCreateDeviceState(SelectedDevice.Id);
                
                // 更新当前显示的数据
                RealTimeData.Clear();
                foreach (var item in deviceState.RealTimeData)
                {
                    RealTimeData.Add(item);
                }
                
                Alerts.Clear();
                foreach (var alert in deviceState.Alerts)
                {
                    Alerts.Add(alert);
                }
                
                // 更新监控状态
                IsMonitoring = deviceState.IsMonitoring;
                DeviceConnected = deviceState.IsConnected;
                LastUpdateTime = deviceState.LastUpdateTime;
                
                if (deviceState.MonitoringStartTime.HasValue)
                {
                    MonitoringStartTime = deviceState.MonitoringStartTime.Value;
                }
                
                // 切换到对应的Modbus连接
                if (_deviceConnections.ContainsKey(SelectedDevice.Id))
                {
                    _communicationProtocol = _deviceConnections[SelectedDevice.Id];
                }
                
                // 通知UI更新 (这些现在由后台更新机制处理，不再需要手动通知)
                OnPropertyChanged(nameof(DeviceConnectionStatus));
                OnPropertyChanged(nameof(MonitoringStatusColor));
                OnPropertyChanged(nameof(LastUpdateTime));
                OnPropertyChanged(nameof(MonitoringDuration));
                UpdateQualityStatistics();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"更新设备显示信息失败: {ex.Message}");
            }
        }

        /// <summary>
        /// 获取或创建设备状态
        /// </summary>
        private DeviceMonitoringState GetOrCreateDeviceState(int deviceId)
        {
            if (!_deviceStates.ContainsKey(deviceId))
            {
                _deviceStates[deviceId] = new DeviceMonitoringState
                {
                    IsMonitoring = false,
                    IsConnected = false,
                    LastUpdateTime = DateTime.Now
                };
            }
            return _deviceStates[deviceId];
        }

        /// <summary>
        /// 保存当前设备状态
        /// </summary>
        private void SaveCurrentDeviceState()
        {
            if (SelectedDevice == null) return;

            var deviceState = GetOrCreateDeviceState(SelectedDevice.Id);
            deviceState.IsMonitoring = IsMonitoring;
            deviceState.IsConnected = DeviceConnected;
            deviceState.LastUpdateTime = LastUpdateTime;
            
            if (IsMonitoring)
            {
                deviceState.MonitoringStartTime = MonitoringStartTime;
            }
            
            // 保存当前数据
            deviceState.RealTimeData.Clear();
            foreach (var item in RealTimeData)
            {
                deviceState.RealTimeData.Add(item);
            }
            
            deviceState.Alerts.Clear();
            foreach (var alert in Alerts)
            {
                deviceState.Alerts.Add(alert);
            }
        }

        /// <summary>
        /// 停止所有设备监控
        /// </summary>
        private async Task StopAllDeviceMonitoringAsync()
        {
            try
            {
                // 保存当前设备状态
                SaveCurrentDeviceState();
                
                // 停止所有设备的监控
                foreach (var kvp in _deviceStates.ToList())
                {
                    var deviceId = kvp.Key;
                    var deviceState = kvp.Value;
                    
                    if (deviceState.IsMonitoring)
                    {
                        deviceState.IsMonitoring = false;
                        deviceState.MonitoringStartTime = null;
                        
                        // 如果有监控服务，停止该设备的监控
                        if (_monitoringService != null)
                        {
                            await _monitoringService.StopMonitoringAsync(deviceId);
                        }
                    }
                }
                
                // 停止自动刷新
                StopAutoRefresh();
                
                // 更新当前UI状态
                IsMonitoring = false;
                OnPropertyChanged(nameof(IsMonitoring));
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"停止所有设备监控失败: {ex.Message}");
            }
        }

        /// <summary>
        /// 确保设备连接
        /// </summary>
        private async Task EnsureDeviceConnectionAsync(int deviceId)
        {
            var device = Devices.FirstOrDefault(d => d.Id == deviceId);
            if (device == null) return;

            // 如果已有连接，直接使用
            if (_deviceConnections.ContainsKey(deviceId))
            {
                _communicationProtocol = _deviceConnections[deviceId];
                await CheckDeviceConnectionAsync();
                return;
            }

            // 创建新连接
            await InitializeModbusConnectionForDeviceAsync(device);
        }

        /// <summary>
        /// 为特定设备初始化Modbus连接
        /// </summary>
        private async Task InitializeModbusConnectionForDeviceAsync(DeviceModels device)
        {
            try
            {
                if (_protocolFactory == null)
                {
                    System.Diagnostics.Debug.WriteLine("协议工厂未初始化");
                    return;
                }

                // 创建新的协议实例
                var protocol = _protocolFactory.CreateProtocol("ModbusTCP");
                
                // 解析并构建配置
                var config = CreateModbusTcpConfig(device.ConnectionConfig);
                var configJson = JsonSerializer.Serialize(config);
                
                // 初始化协议
                var initResult = await protocol.InitializeAsync(configJson);
                if (!initResult)
                {
                    System.Diagnostics.Debug.WriteLine($"设备 {device.Id} 协议初始化失败");
                    return;
                }
                
                // 订阅连接状态变化事件
                protocol.ConnectionStatusChanged += (sender, e) => 
                {
                    try
                    {
                        OnProtocolConnectionStatusChanged(device.Id, e.IsConnected);
                    }
                    catch (Exception ex)
                    {
                        System.Diagnostics.Debug.WriteLine($"处理协议状态变化事件失败: {ex.Message}");
                    }
                };
                
                // 保存连接
                _deviceConnections[device.Id] = protocol;
                
                // 如果是当前选中设备，设置为当前服务
                if (SelectedDevice?.Id == device.Id)
                {
                    _communicationProtocol = protocol;
                    await CheckDeviceConnectionAsync();
                }
            }
            catch (Exception ex)
            {
                await ShowErrorAsync("初始化通信连接失败", ex.Message);
            }
        }

        /// <summary>
        /// 初始化通信连接（保留原方法兼容性）
        /// </summary>
        private async Task InitializeModbusConnectionAsync()
        {
            if (SelectedDevice == null) return;

            try
            {
                await InitializeModbusConnectionForDeviceAsync(SelectedDevice);
            }
            catch (Exception ex)
            {
                await ShowErrorAsync("初始化通信连接失败", ex.Message);
            }
        }

        /// <summary>
        /// 创建ModbusTCP配置
        /// </summary>
        private ModbusTcpConfig CreateModbusTcpConfig(string connectionConfig)
        {
            var config = new ModbusTcpConfig
            {
                IpAddress = "127.0.0.1",
                Port = 502,
                SlaveAddress = 1,
                ReceiveTimeout = 5000,
                ConnectTimeout = 5000,
                MaxReconnectAttempts = 3,
                ReconnectInterval = 3000,
                ByteOrder = ModbusByteOrder.ABCD
            };

            if (!string.IsNullOrWhiteSpace(connectionConfig))
            {
                try
                {
                    var configDict = JsonSerializer.Deserialize<Dictionary<string, object>>(connectionConfig);
                    if (configDict != null)
                    {
                        if (configDict.ContainsKey("IpAddress"))
                            config.IpAddress = configDict["IpAddress"].ToString();
                        
                        if (configDict.ContainsKey("Port") && int.TryParse(configDict["Port"].ToString(), out int port))
                            config.Port = port;
                        
                        if (configDict.ContainsKey("SlaveAddress") && byte.TryParse(configDict["SlaveAddress"].ToString(), out byte slaveAddr))
                            config.SlaveAddress = slaveAddr;
                        
                        if (configDict.ContainsKey("Timeout") && int.TryParse(configDict["Timeout"].ToString(), out int timeout))
                            config.ReceiveTimeout = timeout;
                    }
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"解析连接配置失败: {ex.Message}");
                }
            }

            return config;
        }

        /// <summary>
        /// 协议连接状态变化处理
        /// </summary>
        private void OnProtocolConnectionStatusChanged(int deviceId, bool isConnected)
        {
            try
            {
                MainThread.BeginInvokeOnMainThread(() =>
                {
                    try
                    {
                        // 更新设备状态
                        var deviceState = GetOrCreateDeviceState(deviceId);
                        deviceState.IsConnected = isConnected;

                        // 如果是当前选中设备，更新UI状态
                        if (SelectedDevice?.Id == deviceId)
                        {
                            IsMonitoring = isConnected;
                            //IsConnected = isConnected;
                            //OnPropertyChanged(nameof(IsConnected));
                            //OnPropertyChanged(nameof(ConnectionStatusText));
                        }

                        System.Diagnostics.Debug.WriteLine($"设备 {deviceId} 连接状态变化: {isConnected}");
                    }
                    catch (Exception ex)
                    {
                        System.Diagnostics.Debug.WriteLine($"更新设备连接状态失败: {ex.Message}");
                    }
                });
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"处理协议连接状态变化失败: {ex.Message}");
            }
        }

        /// <summary>
        /// Modbus连接状态变化处理（保留兼容性）
        /// </summary>
        private void OnModbusStatusChanged(int deviceId, SocketStatus status)
        {
            try
            {
                // 使用MainThread.BeginInvokeOnMainThread而不是Device.BeginInvokeOnMainThread
                MainThread.BeginInvokeOnMainThread(() =>
                {
                    try
                    {
                        // 更新设备状态
                        var deviceState = GetOrCreateDeviceState(deviceId);
                        deviceState.IsConnected = status == SocketStatus.Connected;
                        
                        // 如果是当前选中设备，更新UI
                        if (SelectedDevice?.Id == deviceId)
                        {
                            DeviceConnected = status == SocketStatus.Connected;
                            OnPropertyChanged(nameof(DeviceConnectionStatus));
                            OnPropertyChanged(nameof(DeviceConnectionStatusColor));
                        }   
                        
                        // 添加状态变化日志
                        var message = status switch
                        {
                            SocketStatus.Connecting => "正在连接设备...",
                            SocketStatus.Connected => "设备连接成功",
                            SocketStatus.Normal => "设备连接断开",
                            _ => $"设备状态变化: {status}"
                        };
                        
                        if (status != SocketStatus.Connected)
                        {
                            Alerts.Add(new Alert
                            {
                                Id = Guid.NewGuid().ToString(),
                                DeviceId = SelectedDevice?.Id ?? 0,
                                Message = message,
                                Severity = status == SocketStatus.Connected ? AlertSeverity.Info : AlertSeverity.Warning,
                                TriggeredAt = DateTime.Now,
                                IsAcknowledged = false
                            });
                        }
                    }
                    catch (Exception ex)
                    {
                        System.Diagnostics.Debug.WriteLine($"UI更新失败: {ex.Message}");
                    }
                });
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"处理Modbus状态变化失败: {ex.Message}");
            }
        }

        /// <summary>
        /// 检查设备连接状态
        /// </summary>
        private async Task CheckDeviceConnectionAsync()
        {
            if (SelectedDevice == null) return;

            try
            {
                // 解析连接配置获取IP地址和端口
                string ipAddress = null;
                int port = 502; // 默认Modbus TCP端口
                
                if (!string.IsNullOrWhiteSpace(SelectedDevice.ConnectionConfig))
                {
                    try
                    {
                        var config = JsonSerializer.Deserialize<Dictionary<string, object>>(SelectedDevice.ConnectionConfig);
                        if (config != null)
                        {
                            if (config.ContainsKey("IpAddress"))
                            {
                                ipAddress = config["IpAddress"]?.ToString();
                            }
                            if (config.ContainsKey("Port") && int.TryParse(config["Port"].ToString(), out int parsedPort))
                            {
                                port = parsedPort;
                            }
                        }
                    }
                    catch (Exception parseEx)
                    {
                        System.Diagnostics.Debug.WriteLine($"解析连接配置失败: {parseEx.Message}");
                        // 继续使用默认值
                    }
                }

                if (_communicationProtocol != null && !string.IsNullOrEmpty(ipAddress))
                {
                    // 使用通信协议检查连接状态
                    DeviceConnected = await _communicationProtocol.ConnectAsync();
                }
                else if (_monitoringService != null)
                {
                    // 使用监控服务检查连接状态
                    DeviceConnected = SelectedDevice.Status == DeviceStatus.Online;
                }
                else
                {
                    // 模拟连接检查
                    await Task.Delay(500);
                    DeviceConnected = SelectedDevice.Status == DeviceStatus.Online;
                }
                
                MainThread.BeginInvokeOnMainThread(() =>
                {
                    OnPropertyChanged(nameof(DeviceConnectionStatus));
                    OnPropertyChanged(nameof(DeviceConnectionStatusColor));
                });
            }
            catch (Exception ex)
            {
                DeviceConnected = false;
                MainThread.BeginInvokeOnMainThread(() =>
                {
                    OnPropertyChanged(nameof(DeviceConnectionStatus));
                    OnPropertyChanged(nameof(DeviceConnectionStatusColor));
                });
                
                // 添加连接失败报警
                Alerts.Add(new Alert
                {
                    Id = Guid.NewGuid().ToString(),
                    DeviceId = SelectedDevice.Id,
                    Message = $"设备连接检查失败: {ex.Message}",
                    Severity = AlertSeverity.Error,
                    TriggeredAt = DateTime.Now,
                    IsAcknowledged = false
                });
            }
        }

        /// <summary>
        /// 启动自动刷新
        /// </summary>
        private void StartAutoRefresh()
        {
            // 使用GlobalBackgroundUpdateService替代原有的Timer实现
            if (RefreshInterval > 0)
            {
                UpdateBackgroundInterval(RefreshInterval); // 更新刷新间隔
                SetBackgroundUpdateEnabled(true); // 启用后台更新
            }
        }

        /// <summary>
        /// 停止自动刷新
        /// </summary>
        private void StopAutoRefresh()
        {
            // 使用GlobalBackgroundUpdateService替代原有的Timer实现
            SetBackgroundUpdateEnabled(false); // 禁用后台更新
        }

        /// <summary>
        /// 后台更新方法实现
        /// </summary>
        protected override async Task OnBackgroundUpdateAsync()
        {
            // 在后台线程执行数据刷新
            if (IsMonitoring && !IsLoading)
            {
                await RefreshDataAsync();
            }
        }

        /// <summary>
        /// 模拟监控数据
        /// </summary>
        private async Task SimulateMonitoringAsync()
        {
            await Task.Delay(1000); // 模拟启动延迟
            
            // 模拟一些实时数据
            var random = new Random();
            var dataPoints = await _deviceService.GetDeviceDataPointsAsync(SelectedDevice.Id);
            
            RealTimeData.Clear();
            foreach (var dataPoint in dataPoints.Take(5)) // 只显示前5个数据点
            {
                var value = dataPoint.DataType switch
                {
                    DataType.Boolean => random.Next(0, 2) == 1 ? "true" : "false",
                    DataType.Int16 => random.Next(0, 1000).ToString(),
                    DataType.Int32 => random.Next(0, 100000).ToString(),
                    DataType.Float => (random.NextDouble() * 100).ToString("F2"),
                    DataType.Double => (random.NextDouble() * 1000).ToString("F3"),
                    DataType.String => $"Status_{random.Next(1, 10)}",
                    _ => "0"
                };
                
                var realTimeItem = new ExtendedRealTimeDataItem
                {
                    DeviceId = SelectedDevice.Id,
                    DataPointId = dataPoint.Id,
                    Name = dataPoint.Name,
                    Value = value,
                    Unit = dataPoint.Unit,
                    Timestamp = DateTime.Now,
                    Quality = DataQuality.Good
                };
                
                // 初始化趋势
                realTimeItem.UpdateTrend();
                
                RealTimeData.Add(realTimeItem);
            }
            
            // 模拟一些数据质量变化
            if (RealTimeData.Count > 0)
            {
                var randomData = RealTimeData[random.Next(RealTimeData.Count)];
                if (random.Next(0, 10) == 0) // 10%概率设置为异常质量
                {
                    randomData.Quality = DataQuality.Bad;
                }
                else if (random.Next(0, 20) == 0) // 5%概率设置为不确定质量
                {
                    randomData.Quality = DataQuality.Uncertain;
                }
            }
            
            // 模拟一个报警
            //if (random.Next(0, 3) == 0) // 33%概率生成报警
            //{
            //    Alerts.Add(new Alert
            //    {
            //        Id = (Alerts.Count + 1).ToString(),
            //        DeviceId = SelectedDevice.Id,
            //        Message = "温度超过阈值",
            //        Severity = AlertSeverity.Warning,
            //        TriggeredAt = DateTime.Now,
            //        IsAcknowledged = false
            //    });
            //}
            
            UpdateQualityStatistics();
        }

        /// <summary>
        /// 模拟数据刷新
        /// </summary>
        private async Task SimulateDataRefreshAsync()
        {
            await Task.Delay(500); // 模拟网络延迟
            
            var random = new Random();
            
            // 更新现有数据的值
            foreach (var data in RealTimeData)
            {
                var dataPoint = (await _deviceService.GetDeviceDataPointsAsync(SelectedDevice.Id))
                    .FirstOrDefault(dp => dp.Id == data.DataPointId);
                
                if (dataPoint != null)
                {
                    var newValue = dataPoint.DataType switch
                    {
                        DataType.Boolean => random.Next(0, 2) == 1 ? "true" : "false",
                        DataType.Int16 => random.Next(0, 1000).ToString(),
                        DataType.Int32 => random.Next(0, 100000).ToString(),
                        DataType.Float => (random.NextDouble() * 100).ToString("F2"),
                        DataType.Double => (random.NextDouble() * 1000).ToString("F3"),
                        DataType.String => $"Status_{random.Next(1, 10)}",
                        _ => "0"
                    };
                    
                    // 使用扩展方法更新值和趋势
                    data.SetNewValue(newValue);
                    
                    // 随机改变数据质量
                    if (random.Next(0, 50) == 0) // 2%概率改变质量
                    {
                        data.Quality = random.Next(0, 3) switch
                        {
                            0 => DataQuality.Good,
                            1 => DataQuality.Bad,
                            _ => DataQuality.Uncertain
                        };
                    }
                }
            }
            
            UpdateQualityStatistics();
        }

        /// <summary>
        /// 更新质量统计
        /// </summary>
        private void UpdateQualityStatistics()
        {
            OnPropertyChanged(nameof(GoodQualityCount));
            OnPropertyChanged(nameof(BadQualityCount));
            OnPropertyChanged(nameof(UncertainQualityCount));
        }
         
        /// <summary>
        /// 释放资源
        /// </summary>
        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        /// <summary>
        /// 释放资源
        /// </summary>
        /// <param name="disposing">是否释放托管资源</param>
        protected virtual void Dispose(bool disposing)
        {
            if (!_disposed)
            {
                if (disposing)
                {
                    // 程序关闭时停止所有设备监控
                    _ = Task.Run(async () => await StopAllDeviceMonitoringAsync());
                    
                    // 释放托管资源
                    StopAutoRefresh(); // 现在会调用基类的禁用方法
                    
                    // 取消监控服务事件订阅
                    if (_monitoringService != null)
                    {
                        _monitoringService.DeviceDataChanged -= OnDeviceDataChanged;
                        _monitoringService.DeviceStatusChanged -= OnDeviceStatusChanged;
                    }
                    
                    // 释放所有设备连接
                    foreach (var connection in _deviceConnections.Values)
                    {
                        connection?.Dispose();
                    }
                    _deviceConnections.Clear();
                    
                    _communicationProtocol?.Dispose();
                }
                _disposed = true;
            }
        }

        /// <summary>
        /// 析构函数
        /// </summary>
        ~MonitoringViewModel()
        {
            Dispose(false);
        }

        /// <summary>
        /// Modbus连接状态变化事件处理器
        /// </summary>
        /// <param name="status">连接状态</param>
        private void OnModbusStatusChanged(SocketStatus status)
        {
            try
            {
                // 使用MainThread.BeginInvokeOnMainThread而不是Device.BeginInvokeOnMainThread
                MainThread.BeginInvokeOnMainThread(() =>
                {
                    try
                    {
                        DeviceConnected = status == SocketStatus.Connected;
                        
                        // 根据连接状态更新UI或执行其他操作
                        switch (status)
                        {
                            case SocketStatus.Connected:
                                // 连接成功，可以开始数据读取
                                break;
                            case SocketStatus.Connecting:
                                // 正在连接中
                                break;
                            case SocketStatus.Normal:
                                // 连接断开
                                if (IsMonitoring)
                                {
                                    // 如果正在监控中连接断开，添加报警
                                    Alerts.Add(new Alert
                                    {
                                        Id = Guid.NewGuid().ToString(),
                                        DeviceId = SelectedDevice?.Id ?? 0,
                                        Message = "设备连接已断开",
                                        Severity = AlertSeverity.Warning,
                                        TriggeredAt = DateTime.Now,
                                        IsAcknowledged = false
                                    });
                                }
                                break;
                        }
                    }
                    catch (Exception ex)
                    {
                        System.Diagnostics.Debug.WriteLine($"UI更新失败: {ex.Message}");
                    }
                });
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"处理Modbus状态变化失败: {ex.Message}");
            }
        }

        /// <summary>
        /// 处理设备数据变化事件
        /// </summary>
        /// <param name="sender">事件发送者</param>
        /// <param name="e">事件参数</param>
        private void OnDeviceDataChanged(object sender, DB_Core.Models.Events.DeviceDataChangedEventArgs e)
        {
            try
            {
                // 确保在主线程上更新UI
                MainThread.BeginInvokeOnMainThread(() =>
                {
                    try
                    {
                        // 只处理当前选中设备的数据
                        if (SelectedDevice == null || e.DeviceId != SelectedDevice.Id)
                            return;
                        // 查找或创建对应的实时数据项
                        var existingItem = RealTimeData.FirstOrDefault(rd => rd.DataPointId == e.DataItem.DataPointId);
                        
                        if (existingItem != null)
                        {
                            // 更新现有项
                            existingItem.SetNewValue(e.DataItem.Value?.ToString() ?? "N/A");
                            existingItem.Quality = e.DataItem.Quality;
                            existingItem.Timestamp = e.Timestamp;
                        }
                        else
                        {
                            // 添加新项
                            var newItem = new ExtendedRealTimeDataItem
                            {
                                DeviceId = e.DeviceId,
                                DataPointId = e.DataItem.DataPointId,
                                Name = e.DataItem.Name ?? $"DataPoint_{e.DataItem.DataPointId}",
                                Value = e.DataItem.Value?.ToString() ?? "N/A",
                                Unit = e.DataItem.Unit ?? "",
                                Timestamp = e.Timestamp,
                                Quality = e.DataItem.Quality
                            };
                            
                            newItem.UpdateTrend();
                            RealTimeData.Add(newItem);
                        }

                        // 更新最后更新时间
                        LastUpdateTime = DateTime.Now;
                        
                        // 更新质量统计
                        UpdateQualityStatistics();
                        CoreAction.ReferenceCollectionView?.Invoke();
                    }
                    catch (Exception ex)
                    {
                        System.Diagnostics.Debug.WriteLine($"处理设备数据变化事件时发生错误: {ex.Message}");
                    }
                });
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"OnDeviceDataChanged处理失败: {ex.Message}");
            }
        }

        /// <summary>
        /// 处理设备状态变化事件
        /// </summary>
        /// <param name="sender">事件发送者</param>
        /// <param name="e">事件参数</param>
        private void OnDeviceStatusChanged(object sender, DB_Core.Models.Events.DeviceStatusChangedEventArgs e)
        {
            try
            {
                // 确保在主线程上更新UI
                MainThread.BeginInvokeOnMainThread(() =>
                {
                    try
                    {
                        // 只处理当前选中设备的状态变化
                        if (SelectedDevice == null || e.DeviceId != SelectedDevice.Id)
                            return;

                        // 更新设备连接状态
                        DeviceConnected = e.NewStatus == DB_Core.Models.Enums.DeviceStatus.Online;
                        
                        // 根据状态变化添加相应的报警或通知
                        var severity = e.NewStatus switch
                        {
                            DB_Core.Models.Enums.DeviceStatus.Online => AlertSeverity.Info,
                            DB_Core.Models.Enums.DeviceStatus.Offline => AlertSeverity.Warning,
                            DB_Core.Models.Enums.DeviceStatus.Error => AlertSeverity.Error,
                            _ => AlertSeverity.Info
                        };

                        var message = string.IsNullOrEmpty(e.Reason) 
                            ? $"设备状态从 {e.OldStatus} 变更为 {e.NewStatus}"
                            : $"设备状态从 {e.OldStatus} 变更为 {e.NewStatus}: {e.Reason}";

                        // 添加状态变化报警
                        Alerts.Add(new Alert
                        {
                            Id = Guid.NewGuid().ToString(),
                            DeviceId = e.DeviceId,
                            Message = message,
                            Severity = severity,
                            TriggeredAt = e.Timestamp,
                            IsAcknowledged = false
                        });

                        // 如果设备离线且正在监控，自动停止监控
                        if (e.NewStatus == DB_Core.Models.Enums.DeviceStatus.Offline && IsMonitoring)
                        {
                            _ = Task.Run(async () =>
                            {
                                await MainThread.InvokeOnMainThreadAsync(async () =>
                                {
                                    await StopMonitoringAsync();
                                });
                            });
                        }
                    }
                    catch (Exception ex)
                    {
                        System.Diagnostics.Debug.WriteLine($"处理设备状态变化事件时发生错误: {ex.Message}");
                    }
                });
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"OnDeviceStatusChanged处理失败: {ex.Message}");
            }
        }

        #endregion
    }
}