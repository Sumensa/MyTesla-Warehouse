using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace DB_Core.Models.Services
{
    /// <summary>
    /// 权限变更通知事件参数
    /// </summary>
    public class PermissionChangedEventArgs : EventArgs
    {
        public int UserId { get; set; }
        public string ChangeType { get; set; } // "RoleAssigned", "RoleRemoved", "PermissionChanged"
        public string Details { get; set; }
        public DateTime Timestamp { get; set; }
    }

    /// <summary>
    /// 权限变更通知服务接口
    /// </summary>
    public interface IPermissionChangeNotificationService
    {
        /// <summary>
        /// 权限变更事件
        /// </summary>
        event EventHandler<PermissionChangedEventArgs> PermissionChanged;
        
        /// <summary>
        /// 通知用户权限变更
        /// </summary>
        /// <param name="userId">用户ID</param>
        /// <param name="changeType">变更类型</param>
        /// <param name="details">变更详情</param>
        Task NotifyPermissionChangedAsync(int userId, string changeType, string details);
        
        /// <summary>
        /// 通知多个用户权限变更
        /// </summary>
        /// <param name="userIds">用户ID列表</param>
        /// <param name="changeType">变更类型</param>
        /// <param name="details">变更详情</param>
        Task NotifyPermissionChangedAsync(IEnumerable<int> userIds, string changeType, string details);
        
        /// <summary>
        /// 订阅用户权限变更通知
        /// </summary>
        /// <param name="userId">用户ID</param>
        /// <param name="callback">回调函数</param>
        void SubscribeUserPermissionChanges(int userId, Action<PermissionChangedEventArgs> callback);
        
        /// <summary>
        /// 取消订阅用户权限变更通知
        /// </summary>
        /// <param name="userId">用户ID</param>
        void UnsubscribeUserPermissionChanges(int userId);
        
        /// <summary>
        /// 获取用户的权限变更历史
        /// </summary>
        /// <param name="userId">用户ID</param>
        /// <param name="limit">限制数量</param>
        /// <returns>权限变更历史</returns>
        Task<IEnumerable<PermissionChangedEventArgs>> GetUserPermissionChangeHistoryAsync(int userId, int limit = 50);
    }

    /// <summary>
    /// 权限变更通知服务实现
    /// </summary>
    public class PermissionChangeNotificationService : IPermissionChangeNotificationService
    {
        private readonly ConcurrentDictionary<int, List<Action<PermissionChangedEventArgs>>> _userSubscriptions;
        private readonly ConcurrentDictionary<int, List<PermissionChangedEventArgs>> _changeHistory;
        private readonly object _lockObject = new object();

        /// <summary>
        /// 权限变更事件
        /// </summary>
        public event EventHandler<PermissionChangedEventArgs> PermissionChanged;

        public PermissionChangeNotificationService()
        {
            _userSubscriptions = new ConcurrentDictionary<int, List<Action<PermissionChangedEventArgs>>>();
            _changeHistory = new ConcurrentDictionary<int, List<PermissionChangedEventArgs>>();
        }

        /// <summary>
        /// 通知用户权限变更
        /// </summary>
        /// <param name="userId">用户ID</param>
        /// <param name="changeType">变更类型</param>
        /// <param name="details">变更详情</param>
        public async Task NotifyPermissionChangedAsync(int userId, string changeType, string details)
        {
            await Task.Run(() =>
            {
                var eventArgs = new PermissionChangedEventArgs
                {
                    UserId = userId,
                    ChangeType = changeType,
                    Details = details,
                    Timestamp = DateTime.UtcNow
                };

                // 记录变更历史
                RecordPermissionChange(eventArgs);

                // 触发全局事件
                PermissionChanged?.Invoke(this, eventArgs);

                // 通知特定用户的订阅者
                if (_userSubscriptions.TryGetValue(userId, out var callbacks))
                {
                    lock (_lockObject)
                    {
                        foreach (var callback in callbacks.ToArray())
                        {
                            try
                            {
                                callback(eventArgs);
                            }
                            catch
                            {
                                // 忽略回调异常，避免影响其他订阅者
                            }
                        }
                    }
                }
            });
        }

        /// <summary>
        /// 通知多个用户权限变更
        /// </summary>
        /// <param name="userIds">用户ID列表</param>
        /// <param name="changeType">变更类型</param>
        /// <param name="details">变更详情</param>
        public async Task NotifyPermissionChangedAsync(IEnumerable<int> userIds, string changeType, string details)
        {
            var tasks = new List<Task>();
            foreach (var userId in userIds)
            {
                tasks.Add(NotifyPermissionChangedAsync(userId, changeType, details));
            }
            await Task.WhenAll(tasks);
        }

        /// <summary>
        /// 订阅用户权限变更通知
        /// </summary>
        /// <param name="userId">用户ID</param>
        /// <param name="callback">回调函数</param>
        public void SubscribeUserPermissionChanges(int userId, Action<PermissionChangedEventArgs> callback)
        {
            if (callback == null)
                return;

            _userSubscriptions.AddOrUpdate(userId,
                new List<Action<PermissionChangedEventArgs>> { callback },
                (key, existing) =>
                {
                    lock (_lockObject)
                    {
                        existing.Add(callback);
                        return existing;
                    }
                });
        }

        /// <summary>
        /// 取消订阅用户权限变更通知
        /// </summary>
        /// <param name="userId">用户ID</param>
        public void UnsubscribeUserPermissionChanges(int userId)
        {
            _userSubscriptions.TryRemove(userId, out _);
        }

        /// <summary>
        /// 获取用户的权限变更历史
        /// </summary>
        /// <param name="userId">用户ID</param>
        /// <param name="limit">限制数量</param>
        /// <returns>权限变更历史</returns>
        public async Task<IEnumerable<PermissionChangedEventArgs>> GetUserPermissionChangeHistoryAsync(int userId, int limit = 50)
        {
            await Task.CompletedTask; // 保持异步接口一致性

            if (_changeHistory.TryGetValue(userId, out var history))
            {
                lock (_lockObject)
                {
                    return history.OrderByDescending(h => h.Timestamp).Take(limit).ToList();
                }
            }

            return new List<PermissionChangedEventArgs>();
        }

        /// <summary>
        /// 记录权限变更历史
        /// </summary>
        /// <param name="eventArgs">权限变更事件参数</param>
        private void RecordPermissionChange(PermissionChangedEventArgs eventArgs)
        {
            _changeHistory.AddOrUpdate(eventArgs.UserId,
                new List<PermissionChangedEventArgs> { eventArgs },
                (key, existing) =>
                {
                    lock (_lockObject)
                    {
                        existing.Add(eventArgs);
                        
                        // 保持历史记录数量在合理范围内（最多保留100条）
                        if (existing.Count > 100)
                        {
                            existing = existing.OrderByDescending(e => e.Timestamp).Take(100).ToList();
                        }
                        
                        return existing;
                    }
                });
        }
    }
}