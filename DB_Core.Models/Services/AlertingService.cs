using DB_Core.Models.DTOs;
using DB_Core.Models.Enums;
using DB_Core.Models.Events;
using DB_Core.Models.Models;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace DB_Core.Models.Services
{
    /// <summary>
    /// 报警服务
    /// </summary>
    public class AlertingService
    {
        private readonly ILogger<AlertingService> _logger;

        // 报警状态管理
        private readonly ConcurrentDictionary<int, DeviceAlertState> _deviceAlertStates;
        private readonly ConcurrentDictionary<string, AlertRule> _alertRules;
        private readonly List<Alert> _activeAlerts;
        private readonly object _alertLock = new object();

        /// <summary>
        /// 报警触发事件
        /// </summary>
        public event EventHandler<AlertTriggeredEventArgs> AlertTriggered;

        /// <summary>
        /// 报警恢复事件
        /// </summary>
        public event EventHandler<AlertRecoveredEventArgs> AlertRecovered;

        /// <summary>
        /// 构造函数
        /// </summary>
        public AlertingService(ILogger<AlertingService> logger)
        {
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));

            _deviceAlertStates = new ConcurrentDictionary<int, DeviceAlertState>();
            _alertRules = new ConcurrentDictionary<string, AlertRule>();
            _activeAlerts = new List<Alert>();

            // 初始化默认报警规则
            InitializeDefaultAlertRules();
        }

        /// <summary>
        /// 处理设备状态变化
        /// </summary>
        /// <param name="deviceId">设备ID</param>
        /// <param name="oldStatus">旧状态</param>
        /// <param name="newStatus">新状态</param>
        /// <param name="reason">状态变化原因</param>
        public async Task HandleDeviceStatusChangedAsync(int deviceId, DeviceStatus oldStatus, DeviceStatus newStatus, string reason)
        {
            try
            {
                _logger.LogDebug("处理设备状态变化: 设备 {DeviceId}, {OldStatus} -> {NewStatus}, 原因: {Reason}",
                    deviceId, oldStatus, newStatus, reason);

                // 更新设备报警状态
                var alertState = _deviceAlertStates.GetOrAdd(deviceId, new DeviceAlertState { DeviceId = deviceId });
                alertState.LastStatusChange = DateTime.Now;
                alertState.CurrentStatus = newStatus;
                alertState.StatusChangeReason = reason;

                // 检查是否需要触发报警
                await CheckDeviceStatusAlertsAsync(deviceId, oldStatus, newStatus, reason);

                // 检查连接超时报警
                if (newStatus == DeviceStatus.Offline)
                {
                    await CheckConnectionTimeoutAlertAsync(deviceId, reason);
                }
                else if (newStatus == DeviceStatus.Online && oldStatus == DeviceStatus.Offline)
                {
                    await RecoverConnectionTimeoutAlertAsync(deviceId);
                }

                // 检查错误状态报警
                if (newStatus == DeviceStatus.Error)
                {
                    await CheckDeviceErrorAlertAsync(deviceId, reason);
                }
                else if (oldStatus == DeviceStatus.Error && newStatus != DeviceStatus.Error)
                {
                    await RecoverDeviceErrorAlertAsync(deviceId);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "处理设备状态变化异常: 设备 {DeviceId}", deviceId);
            }
        }

        /// <summary>
        /// 处理设备数据变化
        /// </summary>
        /// <param name="deviceId">设备ID</param>
        /// <param name="dataItem">数据项</param>
        public async Task HandleDeviceDataChangedAsync(int deviceId, RealTimeDataItem dataItem)
        {
            try
            {
                _logger.LogDebug("处理设备数据变化: 设备 {DeviceId}, 数据点 {DataPointName}, 值 {Value}",
                    deviceId, dataItem.Name, dataItem.Value);

                // 更新设备报警状态
                var alertState = _deviceAlertStates.GetOrAdd(deviceId, new DeviceAlertState { DeviceId = deviceId });
                alertState.LastDataReceived = DateTime.Now;

                // 检查数据质量报警
                if (dataItem.Quality != DataQuality.Good)
                {
                    await CheckDataQualityAlertAsync(deviceId, dataItem);
                }
                else
                {
                    await RecoverDataQualityAlertAsync(deviceId, dataItem.DataPointId);
                }

                // 检查数据范围报警（如果有配置的话）
                await CheckDataRangeAlertsAsync(deviceId, dataItem);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "处理设备数据变化异常: 设备 {DeviceId}", deviceId);
            }
        }

        /// <summary>
        /// 处理通信错误
        /// </summary>
        /// <param name="deviceId">设备ID</param>
        /// <param name="errorMessage">错误消息</param>
        public async Task HandleCommunicationErrorAsync(int deviceId, string errorMessage)
        {
            try
            {
                _logger.LogDebug("处理通信错误: 设备 {DeviceId}, 错误: {ErrorMessage}", deviceId, errorMessage);

                // 更新设备报警状态
                var alertState = _deviceAlertStates.GetOrAdd(deviceId, new DeviceAlertState { DeviceId = deviceId });
                alertState.LastCommunicationError = DateTime.Now;
                alertState.LastErrorMessage = errorMessage;

                // 触发通信错误报警
                await CheckCommunicationErrorAlertAsync(deviceId, errorMessage);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "处理通信错误异常: 设备 {DeviceId}", deviceId);
            }
        }

        /// <summary>
        /// 添加报警规则
        /// </summary>
        /// <param name="rule">报警规则</param>
        public void AddAlertRule(AlertRule rule)
        {
            if (rule == null)
                throw new ArgumentNullException(nameof(rule));

            _alertRules.TryAdd(rule.Id, rule);
            _logger.LogInformation("添加报警规则: {RuleId} - {RuleName}", rule.Id, rule.Name);
        }

        /// <summary>
        /// 移除报警规则
        /// </summary>
        /// <param name="ruleId">规则ID</param>
        public bool RemoveAlertRule(string ruleId)
        {
            var result = _alertRules.TryRemove(ruleId, out var rule);
            if (result)
            {
                _logger.LogInformation("移除报警规则: {RuleId} - {RuleName}", ruleId, rule.Name);
            }
            return result;
        }

        /// <summary>
        /// 获取活动报警列表
        /// </summary>
        /// <returns>活动报警列表</returns>
        public IEnumerable<Alert> GetActiveAlerts()
        {
            lock (_alertLock)
            {
                return _activeAlerts.ToList();
            }
        }

        /// <summary>
        /// 获取设备的活动报警
        /// </summary>
        /// <param name="deviceId">设备ID</param>
        /// <returns>设备的活动报警列表</returns>
        public IEnumerable<Alert> GetDeviceActiveAlerts(int deviceId)
        {
            lock (_alertLock)
            {
                return _activeAlerts.Where(a => a.DeviceId == deviceId).ToList();
            }
        }

        /// <summary>
        /// 确认报警
        /// </summary>
        /// <param name="alertId">报警ID</param>
        /// <param name="acknowledgedBy">确认人</param>
        /// <returns>确认结果</returns>
        public bool AcknowledgeAlert(string alertId, string acknowledgedBy)
        {
            lock (_alertLock)
            {
                var alert = _activeAlerts.FirstOrDefault(a => a.Id == alertId);
                if (alert != null && !alert.IsAcknowledged)
                {
                    alert.IsAcknowledged = true;
                    alert.AcknowledgedBy = acknowledgedBy;
                    alert.AcknowledgedAt = DateTime.Now;

                    _logger.LogInformation("报警已确认: {AlertId} by {AcknowledgedBy}", alertId, acknowledgedBy);
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// 清除报警
        /// </summary>
        /// <param name="alertId">报警ID</param>
        /// <returns>清除结果</returns>
        public bool ClearAlert(string alertId)
        {
            lock (_alertLock)
            {
                var alert = _activeAlerts.FirstOrDefault(a => a.Id == alertId);
                if (alert != null)
                {
                    _activeAlerts.Remove(alert);
                    alert.IsCleared = true;
                    alert.ClearedAt = DateTime.Now;

                    _logger.LogInformation("报警已清除: {AlertId}", alertId);

                    // 触发报警恢复事件
                    AlertRecovered?.Invoke(this, new AlertRecoveredEventArgs(alert));
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// 检查设备状态报警
        /// </summary>
        private async Task CheckDeviceStatusAlertsAsync(int deviceId, DeviceStatus oldStatus, DeviceStatus newStatus, string reason)
        {
            await Task.CompletedTask; // 保持异步接口一致性

            // 检查设备离线报警
            if (newStatus == DeviceStatus.Offline && oldStatus != DeviceStatus.Offline)
            {
                var alert = CreateAlert(
                    deviceId,
                    AlertType.DeviceOffline,
                    AlertSeverity.Warning,
                    "设备离线",
                    $"设备已离线，原因: {reason}");

                TriggerAlert(alert);
            }

            // 检查设备错误报警
            if (newStatus == DeviceStatus.Error && oldStatus != DeviceStatus.Error)
            {
                var alert = CreateAlert(
                    deviceId,
                    AlertType.DeviceError,
                    AlertSeverity.Critical,
                    "设备错误",
                    $"设备出现错误，原因: {reason}");

                TriggerAlert(alert);
            }
        }

        /// <summary>
        /// 检查连接超时报警
        /// </summary>
        private async Task CheckConnectionTimeoutAlertAsync(int deviceId, string reason)
        {
            await Task.CompletedTask; // 保持异步接口一致性

            // 检查是否已有连接超时报警
            lock (_alertLock)
            {
                var existingAlert = _activeAlerts.FirstOrDefault(a =>
                    a.DeviceId == deviceId &&
                    a.Type == AlertType.ConnectionTimeout &&
                    !a.IsCleared);

                if (existingAlert == null)
                {
                    var alert = CreateAlert(
                        deviceId,
                        AlertType.ConnectionTimeout,
                        AlertSeverity.High,
                        "连接超时",
                        $"设备连接超时，原因: {reason}");

                    TriggerAlert(alert);
                }
            }
        }

        /// <summary>
        /// 恢复连接超时报警
        /// </summary>
        private async Task RecoverConnectionTimeoutAlertAsync(int deviceId)
        {
            await Task.CompletedTask; // 保持异步接口一致性

            lock (_alertLock)
            {
                var alerts = _activeAlerts.Where(a =>
                    a.DeviceId == deviceId &&
                    a.Type == AlertType.ConnectionTimeout &&
                    !a.IsCleared).ToList();

                foreach (var alert in alerts)
                {
                    ClearAlert(alert.Id);
                }
            }
        }

        /// <summary>
        /// 检查设备错误报警
        /// </summary>
        private async Task CheckDeviceErrorAlertAsync(int deviceId, string reason)
        {
            await Task.CompletedTask; // 保持异步接口一致性

            var alert = CreateAlert(
                deviceId,
                AlertType.DeviceError,
                AlertSeverity.Critical,
                "设备错误",
                $"设备出现错误: {reason}");

            TriggerAlert(alert);
        }

        /// <summary>
        /// 恢复设备错误报警
        /// </summary>
        private async Task RecoverDeviceErrorAlertAsync(int deviceId)
        {
            await Task.CompletedTask; // 保持异步接口一致性

            lock (_alertLock)
            {
                var alerts = _activeAlerts.Where(a =>
                    a.DeviceId == deviceId &&
                    a.Type == AlertType.DeviceError &&
                    !a.IsCleared).ToList();

                foreach (var alert in alerts)
                {
                    ClearAlert(alert.Id);
                }
            }
        }

        /// <summary>
        /// 检查数据质量报警
        /// </summary>
        private async Task CheckDataQualityAlertAsync(int deviceId, RealTimeDataItem dataItem)
        {
            await Task.CompletedTask; // 保持异步接口一致性

            var alert = CreateAlert(
                deviceId,
                AlertType.DataQuality,
                AlertSeverity.Medium,
                "数据质量异常",
                $"数据点 '{dataItem.Name}' 数据质量异常: {dataItem.Quality}",
                dataItem.DataPointId);

            TriggerAlert(alert);
        }

        /// <summary>
        /// 恢复数据质量报警
        /// </summary>
        private async Task RecoverDataQualityAlertAsync(int deviceId, int dataPointId)
        {
            await Task.CompletedTask; // 保持异步接口一致性

            lock (_alertLock)
            {
                var alerts = _activeAlerts.Where(a =>
                    a.DeviceId == deviceId &&
                    a.DataPointId == dataPointId &&
                    a.Type == AlertType.DataQuality &&
                    !a.IsCleared).ToList();

                foreach (var alert in alerts)
                {
                    ClearAlert(alert.Id);
                }
            }
        }

        /// <summary>
        /// 检查数据范围报警
        /// </summary>
        private async Task CheckDataRangeAlertsAsync(int deviceId, RealTimeDataItem dataItem)
        {
            await Task.CompletedTask; // 保持异步接口一致性

            // 这里可以根据配置的数据范围规则进行检查
            // 简化实现，实际应该从配置中读取范围规则
        }

        /// <summary>
        /// 检查通信错误报警
        /// </summary>
        private async Task CheckCommunicationErrorAlertAsync(int deviceId, string errorMessage)
        {
            await Task.CompletedTask; // 保持异步接口一致性

            var alert = CreateAlert(
                deviceId,
                AlertType.CommunicationError,
                AlertSeverity.High,
                "通信错误",
                $"设备通信错误: {errorMessage}");

            TriggerAlert(alert);
        }

        /// <summary>
        /// 创建报警
        /// </summary>
        private Alert CreateAlert(int deviceId, AlertType type, AlertSeverity severity, string title, string message, int? dataPointId = null)
        {
            return new Alert
            {
                Id = Guid.NewGuid().ToString(),
                DeviceId = deviceId,
                DataPointId = dataPointId,
                Type = type,
                Severity = severity,
                Title = title,
                Message = message,
                TriggeredAt = DateTime.Now,
                IsAcknowledged = false,
                IsCleared = false
            };
        }

        /// <summary>
        /// 触发报警
        /// </summary>
        private void TriggerAlert(Alert alert)
        {
            lock (_alertLock)
            {
                // 检查是否已有相同的活动报警
                var existingAlert = _activeAlerts.FirstOrDefault(a =>
                    a.DeviceId == alert.DeviceId &&
                    a.Type == alert.Type &&
                    a.DataPointId == alert.DataPointId &&
                    !a.IsCleared);

                if (existingAlert == null)
                {
                    _activeAlerts.Add(alert);

                    _logger.LogWarning("触发报警: {AlertTitle} - {AlertMessage} (设备: {DeviceId})",
                        alert.Title, alert.Message, alert.DeviceId);

                    // 触发报警事件
                    AlertTriggered?.Invoke(this, new AlertTriggeredEventArgs(alert));
                }
            }
        }

        /// <summary>
        /// 初始化默认报警规则
        /// </summary>
        private void InitializeDefaultAlertRules()
        {
            // 设备离线报警规则
            AddAlertRule(new AlertRule
            {
                Id = "device_offline",
                Name = "设备离线报警",
                Type = AlertType.DeviceOffline,
                Severity = AlertSeverity.Warning,
                IsEnabled = true,
                Description = "当设备状态变为离线时触发报警"
            });

            // 设备错误报警规则
            AddAlertRule(new AlertRule
            {
                Id = "device_error",
                Name = "设备错误报警",
                Type = AlertType.DeviceError,
                Severity = AlertSeverity.Critical,
                IsEnabled = true,
                Description = "当设备状态变为错误时触发报警"
            });

            // 连接超时报警规则
            AddAlertRule(new AlertRule
            {
                Id = "connection_timeout",
                Name = "连接超时报警",
                Type = AlertType.ConnectionTimeout,
                Severity = AlertSeverity.High,
                IsEnabled = true,
                Description = "当设备连接超时时触发报警"
            });

            // 数据质量报警规则
            AddAlertRule(new AlertRule
            {
                Id = "data_quality",
                Name = "数据质量报警",
                Type = AlertType.DataQuality,
                Severity = AlertSeverity.Medium,
                IsEnabled = true,
                Description = "当数据质量异常时触发报警"
            });

            // 通信错误报警规则
            AddAlertRule(new AlertRule
            {
                Id = "communication_error",
                Name = "通信错误报警",
                Type = AlertType.CommunicationError,
                Severity = AlertSeverity.High,
                IsEnabled = true,
                Description = "当通信发生错误时触发报警"
            });
        }
    }
}