using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using System.Windows.Input;
using DB_Core.Models.Enums;
using DB_Core.Models.Interfaces.Services;
using DB_Core.Models.Models;
using Microsoft.Maui.Controls;
using Maui_L_M_System.Services;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Maui_L_M_System.ViewModels
{
    /// <summary>
    /// 设备管理视图模型
    /// </summary>
    public partial class DeviceManagementViewModel : BaseRefreshableViewModel
    {
        private readonly IDeviceService _deviceService;

        // 修改构造函数以接受GlobalBackgroundUpdateService
        public DeviceManagementViewModel(IDeviceService deviceService, GlobalBackgroundUpdateService backgroundUpdateService) 
            : base(backgroundUpdateService) // 调用基类构造函数
        {
            _deviceService = deviceService ?? throw new ArgumentNullException(nameof(deviceService));
            
            Devices = new ObservableCollection<DeviceModels>();
            FilteredDevices = new ObservableCollection<DeviceModels>();
            
            // 初始化命令
            LoadDevicesCommand = new Command(async () => await LoadDevicesAsync());
            RefreshCommand = new Command(async () => await RefreshDevicesAsync());
            AddDeviceCommand = new Command(async () => await AddDeviceAsync());
            EditDeviceCommand = new Command<DeviceModels>(async (device) => await EditDeviceAsync(device));
            DeleteDeviceCommand = new Command<DeviceModels>(async (device) => await DeleteDeviceAsync(device));
            ViewDataPointsCommand = new Command<DeviceModels>(async (device) => await ViewDataPointsAsync(device));
            SearchCommand = new Command(() => ApplyFilters());
            ClearFiltersCommand = new Command(() => ClearFilters());
            
            // 注册后台更新任务，初始间隔为30秒，但默认不启用
            RegisterBackgroundUpdate(30, false);
        }

        #region Properties

        /// <summary>
        /// 所有设备列表
        /// </summary>
        public ObservableCollection<DeviceModels> Devices { get; }

        /// <summary>
        /// 过滤后的设备列表
        /// </summary>
        public ObservableCollection<DeviceModels> FilteredDevices { get; }

        /// <summary>
        /// 是否正在加载
        /// </summary>
        [ObservableProperty]
        private bool _isLoading;

        /// <summary>
        /// 是否正在刷新
        /// </summary>
        [ObservableProperty]
        private bool _isRefreshing;

        /// <summary>
        /// 选中的设备
        /// </summary>
        [ObservableProperty]
        private DeviceModels _selectedDevice;

        /// <summary>
        /// 搜索文本
        /// </summary>
        [ObservableProperty]
        private string _searchText;

        partial void OnSearchTextChanged(string value)
        {
            ApplyFilters();
        }

        /// <summary>
        /// 状态筛选
        /// </summary>
        [ObservableProperty]
        private DeviceStatus? _statusFilter;

        partial void OnStatusFilterChanged(DeviceStatus? value)
        {
            ApplyFilters();
        }

        /// <summary>
        /// 设备状态选项
        /// </summary>
        public DeviceStatus[] DeviceStatusOptions { get; } = (DeviceStatus[])Enum.GetValues(typeof(DeviceStatus));

        #endregion

        #region Commands

        /// <summary>
        /// 加载设备命令
        /// </summary>
        public ICommand LoadDevicesCommand { get; }

        /// <summary>
        /// 刷新设备命令
        /// </summary>
        public ICommand RefreshCommand { get; }

        // 添加一个公共方法来启用自动刷新
        public void EnableAutoRefresh(bool enable)
        {
            SetBackgroundUpdateEnabled(enable);
        }

        /// <summary>
        /// 后台更新方法实现
        /// </summary>
        protected override async Task OnBackgroundUpdateAsync()
        {
            // 在后台线程执行设备刷新
            if (!IsLoading)
            {
                await RefreshDevicesAsync();
            }
        }

        /// <summary>
        /// 刷新设备列表
        /// </summary>
        private async Task RefreshDevicesAsync()
        {
            if (IsRefreshing) return;

            try
            {
                IsRefreshing = true;
                await LoadDevicesAsync();
            }
            finally
            {
                IsRefreshing = false;
            }
        }

        /// <summary>
        /// 添加设备命令
        /// </summary>
        public ICommand AddDeviceCommand { get; }

        /// <summary>
        /// 编辑设备命令
        /// </summary>
        public ICommand EditDeviceCommand { get; }

        /// <summary>
        /// 删除设备命令
        /// </summary>
        public ICommand DeleteDeviceCommand { get; }

        /// <summary>
        /// 查看数据点命令
        /// </summary>
        public ICommand ViewDataPointsCommand { get; }

        /// <summary>
        /// 搜索命令
        /// </summary>
        public ICommand SearchCommand { get; }

        /// <summary>
        /// 清除筛选命令
        /// </summary>
        public ICommand ClearFiltersCommand { get; }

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
                System.Diagnostics.Debug.WriteLine("开始加载设备列表...");
                
                var devices = await _deviceService.GetAllDevicesAsync();
                System.Diagnostics.Debug.WriteLine($"从数据库获取到 {devices?.Count() ?? 0} 个设备");
                
                Devices.Clear();
                foreach (var device in devices)
                {
                    System.Diagnostics.Debug.WriteLine($"添加设备: {device.Name}");
                    Devices.Add(device);
                }
                
                ApplyFilters();
                System.Diagnostics.Debug.WriteLine("设备列表加载完成");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"加载设备列表失败: {ex.Message}");
                System.Diagnostics.Debug.WriteLine($"异常堆栈: {ex.StackTrace}");
                await ShowErrorAsync("加载设备列表失败", ex.Message);
            }
            finally
            {
                IsLoading = false;
            }
        }

        /// <summary>
        /// 添加设备
        /// </summary>
        private async Task AddDeviceAsync()
        {
            try
            {
                // 导航到设备添加页面
                await Shell.Current.GoToAsync("DeviceEdit");
            }
            catch (Exception ex)
            {
                await ShowErrorAsync("导航失败", $"无法打开设备编辑页面: {ex.Message}");
            }
        }

        /// <summary>
        /// 编辑设备
        /// </summary>
        private async Task EditDeviceAsync(DeviceModels device)
        {
            if (device == null) return;

            try
            {
                // 导航到设备编辑页面，传递设备ID
                await Shell.Current.GoToAsync($"DeviceEdit?deviceId={device.Id}");
            }
            catch (Exception ex)
            {
                await ShowErrorAsync("导航失败", ex.Message);
            }
        }

        /// <summary>
        /// 删除设备
        /// </summary>
        private async Task DeleteDeviceAsync(DeviceModels device)
        {
            if (device == null) return;

            try
            {
                var result = await Application.Current.MainPage.DisplayAlert(
                    "确认删除", 
                    $"确定要删除设备 '{device.Name}' 吗？此操作不可撤销。", 
                    "删除", 
                    "取消");

                if (!result) return;

                IsLoading = true;
                await _deviceService.DeleteDeviceAsync(device.Id);
                
                Devices.Remove(device);
                ApplyFilters();
                
                await ShowSuccessAsync("删除成功", $"设备 '{device.Name}' 已删除");
            }
            catch (Exception ex)
            {
                await ShowErrorAsync("删除失败", ex.Message);
            }
            finally
            {
                IsLoading = false;
            }
        }

        /// <summary>
        /// 查看数据点
        /// </summary>
        private async Task ViewDataPointsAsync(DeviceModels device)
        {
            if (device == null) return;

            try
            {
                // 导航到数据点管理页面
                await Shell.Current.GoToAsync($"DataPointManagement?deviceId={device.Id}");
            }
            catch (Exception ex)
            {
                await ShowErrorAsync("导航失败", ex.Message);
            }
        }

        /// <summary>
        /// 应用筛选
        /// </summary>
        private void ApplyFilters()
        {
            FilteredDevices.Clear();
            
            var filtered = Devices.AsEnumerable().Where(d => d != null);
            
            // 文本搜索
            if (!string.IsNullOrWhiteSpace(SearchText))
            {
                var searchLower = SearchText.ToLower();
                filtered = filtered.Where(d => 
                    !string.IsNullOrWhiteSpace(d.Name) && d.Name.ToLower().Contains(searchLower) ||
                    !string.IsNullOrWhiteSpace(d.Model) && d.Model.ToLower().Contains(searchLower) ||
                    !string.IsNullOrWhiteSpace(d.SerialNumber) && d.SerialNumber.ToLower().Contains(searchLower) ||
                    !string.IsNullOrWhiteSpace(d.Description) && d.Description.ToLower().Contains(searchLower));
            }
            
            // 状态筛选
            if (StatusFilter.HasValue)
            {
                filtered = filtered.Where(d => d.Status == StatusFilter.Value);
            }
            
            foreach (var device in filtered)
            {
                FilteredDevices.Add(device);
            }
        }

        /// <summary>
        /// 清除筛选
        /// </summary>
        private void ClearFilters()
        {
            SearchText = string.Empty;
            StatusFilter = null;
            ApplyFilters();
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
        /// 获取设备状态颜色
        /// </summary>
        public Color GetDeviceStatusColor(DeviceStatus status)
        {
            return status switch
            {
                DeviceStatus.Online => Colors.Green,
                DeviceStatus.Offline => Colors.Gray,
                DeviceStatus.Error => Colors.Red,
                DeviceStatus.Maintenance => Colors.Orange,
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
        /// 获取设备连接信息显示文本
        /// </summary>
        public string GetConnectionInfo(DeviceModels device)
        {
            if (string.IsNullOrWhiteSpace(device.ConnectionConfig))
                return "未配置";

            try
            {
                var config = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, object>>(device.ConnectionConfig);
                
                if (config.ContainsKey("IpAddress") && config.ContainsKey("Port"))
                {
                    var ip = config["IpAddress"]?.ToString() ?? "";
                    var port = config["Port"]?.ToString() ?? "";
                    return $"{ip}:{port}";
                }
            }
            catch
            {
                // 解析失败时返回默认值
            }

            return "未配置";
        }

        #endregion
    }
}