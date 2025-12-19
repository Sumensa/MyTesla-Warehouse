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
using CommunityToolkit.Mvvm.ComponentModel;

namespace Maui_L_M_System.ViewModels
{
    public partial class DataPointManagementViewModel : ObservableObject
    {
        private readonly IDeviceService _deviceService;
        
        [ObservableProperty]
        private int _DeviceId;

        // 添加缺失的 SelectedDataPoint 属性
        [ObservableProperty]
        private DataPoint _SelectedDataPoint;

        public DataPointManagementViewModel(IDeviceService deviceService)
        {
            _deviceService = deviceService ?? throw new ArgumentNullException(nameof(deviceService));
            
            DataPoints = new ObservableCollection<DataPoint>();
            FilteredDataPoints = new ObservableCollection<DataPoint>();
            
            // 初始化命令
            LoadDataPointsCommand = new Command(async () => await LoadDataPointsAsync());
            AddDataPointCommand = new Command(async () => await AddDataPointAsync());
            EditDataPointCommand = new Command<DataPoint>(async (dataPoint) => await EditDataPointAsync(dataPoint));
            DeleteDataPointCommand = new Command<DataPoint>(async (dataPoint) => await DeleteDataPointAsync(dataPoint));
            SearchCommand = new Command(() => ApplyFilters());
            ClearFiltersCommand = new Command(() => ClearFilters());
            BackCommand = new Command(async () => await GoBackAsync());
            RefreshCommand = new Command(async () => await RefreshAsync());
        }

        #region Properties

        /// <summary>
        /// 数据点列表
        /// </summary>
        public ObservableCollection<DataPoint> DataPoints { get; }

        /// <summary>
        /// 过滤后的数据点列表
        /// </summary>
        public ObservableCollection<DataPoint> FilteredDataPoints { get; }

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
        /// 搜索文本
        /// </summary>
        [ObservableProperty]
        private string _searchText;

        /// <summary>
        /// 设备信息
        /// </summary>
        [ObservableProperty]
        private DeviceModels _device;

        /// <summary>
        /// 页面标题
        /// </summary>
        public string PageTitle => Device != null ? $"{Device.Name} - 数据点配置" : "数据点配置";

        #endregion

        #region Commands

        /// <summary>
        /// 加载数据点命令
        /// </summary>
        public ICommand LoadDataPointsCommand { get; }

        /// <summary>
        /// 添加数据点命令
        /// </summary>
        public ICommand AddDataPointCommand { get; }

        /// <summary>
        /// 编辑数据点命令
        /// </summary>
        public ICommand EditDataPointCommand { get; }

        /// <summary>
        /// 删除数据点命令
        /// </summary>
        public ICommand DeleteDataPointCommand { get; }

        /// <summary>
        /// 搜索命令
        /// </summary>
        public ICommand SearchCommand { get; }

        /// <summary>
        /// 清除过滤命令
        /// </summary>
        public ICommand ClearFiltersCommand { get; }

        /// <summary>
        /// 返回命令
        /// </summary>
        public ICommand BackCommand { get; }

        /// <summary>
        /// 刷新命令
        /// </summary>
        public ICommand RefreshCommand { get; }

        #endregion

        #region Methods

        /// <summary>
        /// 初始化
        /// </summary>
        public async Task InitializeAsync(int deviceId)
        {
            if (deviceId <= 0)
            {
                await ShowErrorAsync("错误", "无效的设备ID");
                await GoBackAsync();
                return;
            }

            DeviceId = deviceId;
            await LoadDeviceInfoAsync();
            await LoadDataPointsAsync();
        }

        /// <summary>
        /// 加载设备信息
        /// </summary>
        private async Task LoadDeviceInfoAsync()
        {
            try
            {
                Device = await _deviceService.GetDeviceByIdAsync(DeviceId);
                if (Device == null)
                {
                    await ShowErrorAsync("错误", "设备不存在");
                    await GoBackAsync();
                }
            }
            catch (Exception ex)
            {
                await ShowErrorAsync("加载设备信息失败", ex.Message);
                await GoBackAsync();
            }
        }

        /// <summary>
        /// 加载数据点列表
        /// </summary>
        private async Task LoadDataPointsAsync()
        {
            if (IsLoading) return;

            try
            {
                IsLoading = true;
                var dataPoints = await _deviceService.GetDeviceDataPointsAsync(DeviceId);
                
                DataPoints.Clear();
                foreach (var dataPoint in dataPoints)
                {
                    DataPoints.Add(dataPoint);
                }
            }
            catch (Exception ex)
            {
                await ShowErrorAsync("加载数据点列表失败", ex.Message);
            }
            finally
            {
                IsLoading = false;
            }
        }

