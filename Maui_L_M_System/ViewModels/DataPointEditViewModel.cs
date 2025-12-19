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
using Microsoft.Maui.Controls;
using CommunityToolkit.Mvvm.ComponentModel;
using Common.UtilitiesLibrary.Const;
using Maui_L_M_System.Global;

namespace Maui_L_M_System.ViewModels
{
    public partial class DataPointEditViewModel : ObservableObject
    {
        private readonly IDeviceService _deviceService;

        public DataPointEditViewModel(IDeviceService deviceService)
        {
            _deviceService = deviceService ?? throw new ArgumentNullException(nameof(deviceService));
            
            SaveCommand = new Command(async () => await SaveAsync());
            CancelCommand = new Command(async () => await CancelAsync());
            
            // 初始化数据类型选项
            DataTypeOptions = new ObservableCollection<DataType>(Enum.GetValues(typeof(DataType)).Cast<DataType>());
            
            // 初始化功能类型选项
            FunctionTypeOptions = new ObservableCollection<FunctionType>(Enum.GetValues(typeof(FunctionType)).Cast<FunctionType>());
            
            // 初始化访问类型选项
            AccessTypeOptions = new ObservableCollection<AccessType>(Enum.GetValues(typeof(AccessType)).Cast<AccessType>());
        }

        #region Properties

        [ObservableProperty]
        private bool _IsSaving;

        [ObservableProperty]
        private DeviceModels _Device;

        [ObservableProperty]
        private DataPoint _DataPoint;



        [ObservableProperty]
        private string _OriginalName;

        public string Name
        {
            get => DataPoint?.Name;
            set
            {
                if (DataPoint != null && DataPoint.Name != value)
                {
                    DataPoint.Name = value;
                    OnPropertyChanged();
                }
            }
        }

        public int Address
        {
            get => DataPoint?.Address ?? 0;
            set
            {
                if (DataPoint != null && DataPoint.Address != value)
                {
                    DataPoint.Address = value;
                    OnPropertyChanged();
                }
            }
        }

        public FunctionType FunctionType
        {
            get => DataPoint?.FunctionType ?? FunctionType.ReadHoldingRegisters;
            set
            {
                if (DataPoint != null && DataPoint.FunctionType != value)
                {
                    DataPoint.FunctionType = value;
                    OnPropertyChanged();
                }
            }
        }

        public DataType DataType
        {
            get => DataPoint?.DataType ?? DataType.Int16;
            set
            {
                if (DataPoint != null && DataPoint.DataType != value)
                {
                    DataPoint.DataType = value;
                    OnPropertyChanged();
                }
            }
        }

        public string Unit
        {
            get => DataPoint?.Unit;
            set
            {
                if (DataPoint != null && DataPoint.Unit != value)
                {
                    DataPoint.Unit = value;
                    OnPropertyChanged();
                }
            }
        }

        public string Description
        {
            get => DataPoint?.Description;
            set
            {
                if (DataPoint != null && DataPoint.Description != value)
                {
                    DataPoint.Description = value;
                    OnPropertyChanged();
                }
            }
        }

        public AccessType AccessType
        {
            get => DataPoint?.AccessType ?? AccessType.ReadOnly;
            set
            {
                if (DataPoint != null && DataPoint.AccessType != value)
                {
                    DataPoint.AccessType = value;
                    OnPropertyChanged();
                }
            }
        }

        private bool _IsNewDataPoint;

        public bool IsNewDataPoint
        {
            get { return _IsNewDataPoint; }
            set
            {
                _IsNewDataPoint = value;
                if (_IsNewDataPoint)
                {
                    PageTitle = "添加设备";
                    SaveButtonText = "保存";
                }
                else
                {
                    PageTitle = "编辑设备";
                    SaveButtonText = "更新";
                }
                OnPropertyChanged(nameof(IsNewDataPoint));
            }
        }

        [ObservableProperty]
        string _PageTitle;

        [ObservableProperty]
        string _SaveButtonText;

        public ObservableCollection<DataType> DataTypeOptions { get; }

        public ObservableCollection<FunctionType> FunctionTypeOptions { get; }

