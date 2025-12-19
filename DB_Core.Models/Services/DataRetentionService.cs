using DB_Core.Models.Enums;
using DB_Core.Models.Interfaces.Repositories;
using DB_Core.Models.Models;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace DB_Core.Models.Services
{
    /// <summary>
    /// 数据保存策略服务
    /// </summary>
    public class DataRetentionService
    {
        private readonly IDataRetentionPolicyRepository _policyRepository;
        private readonly IHistoricalDataRepository _historicalDataRepository;
        private readonly ILogger<DataRetentionService> _logger;
        
        /// <summary>
        /// 构造函数
        /// </summary>
        public DataRetentionService(
            IDataRetentionPolicyRepository policyRepository,
            IHistoricalDataRepository historicalDataRepository,
            ILogger<DataRetentionService> logger)
        {
            _policyRepository = policyRepository ?? throw new ArgumentNullException(nameof(policyRepository));
            _historicalDataRepository = historicalDataRepository ?? throw new ArgumentNullException(nameof(historicalDataRepository));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }
        
        /// <summary>
        /// 获取设备的数据保存策略
        /// </summary>
        /// <param name="deviceId">设备ID</param>
        /// <returns>数据保存策略</returns>
        public async Task<DataRetentionPolicy> GetDeviceRetentionPolicyAsync(int deviceId)
        {
            try
            {
                var policies = await _policyRepository.GetPoliciesByDeviceIdAsync(deviceId);
                var enabledPolicy = policies.FirstOrDefault(p => p.IsEnabled);
                
                if (enabledPolicy != null)
                {
                    return enabledPolicy;
                }
                
                // 如果没有配置策略，返回默认策略
                return GetDefaultRetentionPolicy(deviceId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "获取设备 {DeviceId} 的数据保存策略失败", deviceId);
                return GetDefaultRetentionPolicy(deviceId);
            }
        }
        
        /// <summary>
        /// 创建或更新数据保存策略
        /// </summary>
        /// <param name="policy">数据保存策略</param>
        /// <returns>操作结果</returns>
        public async Task<bool> CreateOrUpdateRetentionPolicyAsync(DataRetentionPolicy policy)
        {
            try
            {
                if (policy == null)
                    throw new ArgumentNullException(nameof(policy));
                
                // 验证策略参数
                ValidateRetentionPolicy(policy);
                
                // 检查是否已存在策略
                var existingPolicy = await _policyRepository.GetByDeviceIdAsync(policy.DeviceId);
                
                if (existingPolicy != null)
                {
                    // 更新现有策略
                    existingPolicy.RetentionDays = policy.RetentionDays;
                    existingPolicy.SamplingIntervalMs = policy.SamplingIntervalMs;
                    existingPolicy.IsEnabled = policy.IsEnabled;
                    existingPolicy.UpdatedAt = DateTime.UtcNow;
                    
                    return await _policyRepository.UpdateAsync(existingPolicy);
                }
                else
                {
                    // 创建新策略
                    policy.CreatedAt = DateTime.UtcNow;
                    policy.UpdatedAt = DateTime.UtcNow;
                    
                    var id = await _policyRepository.AddAsync(policy);
                    return id > 0;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "创建或更新数据保存策略失败: 设备 {DeviceId}", policy?.DeviceId);
                return false;
            }
        }
        
        /// <summary>
        /// 检查是否应该保存数据
        /// </summary>
        /// <param name="deviceId">设备ID</param>
        /// <param name="dataPointId">数据点ID</param>
        /// <param name="lastSaveTime">上次保存时间</param>
        /// <returns>是否应该保存</returns>
        public async Task<bool> ShouldSaveDataAsync(int deviceId, int dataPointId, DateTime? lastSaveTime)
        {
            try
            {
                var policy = await GetDeviceRetentionPolicyAsync(deviceId);
                
                if (!policy.IsEnabled)
                    return false;
                
                // 如果是第一次保存，直接保存
                if (!lastSaveTime.HasValue)
                    return true;
                
                // 检查采样间隔
                var timeSinceLastSave = DateTime.Now - lastSaveTime.Value;
                return timeSinceLastSave.TotalMilliseconds >= policy.SamplingIntervalMs;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "检查数据保存条件失败: 设备 {DeviceId}, 数据点 {DataPointId}", deviceId, dataPointId);
                return false;
            }
        }
        
        /// <summary>
        /// 保存历史数据
        /// </summary>
        /// <param name="deviceId">设备ID</param>
        /// <param name="dataPointId">数据点ID</param>
        /// <param name="value">数据值</param>
        /// <param name="quality">数据质量</param>
        /// <param name="timestamp">时间戳</param>
        /// <returns>保存结果</returns>
        public async Task<bool> SaveHistoricalDataAsync(int deviceId, int dataPointId, object value, DataQuality quality = DataQuality.Good, DateTime? timestamp = null)
        {
            try
            {
                var policy = await GetDeviceRetentionPolicyAsync(deviceId);
                
                if (!policy.IsEnabled)
                {
                    _logger.LogDebug("设备 {DeviceId} 的数据保存策略未启用，跳过保存", deviceId);
                    return false;
                }
                
                var historicalData = new HistoricalData
                {
                    DeviceId = deviceId,
                    DataPointId = dataPointId,
                    Value = value?.ToString() ?? string.Empty,
                    Timestamp = timestamp ?? DateTime.Now,
                    Quality = quality,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                };
                
                var id = await _historicalDataRepository.AddAsync(historicalData);
                
                if (id > 0)
                {
                    _logger.LogDebug("成功保存历史数据: 设备 {DeviceId}, 数据点 {DataPointId}, 值 {Value}", 
                        deviceId, dataPointId, value);
                    return true;
                }
                
                return false;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "保存历史数据失败: 设备 {DeviceId}, 数据点 {DataPointId}", deviceId, dataPointId);
                return false;
            }
        }
        
        /// <summary>
        /// 批量保存历史数据
        /// </summary>
        /// <param name="historicalDataList">历史数据列表</param>
        /// <returns>保存成功的数量</returns>
        public async Task<int> BatchSaveHistoricalDataAsync(IEnumerable<HistoricalData> historicalDataList)
        {
            if (historicalDataList == null || !historicalDataList.Any())
                return 0;
            
            int successCount = 0;
            
            try
            {
                foreach (var data in historicalDataList)
                {
                    var policy = await GetDeviceRetentionPolicyAsync(data.DeviceId);
                    
                    if (!policy.IsEnabled)
                        continue;
                    
                    data.CreatedAt = DateTime.UtcNow;
                    data.UpdatedAt = DateTime.UtcNow;
                    
                    var id = await _historicalDataRepository.AddAsync(data);
                    if (id > 0)
                        successCount++;
                }
                
                _logger.LogInformation("批量保存历史数据完成: 总数 {Total}, 成功 {Success}", 
                    historicalDataList.Count(), successCount);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "批量保存历史数据异常");
            }
            
            return successCount;
        }
        
        /// <summary>
        /// 清理过期数据
        /// </summary>
        /// <returns>清理的数据条数</returns>
        public async Task<long> CleanupExpiredDataAsync()
        {
            long totalCleaned = 0;
            
            try
            {
                var policies = await _policyRepository.GetEnabledPoliciesAsync();
                
                foreach (var policy in policies)
                {
                    if (policy.RetentionDays <= 0) // -1 表示永久保存
                        continue;
                    
                    var cutoffTime = DateTime.Now.AddDays(-policy.RetentionDays);
                    
                    // 获取需要清理的数据数量
                    var expiredDataCount = await _historicalDataRepository.GetExpiredDataCountAsync(policy.DeviceId, cutoffTime);
                    
                    if (expiredDataCount > 0)
                    {
                        // 删除过期数据
                        var deletedCount = await _historicalDataRepository.DeleteExpiredDataAsync(policy.DeviceId, cutoffTime);
                        totalCleaned += deletedCount;
                        
                        _logger.LogInformation("清理设备 {DeviceId} 过期数据: {Count} 条", policy.DeviceId, deletedCount);
                    }
                }
                
                if (totalCleaned > 0)
                {
                    _logger.LogInformation("数据清理完成，总共清理 {TotalCleaned} 条过期数据", totalCleaned);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "清理过期数据异常");
            }
            
            return totalCleaned;
        }
        
        /// <summary>
        /// 获取数据存储统计信息
        /// </summary>
        /// <param name="deviceId">设备ID</param>
        /// <returns>存储统计信息</returns>
        public async Task<DataStorageStatistics> GetStorageStatisticsAsync(int deviceId)
        {
            try
            {
                var policy = await GetDeviceRetentionPolicyAsync(deviceId);
                var totalCount = await _historicalDataRepository.GetDataCountByDeviceAsync(deviceId);
                
                var statistics = new DataStorageStatistics
                {
                    DeviceId = deviceId,
                    TotalDataCount = totalCount,
                    RetentionDays = policy.RetentionDays,
                    SamplingIntervalMs = policy.SamplingIntervalMs,
                    IsEnabled = policy.IsEnabled
                };
                
                // 计算预估存储大小（简化计算）
                statistics.EstimatedStorageSizeKB = totalCount * 0.1; // 假设每条数据约100字节
                
                // 如果有保存期限，计算预期数据量
                if (policy.RetentionDays > 0)
                {
                    var dailyDataCount = (24 * 60 * 60 * 1000) / policy.SamplingIntervalMs; // 每天的数据点数
                    statistics.ExpectedDataCount = dailyDataCount * policy.RetentionDays;
                }
                
                return statistics;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "获取存储统计信息失败: 设备 {DeviceId}", deviceId);
                return new DataStorageStatistics { DeviceId = deviceId };
            }
        }
        
        /// <summary>
        /// 验证数据保存策略
        /// </summary>
        /// <param name="policy">数据保存策略</param>
        private void ValidateRetentionPolicy(DataRetentionPolicy policy)
        {
            if (policy.DeviceId <= 0)
                throw new ArgumentException("设备ID必须大于0", nameof(policy.DeviceId));
            
            if (policy.RetentionDays < -1)
                throw new ArgumentException("保存天数必须大于等于-1（-1表示永久保存）", nameof(policy.RetentionDays));
            
            if (policy.SamplingIntervalMs < 100)
                throw new ArgumentException("采样间隔不能小于100毫秒", nameof(policy.SamplingIntervalMs));
            
            if (policy.SamplingIntervalMs > 24 * 60 * 60 * 1000)
                throw new ArgumentException("采样间隔不能大于24小时", nameof(policy.SamplingIntervalMs));
        }
        
        /// <summary>
        /// 获取默认数据保存策略
        /// </summary>
        /// <param name="deviceId">设备ID</param>
        /// <returns>默认策略</returns>
        private DataRetentionPolicy GetDefaultRetentionPolicy(int deviceId)
        {
            return new DataRetentionPolicy
            {
                DeviceId = deviceId,
                RetentionDays = 30, // 默认保存30天
                SamplingIntervalMs = 1000, // 默认1秒采样间隔
                IsEnabled = true
            };
        }
    }
    
    /// <summary>
    /// 数据存储统计信息
    /// </summary>
    public class DataStorageStatistics
    {
        /// <summary>
        /// 设备ID
        /// </summary>
        public int DeviceId { get; set; }
        
        /// <summary>
        /// 总数据条数
        /// </summary>
        public long TotalDataCount { get; set; }
        
        /// <summary>
        /// 预期数据条数
        /// </summary>
        public long ExpectedDataCount { get; set; }
        
        /// <summary>
        /// 预估存储大小（KB）
        /// </summary>
        public double EstimatedStorageSizeKB { get; set; }
        
        /// <summary>
        /// 保存天数
        /// </summary>
        public int RetentionDays { get; set; }
        
        /// <summary>
        /// 采样间隔（毫秒）
        /// </summary>
        public int SamplingIntervalMs { get; set; }
        
        /// <summary>
        /// 是否启用
        /// </summary>
        public bool IsEnabled { get; set; }
    }
}