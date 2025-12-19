using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Maui.ApplicationModel; // 添加这行

namespace Maui_L_M_System.Services
{
    /// <summary>
    /// 全局后台数据更新服务
    /// 统一管理所有页面的定时数据更新
    /// </summary>
    public class GlobalBackgroundUpdateService : IDisposable
    {
        private readonly Dictionary<string, UpdateTask> _updateTasks = new();
        private readonly Timer _globalTimer;
        private readonly object _lockObject = new object();
        private bool _disposed = false;

        public GlobalBackgroundUpdateService()
        {
            // 创建全局计时器，每秒检查一次
            _globalTimer = new Timer(OnTimerTick, null, TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(1));
        }

        /// <summary>
        /// 注册更新任务
        /// </summary>
        /// <param name="taskId">任务唯一标识</param>
        /// <param name="updateAction">更新委托</param>
        /// <param name="intervalSeconds">更新间隔（秒）</param>
        /// <param name="enabled">是否启用</param>
        public void RegisterUpdateTask(string taskId, Func<Task> updateAction, int intervalSeconds, bool enabled = true)
        {
            lock (_lockObject)
            {
                if (_updateTasks.ContainsKey(taskId))
                {
                    _updateTasks[taskId].UpdateAction = updateAction;
                    _updateTasks[taskId].IntervalSeconds = intervalSeconds;
                    _updateTasks[taskId].Enabled = enabled;
                    _updateTasks[taskId].LastUpdateTime = DateTime.Now; // 重置时间
                }
                else
                {
                    _updateTasks[taskId] = new UpdateTask
                    {
                        TaskId = taskId,
                        UpdateAction = updateAction,
                        IntervalSeconds = intervalSeconds,
                        Enabled = enabled,
                        LastUpdateTime = DateTime.Now
                    };
                }
            }
        }

        /// <summary>
        /// 启用/禁用更新任务
        /// </summary>
        /// <param name="taskId">任务标识</param>
        /// <param name="enabled">是否启用</param>
        public void SetTaskEnabled(string taskId, bool enabled)
        {
            lock (_lockObject)
            {
                if (_updateTasks.ContainsKey(taskId))
                {
                    _updateTasks[taskId].Enabled = enabled;
                    if (enabled)
                    {
                        _updateTasks[taskId].LastUpdateTime = DateTime.Now; // 重置时间
                    }
                }
            }
        }

        /// <summary>
        /// 更新任务间隔
        /// </summary>
        /// <param name="taskId">任务标识</param>
        /// <param name="intervalSeconds">新的间隔时间</param>
        public void UpdateTaskInterval(string taskId, int intervalSeconds)
        {
            lock (_lockObject)
            {
                if (_updateTasks.ContainsKey(taskId))
                {
                    _updateTasks[taskId].IntervalSeconds = intervalSeconds;
                    _updateTasks[taskId].LastUpdateTime = DateTime.Now; // 重置时间
                }
            }
        }

        /// <summary>
        /// 注销更新任务
        /// </summary>
        /// <param name="taskId">任务标识</param>
        public void UnregisterUpdateTask(string taskId)
        {
            lock (_lockObject)
            {
                _updateTasks.Remove(taskId);
            }
        }

        /// <summary>
        /// 立即执行指定任务
        /// </summary>
        /// <param name="taskId">任务标识</param>
        public async Task ExecuteTaskImmediately(string taskId)
        {
            UpdateTask task = null;
            lock (_lockObject)
            {
                if (_updateTasks.ContainsKey(taskId))
                {
                    task = _updateTasks[taskId];
                }
            }

            if (task != null && task.Enabled && !task.IsExecuting)
            {
                await ExecuteTask(task);
            }
        }

        /// <summary>
        /// 在主线程执行UI更新操作
        /// </summary>
        /// <param name="updateAction">UI更新操作</param>
        public async Task UpdateUIAsync(Action updateAction)
        {
            await MainThread.InvokeOnMainThreadAsync(updateAction);
        }

        /// <summary>
        /// 在主线程执行UI更新操作（异步版本）
        /// </summary>
        /// <param name="updateAction">UI更新操作</param>
        public async Task UpdateUIAsync(Func<Task> updateAction)
        {
            await MainThread.InvokeOnMainThreadAsync(updateAction);
        }

        /// <summary>
        /// 计时器回调
        /// </summary>
        private async void OnTimerTick(object state)
        {
            var tasksToExecute = new List<UpdateTask>();
            var currentTime = DateTime.Now;

            lock (_lockObject)
            {
                foreach (var task in _updateTasks.Values)
                {
                    if (task.Enabled && 
                        !task.IsExecuting && 
                        (currentTime - task.LastUpdateTime).TotalSeconds >= task.IntervalSeconds)
                    {
                        tasksToExecute.Add(task);
                    }
                }
            }

            // 并行执行所有需要更新的任务
            var executeTasks = tasksToExecute.Select(task => ExecuteTask(task));
            await Task.WhenAll(executeTasks);
        }

        /// <summary>
        /// 执行单个任务
        /// </summary>
        private async Task ExecuteTask(UpdateTask task)
        {
            try
            {
                task.IsExecuting = true;
                await task.UpdateAction();
                task.LastUpdateTime = DateTime.Now;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"后台更新任务 {task.TaskId} 执行失败: {ex.Message}");
            }
            finally
            {
                task.IsExecuting = false;
            }
        }

        public void Dispose()
        {
            if (!_disposed)
            {
                _globalTimer?.Dispose();
                lock (_lockObject)
                {
                    _updateTasks.Clear();
                }
                _disposed = true;
            }
        }
    }

    /// <summary>
    /// 更新任务信息
    /// </summary>
    internal class UpdateTask
    {
        public string TaskId { get; set; }
        public Func<Task> UpdateAction { get; set; }
        public int IntervalSeconds { get; set; }
        public bool Enabled { get; set; }
        public DateTime LastUpdateTime { get; set; }
        public bool IsExecuting { get; set; }
    }
}