        /// <summary>
        /// 刷新数据
        /// </summary>
        private async Task RefreshAsync()
        {
            if (IsRefreshing) return;

            try
            {
                IsRefreshing = true;
                await LoadDataPointsAsync();
            }
            catch (Exception ex)
            {
                await ShowErrorAsync("刷新失败", ex.Message);
            }
            finally
            {
                IsRefreshing = false;
            }
        }

        /// <summary>
        /// 添加数据点
        /// </summary>
        private async Task AddDataPointAsync()
        {
            try
            {
                // 导航到数据点编辑页面
                await Shell.Current.GoToAsync($"DataPointEdit?deviceId={DeviceId}");
            }
            catch (Exception ex)
            {
                await ShowErrorAsync("导航失败", ex.Message);
            }
        }

        /// <summary>
        /// 编辑数据点
        /// </summary>
        private async Task EditDataPointAsync(DataPoint dataPoint)
        {
            if (dataPoint == null) return;

            try
            {
                // 导航到数据点编辑页面，传递数据点ID
                await Shell.Current.GoToAsync($"DataPointEdit?deviceId={DeviceId}&dataPointId={dataPoint.Id}");
            }
            catch (Exception ex)
            {
                await ShowErrorAsync("导航失败", ex.Message);
            }
        }

        /// <summary>
        /// 删除数据点
        /// </summary>
        private async Task DeleteDataPointAsync(DataPoint dataPoint)
        {
            if (dataPoint == null) return;

            try
            {
                var result = await Application.Current.MainPage.DisplayAlert(
                    "确认删除", 
                    $"确定要删除数据点 '{dataPoint.Name}' 吗？此操作不可撤销。", 
                    "删除", 
                    "取消");

                if (!result) return;

                IsLoading = true;
                await _deviceService.DeleteDataPointAsync(dataPoint.Id);
                
                DataPoints.Remove(dataPoint);
                
                await ShowSuccessAsync("删除成功", $"数据点 '{dataPoint.Name}' 已删除");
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
        /// 返回上一页
        /// </summary>
        private async Task GoBackAsync()
        {
            await Shell.Current.GoToAsync("..");
        }

        /// <summary>
        /// 应用过滤器
        /// </summary>
        private void ApplyFilters()
        {
            FilteredDataPoints.Clear();

            if (string.IsNullOrWhiteSpace(SearchText))
            {
                foreach (var dataPoint in DataPoints.Where(dp => dp != null))
                {
                    FilteredDataPoints.Add(dataPoint);
                }
            }
            else
            {
                var filteredDataPoints = DataPoints.Where(dp => 
                    dp != null && 
                    !string.IsNullOrWhiteSpace(dp.Name) && 
                    dp.Name.Contains(SearchText, StringComparison.OrdinalIgnoreCase));
                foreach (var dataPoint in filteredDataPoints)
                {
                    FilteredDataPoints.Add(dataPoint);
                }
            }
        }

        /// <summary>
        /// 清除过滤器
        /// </summary>
        private void ClearFilters()
        {
            SearchText = string.Empty;
            ApplyFilters();
        }

        /// <summary>
        /// 获取数据类型显示文本
        /// </summary>
        public string GetDataTypeText(DataType dataType)
        {
            return dataType switch
            {
                DataType.Boolean => "布尔值",
                DataType.Int16 => "16位整数",
                DataType.Int32 => "32位整数",
                DataType.Float => "单精度浮点数",
                DataType.Double => "双精度浮点数",
                DataType.String => "字符串",
                _ => "未知"
            };
        }

        /// <summary>
        /// 获取访问类型显示文本
        /// </summary>
        public string GetAccessTypeText(AccessType accessType)
        {
            return accessType switch
            {
                AccessType.ReadOnly => "只读",
                AccessType.WriteOnly => "只写",
                AccessType.ReadWrite => "读写",
                _ => "未知"
            };
        }

        /// <summary>
        /// 获取访问类型颜色
        /// </summary>
        public Color GetAccessTypeColor(AccessType accessType)
        {
            return accessType switch
            {
                AccessType.ReadOnly => Colors.Blue,
                AccessType.WriteOnly => Colors.Orange,
                AccessType.ReadWrite => Colors.Green,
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

        #endregion
    }
}