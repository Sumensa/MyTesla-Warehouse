using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using System.Windows.Input;
using Microsoft.Maui.Controls;
using Maui_L_M_System.Services;
using Microsoft.Extensions.Logging;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Maui_L_M_System.ViewModels
{
    /// <summary>
    /// 系统配置视图模型
    /// </summary>
    public partial class ConfigurationViewModel : ObservableObject
    {
        private readonly IConfigurationService _configurationService;
        private readonly ILogger<ConfigurationViewModel> _logger;

        public ConfigurationViewModel(IConfigurationService configurationService, ILogger<ConfigurationViewModel> logger)
        {
            _configurationService = configurationService ?? throw new ArgumentNullException(nameof(configurationService));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));

            // 初始化命令
            LoadConfigCommand = new Command(async () => await LoadConfigurationAsync());
            SaveConfigCommand = new Command(async () => await SaveConfigurationAsync());
            ResetConfigCommand = new Command(async () => await ResetToDefaultsAsync());

            // 设置默认值
            SetDefaultValues();
        }

        #region Properties

        /// <summary>
        /// 是否正在加载
        /// </summary>
        [ObservableProperty]
        private bool _isLoading;

        /// <summary>
        /// 是否正在保存
        /// </summary>
        [ObservableProperty]
        private bool _isSaving;

        /// <summary>
        /// 状态消息
        /// </summary>
        [ObservableProperty]
        private string _statusMessage = "就绪";

        // 通信配置
        [ObservableProperty]
        private int _defaultTimeout = 5000;

        [ObservableProperty]
        private int _retryCount = 3;

        [ObservableProperty]
        private int _retryDelay = 1000;

        // 监控配置
        [ObservableProperty]
        private string _scanInterval = "00:01:00";

        [ObservableProperty]
        private int _alertThreshold = 5;

        // 数据保留配置
        [ObservableProperty]
        private int _retentionDays = 365;

        [ObservableProperty]
        private string _cleanupInterval = "24:00:00";

        // 系统配置
        [ObservableProperty]
        private bool _autoBackup = true;

        [ObservableProperty]
        private string _backupInterval = "12:00:00";

        [ObservableProperty]
        private int _maxBackupFiles = 10;

        #endregion

        #region Commands

        /// <summary>
        /// 加载配置命令
        /// </summary>
        public ICommand LoadConfigCommand { get; }

        /// <summary>
        /// 保存配置命令
        /// </summary>
        public ICommand SaveConfigCommand { get; }

        /// <summary>
        /// 重置配置命令
        /// </summary>
        public ICommand ResetConfigCommand { get; }

        #endregion

        #region Methods

        /// <summary>
        /// 初始化
        /// </summary>
        public async Task InitializeAsync()
        {
            await LoadConfigurationAsync();
        }

        /// <summary>
        /// 设置默认值
        /// </summary>
        private void SetDefaultValues()
        {
            DefaultTimeout = 5000;
            RetryCount = 3;
            RetryDelay = 1000;
            ScanInterval = "00:01:00";
            AlertThreshold = 5;
            RetentionDays = 365;
            CleanupInterval = "24:00:00";
            AutoBackup = true;
            BackupInterval = "12:00:00";
            MaxBackupFiles = 10;
        }

        /// <summary>
        /// 检查是否可以保存
        /// </summary>
        private bool CanSave()
        {
            return !IsLoading && !IsSaving &&
                   DefaultTimeout > 0 &&
                   RetryCount >= 0 &&
                   RetryDelay >= 0 &&
                   !string.IsNullOrWhiteSpace(ScanInterval) &&
                   AlertThreshold >= 0 &&
                   RetentionDays > 0 &&
                   !string.IsNullOrWhiteSpace(CleanupInterval) &&
                   !string.IsNullOrWhiteSpace(BackupInterval) &&
                   MaxBackupFiles > 0;
        }

        /// <summary>
        /// 加载配置
        /// </summary>
        private async Task LoadConfigurationAsync()
        {
            if (IsLoading) return;

            try
            {
                IsLoading = true;
                StatusMessage = "正在加载配置...";

                // 加载通信配置
                DefaultTimeout = await _configurationService.GetConfigurationAsync("Communication:DefaultTimeout", 5000);
                RetryCount = await _configurationService.GetConfigurationAsync("Communication:RetryCount", 3);
                RetryDelay = await _configurationService.GetConfigurationAsync("Communication:RetryDelay", 1000);

                // 加载监控配置
                ScanInterval = await _configurationService.GetConfigurationAsync("Monitoring:ScanInterval", "00:01:00");
                AlertThreshold = await _configurationService.GetConfigurationAsync("Monitoring:AlertThreshold", 5);

                // 加载数据保留配置
                RetentionDays = await _configurationService.GetConfigurationAsync("DataRetention:DefaultRetentionDays", 365);
                CleanupInterval = await _configurationService.GetConfigurationAsync("DataRetention:CleanupInterval", "24:00:00");

                // 加载系统配置
                AutoBackup = await _configurationService.GetConfigurationAsync("System:AutoBackup", true);
                BackupInterval = await _configurationService.GetConfigurationAsync("System:BackupInterval", "12:00:00");
                MaxBackupFiles = await _configurationService.GetConfigurationAsync("System:MaxBackupFiles", 10);

                StatusMessage = "配置加载完成";
                _logger.LogInformation("配置加载完成");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "加载配置时发生错误");
                StatusMessage = $"加载配置失败: {ex.Message}";
                await ShowErrorAsync("加载失败", ex.Message);
            }
            finally
            {
                IsLoading = false;
                // 更新保存命令的可执行状态
                ((Command)SaveConfigCommand).ChangeCanExecute();
            }
        }

        /// <summary>
        /// 保存配置
        /// </summary>
        private async Task SaveConfigurationAsync()
        {
            if (!CanSave()) return;

            try
            {
                IsSaving = true;
                StatusMessage = "正在保存配置...";

                // 保存通信配置
                await _configurationService.SetConfigurationAsync("Communication:DefaultTimeout", DefaultTimeout);
                await _configurationService.SetConfigurationAsync("Communication:RetryCount", RetryCount);
                await _configurationService.SetConfigurationAsync("Communication:RetryDelay", RetryDelay);

                // 保存监控配置
                await _configurationService.SetConfigurationAsync("Monitoring:ScanInterval", ScanInterval);
                await _configurationService.SetConfigurationAsync("Monitoring:AlertThreshold", AlertThreshold);

                // 保存数据保留配置
                await _configurationService.SetConfigurationAsync("DataRetention:DefaultRetentionDays", RetentionDays);
                await _configurationService.SetConfigurationAsync("DataRetention:CleanupInterval", CleanupInterval);

                // 保存系统配置
                await _configurationService.SetConfigurationAsync("System:AutoBackup", AutoBackup);
                await _configurationService.SetConfigurationAsync("System:BackupInterval", BackupInterval);
                await _configurationService.SetConfigurationAsync("System:MaxBackupFiles", MaxBackupFiles);

                StatusMessage = "配置保存成功";
                _logger.LogInformation("配置保存成功");
                await ShowSuccessAsync("保存成功", "配置已成功保存");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "保存配置时发生错误");
                StatusMessage = $"保存配置失败: {ex.Message}";
                await ShowErrorAsync("保存失败", ex.Message);
            }
            finally
            {
                IsSaving = false;
                ((Command)SaveConfigCommand).ChangeCanExecute();
            }
        }

        /// <summary>
        /// 重置为默认配置
        /// </summary>
        private async Task ResetToDefaultsAsync()
        {
            try
            {
                var result = await Application.Current.MainPage.DisplayAlert(
                    "确认重置", 
                    "确定要重置为默认配置吗？此操作将覆盖当前所有配置。", 
                    "重置", 
                    "取消");

                if (!result) return;

                IsLoading = true;
                StatusMessage = "正在重置为默认配置...";

                // 重置为默认值
                await _configurationService.SetConfigurationAsync("Communication:DefaultTimeout", 5000);
                await _configurationService.SetConfigurationAsync("Communication:RetryCount", 3);
                await _configurationService.SetConfigurationAsync("Communication:RetryDelay", 1000);
                await _configurationService.SetConfigurationAsync("Monitoring:ScanInterval", "00:01:00");
                await _configurationService.SetConfigurationAsync("Monitoring:AlertThreshold", 5);
                await _configurationService.SetConfigurationAsync("DataRetention:DefaultRetentionDays", 365);
                await _configurationService.SetConfigurationAsync("DataRetention:CleanupInterval", "24:00:00");
                await _configurationService.SetConfigurationAsync("System:AutoBackup", true);
                await _configurationService.SetConfigurationAsync("System:BackupInterval", "12:00:00");
                await _configurationService.SetConfigurationAsync("System:MaxBackupFiles", 10);

                // 重新加载界面
                await LoadConfigurationAsync();

                StatusMessage = "已重置为默认配置";
                _logger.LogInformation("配置已重置为默认值");
                await ShowSuccessAsync("重置成功", "配置已重置为默认值");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "重置配置时发生错误");
                StatusMessage = $"重置配置失败: {ex.Message}";
                await ShowErrorAsync("重置失败", ex.Message);
            }
            finally
            {
                IsLoading = false;
            }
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