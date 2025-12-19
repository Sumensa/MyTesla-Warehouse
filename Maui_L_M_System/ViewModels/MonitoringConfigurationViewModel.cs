using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using System.Windows.Input;
using DB_Core.Models.Interfaces.Services;
using Microsoft.Maui.Controls;
using CommunityToolkit.Mvvm.ComponentModel;
using Maui_L_M_System.Services;
using Maui_L_M_System.Configuration;

namespace Maui_L_M_System.ViewModels
{
    public partial class MonitoringConfigurationViewModel : ObservableObject
    {
        private readonly IConfigurationService _configService;

        public MonitoringConfigurationViewModel(IConfigurationService configService)
        {
            _configService = configService ?? throw new ArgumentNullException(nameof(configService));
            
            LoadConfigCommand = new Command(async () => await LoadConfigurationAsync());
            SaveConfigCommand = new Command(async () => await SaveConfigurationAsync(), () => !IsLoading);
            ResetToDefaultsCommand = new Command(async () => await ResetToDefaultsAsync());
        }

        public ICommand LoadConfigCommand { get; }
        public ICommand SaveConfigCommand { get; }
        public ICommand ResetToDefaultsCommand { get; }

        [ObservableProperty]
        private int _samplingInterval = 1000;

        [ObservableProperty]
        private int _dataRetentionDays = 30;

        [ObservableProperty]
        private bool _enableAlerts = true;

        [ObservableProperty]
        private double _alertThreshold = 5.0;

        [ObservableProperty]
        private string _statusMessage = string.Empty;

        [ObservableProperty]
        private bool _isLoading;

        partial void OnIsLoadingChanged(bool value)
        {
            ((Command)SaveConfigCommand).ChangeCanExecute();
        }

        private async Task LoadConfigurationAsync()
        {
            IsLoading = true;
            try
            {
                const string configKey = "Monitoring:Configuration";
                var config = await _configService.GetConfigurationAsync<MonitoringConfiguration>(configKey, null);
                
                if (config != null)
                {
                    SamplingInterval = config.SamplingInterval;
                    DataRetentionDays = config.DataRetentionDays;
                    EnableAlerts = config.EnableAlerts;
                    AlertThreshold = config.AlertThreshold;
                    StatusMessage = "配置加载成功";
                }
                else
                {
                    // 使用默认值
                    StatusMessage = "未找到配置，使用默认值";
                }
            }
            catch (Exception ex)
            {
                StatusMessage = $"加载配置失败: {ex.Message}";
            }
            finally
            {
                IsLoading = false;
            }
        }

        private async Task SaveConfigurationAsync()
        {
            IsLoading = true;
            try
            {
                const string configKey = "Monitoring:Configuration";
                var config = new MonitoringConfiguration
                {
                    SamplingInterval = SamplingInterval,
                    DataRetentionDays = DataRetentionDays,
                    EnableAlerts = EnableAlerts,
                    AlertThreshold = AlertThreshold
                };
                await _configService.SetConfigurationAsync(configKey, config);
                StatusMessage = "配置保存成功";
            }
            catch (Exception ex)
            {
                StatusMessage = $"保存配置失败: {ex.Message}";
            }
            finally
            {
                IsLoading = false;
            }
        }

        private async Task ResetToDefaultsAsync()
        {
            IsLoading = true;
            try
            {
                SamplingInterval = 1000;
                DataRetentionDays = 30;
                EnableAlerts = true;
                AlertThreshold = 5.0;
                StatusMessage = "配置已重置为默认值";
            }
            catch (Exception ex)
            {
                StatusMessage = $"重置配置失败: {ex.Message}";
            }
            finally
            {
                IsLoading = false;
            }
        }
    }
}