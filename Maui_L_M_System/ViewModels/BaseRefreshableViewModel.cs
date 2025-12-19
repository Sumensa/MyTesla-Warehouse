using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using Maui_L_M_System.Services;
using Microsoft.Maui.Controls;
using CommunityToolkit.Mvvm;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Maui_L_M_System.ViewModels
{
    /// <summary>
    /// 可刷新的基础ViewModel
    /// 提供统一的后台数据更新机制
    /// </summary>
    public abstract partial class BaseRefreshableViewModel : ObservableObject, IDisposable
    {
        protected readonly GlobalBackgroundUpdateService _backgroundUpdateService;
        protected string _taskId;
        private bool _disposed = false;

        protected BaseRefreshableViewModel(GlobalBackgroundUpdateService backgroundUpdateService)
        {
            _backgroundUpdateService = backgroundUpdateService ?? throw new ArgumentNullException(nameof(backgroundUpdateService));
            _taskId = $"{GetType().Name}_{Guid.NewGuid():N}";
        }

        /// <summary>
        /// 注册后台更新任务
        /// </summary>
        /// <param name="intervalSeconds">更新间隔（秒）</param>
        /// <param name="enabled">是否启用</param>
        protected void RegisterBackgroundUpdate(int intervalSeconds, bool enabled = false)
        {
            _backgroundUpdateService.RegisterUpdateTask(_taskId, OnBackgroundUpdateAsync, intervalSeconds, enabled);
        }

        /// <summary>
        /// 启用/禁用后台更新
        /// </summary>
        /// <param name="enabled">是否启用</param>
        protected void SetBackgroundUpdateEnabled(bool enabled)
        {
            _backgroundUpdateService.SetTaskEnabled(_taskId, enabled);
        }

        /// <summary>
        /// 更新后台更新间隔
        /// </summary>
        /// <param name="intervalSeconds">新的间隔时间</param>
        protected void UpdateBackgroundInterval(int intervalSeconds)
        {
            _backgroundUpdateService.UpdateTaskInterval(_taskId, intervalSeconds);
        }

        /// <summary>
        /// 立即执行后台更新
        /// </summary>
        protected async Task ExecuteBackgroundUpdateImmediately()
        {
            await _backgroundUpdateService.ExecuteTaskImmediately(_taskId);
        }

        /// <summary>
        /// 后台更新方法，子类需要实现
        /// </summary>
        protected abstract Task OnBackgroundUpdateAsync();

        /// <summary>
        /// 在主线程更新UI集合
        /// </summary>
        /// <param name="updateAction">UI更新操作</param>
        protected async Task UpdateUICollectionAsync(Action updateAction)
        {
            await _backgroundUpdateService.UpdateUIAsync(updateAction);
        }

        /// <summary>
        /// 在主线程更新UI集合（异步版本）
        /// </summary>
        /// <param name="updateAction">UI更新操作</param>
        protected async Task UpdateUICollectionAsync(Func<Task> updateAction)
        {
            await _backgroundUpdateService.UpdateUIAsync(updateAction);
        }

        /// <summary>
        /// 显示错误信息（需要在主线程调用）
        /// </summary>
        protected async Task ShowErrorAsync(string title, string message)
        {
            await _backgroundUpdateService.UpdateUIAsync(async () =>
            {
                await Application.Current.MainPage.DisplayAlert(title, message, "确定");
            });
        }

        /// <summary>
        /// 显示成功信息（需要在主线程调用）
        /// </summary>
        protected async Task ShowSuccessAsync(string title, string message)
        {
            await _backgroundUpdateService.UpdateUIAsync(async () =>
            {
                await Application.Current.MainPage.DisplayAlert(title, message, "确定");
            });
        }

        #region IDisposable

        public virtual void Dispose()
        {
            if (!_disposed)
            {
                _backgroundUpdateService?.UnregisterUpdateTask(_taskId);
                _disposed = true;
            }
        }

        #endregion
    }
}