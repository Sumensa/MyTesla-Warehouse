using System;
using System.Collections.Generic;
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
using Maui_L_M_System.Global;

namespace Maui_L_M_System.ViewModels
{
    public partial class DeviceEditViewModel : ObservableObject
    {
        private readonly IDeviceService _deviceService;

        public DeviceEditViewModel(IDeviceService deviceService)
        {
            _deviceService = deviceService ?? throw new ArgumentNullException(nameof(deviceService));
            
            SaveCommand = new Command(async () => await SaveAsync());
            CancelCommand = new Command(async () => await CancelAsync());
            
            // 初始化设备类型选项
            DeviceTypeOptions = Enum.GetValues(typeof(DeviceType)).Cast<DeviceType>().ToList();
            
            // 初始化设备状态选项
            DeviceStatusOptions = Enum.GetValues(typeof(DeviceStatus)).Cast<DeviceStatus>().ToList();
            
            // 初始化通讯协议选项
            CommunicationProtocolOptions = new List<string> { "ModbusTCP", "ModbusRTU", "SerialPort" };
        }

        #region Properties

        [ObservableProperty]
        private DeviceModels _device;


        private bool _IsNewDevice;

        public bool IsNewDevice {
            get { return _IsNewDevice; } 
            set { 
                _IsNewDevice = value;
                if (_IsNewDevice)
                {
                    PageTitle = "添加设备";
                    SaveButtonText = "保存";
                }
                else
                {
                    PageTitle = "编辑设备";
                    SaveButtonText = "更新";
                }
                OnPropertyChanged(nameof(IsNewDevice));
            }
        }

        [ObservableProperty]
        private string _originalName;

        [ObservableProperty]
        private bool _isSaving;


        [ObservableProperty]
        private string _connectionConfigJson = "{}";

        // 连接配置的临时属性（用于UI绑定）
        [ObservableProperty]
        private string _ipAddress = "127.0.0.1";

        partial void OnIpAddressChanged(string value)
        {
            UpdateConnectionConfigJson();
        }

        [ObservableProperty]
        private string _port = "502";

        partial void OnPortChanged(string value)
        {
            UpdateConnectionConfigJson();
        }

        [ObservableProperty]
        private string _timeout = "5000";

        partial void OnTimeoutChanged(string value)
        {
            UpdateConnectionConfigJson();
        }

        public List<DeviceType> DeviceTypeOptions { get; }

        public List<DeviceStatus> DeviceStatusOptions { get; }

        public List<string> CommunicationProtocolOptions { get; }

        [ObservableProperty]
        private string _PageTitle;//=> IsNewDevice ? "添加设备" : "编辑设备";

        [ObservableProperty]
        private string _SaveButtonText;// => IsNewDevice ? "保存" : "更新";

        #endregion

        #region Commands

        public ICommand SaveCommand { get; }

        public ICommand CancelCommand { get; }

        #endregion

        #region Methods

        public void Initialize()
        {
            IsNewDevice = true;
            Device = new DeviceModels();
            ResetForm();
        }

        public async Task InitializeAsync(int deviceId)
        {
            if (deviceId <= 0)
            {
                Initialize();
                return;
            }

            try
            {
                IsSaving = true;
                IsNewDevice = false;

                var device = await _deviceService.GetDeviceByIdAsync(deviceId);
                if (device != null)
                {
                    Device = device;
                    LoadDeviceData(device);
                }
                else
                {
                    await ShowErrorAsync("错误", "设备不存在");
                    await CancelAsync();
                }
            }
            catch (Exception ex)
            {
                await ShowErrorAsync("加载失败", ex.Message);
                await CancelAsync();
            }
            finally
            {
                IsSaving = false;
            }
        }

        private void LoadDeviceData(DeviceModels device)
        {
            OriginalName = device.Name;
            LoadConnectionConfig(device.ConnectionConfig);
        }

        private void ResetForm()
        {
            Device.Name = string.Empty;
            Device.Model = string.Empty;
            Device.SerialNumber = string.Empty;
            Device.ProtocolType = "ModbusTCP";
            Device.Description = string.Empty;
            Device.Status = DeviceStatus.Offline;
            SetDefaultConnectionConfig();
        }

        private bool CanSave()
        {
            return !IsSaving &&
                   Device != null &&
                   !string.IsNullOrWhiteSpace(Device.Name) &&
                   !string.IsNullOrWhiteSpace(Device.Model) &&
                   !string.IsNullOrWhiteSpace(Device.SerialNumber) &&
                   !string.IsNullOrWhiteSpace(Device.ProtocolType);
        }

        private async Task SaveAsync()
        {
            if (!CanSave()) return;

            try
            {
                IsSaving = true;

                // 更新连接配置 JSON
                UpdateConnectionConfigJson();
                Device.ConnectionConfig = ConnectionConfigJson;

                if (IsNewDevice)
                {
                    var deviceId = await _deviceService.CreateDeviceAsync(Device);
                    if (deviceId > 0)
                    {
                        await ShowSuccessAsync("创建成功", $"设备 '{Device.Name}' 已创建");
                        await GoBackAsync();
                        CoreAction.MonitoringViewModelLoadDevicesAsync?.Invoke();
                    }
                    else
                    {
                        await ShowErrorAsync("创建失败", "设备创建失败，请重试");
                    }
                }
                else
                {
                    var success = await _deviceService.UpdateDeviceAsync(Device);
                    if (success)
                    {
                        await ShowSuccessAsync("更新成功", $"设备 '{Device.Name}' 已更新，状态：{GetDeviceStatusText(Device.Status)}");
                        await GoBackAsync();
                        CoreAction.MonitoringViewModelLoadDevicesAsync?.Invoke();
                    }
                    else
                    {
                        await ShowErrorAsync("更新失败", "设备更新失败，请重试");
                    }
                }

            }
            catch (Exception ex)
            {
                await ShowErrorAsync(IsNewDevice ? "创建失败" : "更新失败", ex.Message);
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

        private void LoadConnectionConfig(string connectionConfig)
        {
            if (string.IsNullOrWhiteSpace(connectionConfig))
            {
                SetDefaultConnectionConfig();
                return;
            }

            try
            {
                var config = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, object>>(connectionConfig);
                
                if (config.ContainsKey("IpAddress") && config["IpAddress"] != null)
                    IpAddress = config["IpAddress"].ToString() ?? "192.168.0.105";
                
                if (config.ContainsKey("Port") && config["Port"] != null)
                {
                    Port = config["Port"].ToString() ?? "502";
                }
                
                if (config.ContainsKey("Timeout") && config["Timeout"] != null)
                {
                    Timeout = config["Timeout"].ToString() ?? "5000";
                }

                // 更新 ConnectionConfigJson 以保持同步
                UpdateConnectionConfigJson();
            }
            catch
            {
                SetDefaultConnectionConfig();
            }
        }

        private void SetDefaultConnectionConfig()
        {
            IpAddress = "192.168.0.105";
            Port = "502";
            Timeout = "5000";
            UpdateConnectionConfigJson();
        }

        /// <summary>
        /// 更新 ConnectionConfigJson 以反映当前的连接配置值
        /// </summary>
        private void UpdateConnectionConfigJson()
        {
            var config = new Dictionary<string, object>
            {
                ["IpAddress"] = IpAddress ?? "127.0.0.1",
                ["Port"] = int.TryParse(Port, out int portValue) ? portValue : 502,
                ["Timeout"] = int.TryParse(Timeout, out int timeoutValue) ? timeoutValue : 5000
            };
            ConnectionConfigJson = System.Text.Json.JsonSerializer.Serialize(config);
        }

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