        public ObservableCollection<AccessType> AccessTypeOptions { get; }

        #endregion

        #region Commands

        public ICommand SaveCommand { get; }

        public ICommand CancelCommand { get; }

        #endregion

        #region Methods

        public async Task InitializeAsync(int deviceId)
        {
            if (deviceId <= 0)
            {
                await ShowErrorAsync("错误", "无效的设备ID");
                await CancelAsync();
                return;
            }

            Device = await _deviceService.GetDeviceByIdAsync(deviceId);
            if (Device == null)
            {
                await ShowErrorAsync("错误", "设备不存在");
                await CancelAsync();
                return;
            }

            DataPoint = new DataPoint
            {
                DeviceId = deviceId
            };
            IsNewDataPoint = true;
            OriginalName = string.Empty;
        }

        public async Task InitializeAsync(int deviceId, int dataPointId)
        {
            if (deviceId <= 0 || dataPointId <= 0)
            {
                await InitializeAsync(deviceId);
                return;
            }

            Device = await _deviceService.GetDeviceByIdAsync(deviceId);
            if (Device == null)
            {
                await ShowErrorAsync("错误", "设备不存在");
                await CancelAsync();
                return;
            }

            DataPoint = await _deviceService.GetDataPointByIdAsync(dataPointId);
            if (DataPoint == null)
            {
                await ShowErrorAsync("错误", "数据点不存在");
                await CancelAsync();
                return;
            }

            IsNewDataPoint = false;
            OriginalName = DataPoint.Name;
        }

        private bool CanSave()
        {
            return !IsSaving &&
                   DataPoint != null &&
                   !string.IsNullOrWhiteSpace(Name) &&
                   Address >= 0;
        }

        private async Task SaveAsync()
        {
            if (!CanSave()) return;

            IsSaving = true;

            try
            {
                if (IsNewDataPoint)
                {
                    var success = await _deviceService.CreateDataPointAsync(DataPoint);
                    if (success >= 1)
                    {
                        await ShowSuccessAsync("创建成功", $"数据点 '{DataPoint.Name}' 已创建");
                        await GoBackAsync();
                    }
                    else
                    {
                        await ShowErrorAsync("创建失败", "数据点创建失败，请重试");
                    }
                }
                else
                {
                    var success = await _deviceService.UpdateDataPointAsync(DataPoint);
                    if (success)
                    {
                        await ShowSuccessAsync("更新成功", $"数据点 '{DataPoint.Name}' 已更新");
                        await GoBackAsync();
                        CoreAction.MonitoringViewModelLoadDevicesAsync?.Invoke();
                    }
                    else
                    {
                        await ShowErrorAsync("更新失败", "数据点更新失败，请重试");
                    }
                }
            }
            catch (Exception ex)
            {
                await ShowErrorAsync(IsNewDataPoint ? "创建失败" : "更新失败", ex.Message);
            }
            finally
            {
                IsSaving = false;
            }
        }

        private async Task CancelAsync()
        {
            await GoBackAsync();
        }

        private async Task GoBackAsync()
        {
            await Shell.Current.GoToAsync("..");
        }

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

        public string GetFunctionTypeText(FunctionType functionType)
        {
            return functionType switch
            {
                FunctionType.ReadCoils => "读线圈 (01)",
                FunctionType.ReadDiscreteInputs => "读离散输入 (02)",
                FunctionType.ReadHoldingRegisters => "读保持寄存器 (03)",
                FunctionType.ReadInputRegisters => "读输入寄存器 (04)",
                FunctionType.WriteSingleCoil => "写单个线圈 (05)",
                FunctionType.WriteSingleRegister => "写单个寄存器 (06)",
                FunctionType.WriteMultipleCoils => "写多个线圈 (15)",
                FunctionType.WriteMultipleRegisters => "写多个寄存器 (16)",
                _ => "未知"
            };
        }

        private async Task ShowSuccessAsync(string title, string message)
        {
            await Application.Current.MainPage.DisplayAlert(title, message, "确定");
        }

        private async Task ShowErrorAsync(string title, string message)
        {
            await Application.Current.MainPage.DisplayAlert(title, message, "确定");
        }

        #endregion
    }
}