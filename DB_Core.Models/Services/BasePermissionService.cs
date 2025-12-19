using System;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;

namespace DB_Core.Models.Services
{
    /// <summary>
    /// 带权限检查的基础服务类
    /// </summary>
    public abstract class BasePermissionService
    {
        protected readonly IPermissionInterceptorService _permissionInterceptor;
        protected readonly IPermissionContextService _permissionContext;

        protected BasePermissionService(
            IPermissionInterceptorService permissionInterceptor,
            IPermissionContextService permissionContext)
        {
            _permissionInterceptor = permissionInterceptor ?? throw new ArgumentNullException(nameof(permissionInterceptor));
            _permissionContext = permissionContext ?? throw new ArgumentNullException(nameof(permissionContext));
        }

        /// <summary>
        /// 检查当前方法的权限
        /// </summary>
        /// <param name="methodName">方法名称（自动获取）</param>
        /// <returns>权限检查任务</returns>
        protected async Task CheckPermissionAsync([CallerMemberName] string methodName = null)
        {
            if (string.IsNullOrEmpty(methodName))
                return;

            var method = GetType().GetMethod(methodName);
            if (method != null)
            {
                await _permissionInterceptor.ValidateMethodPermissionAsync(method, _permissionContext.CurrentUserId);
            }
        }

        /// <summary>
        /// 检查指定资源和操作的权限
        /// </summary>
        /// <param name="resource">资源名称</param>
        /// <param name="action">操作名称</param>
        /// <returns>权限检查任务</returns>
        protected async Task CheckPermissionAsync(string resource, string action)
        {
            await _permissionInterceptor.ValidatePermissionAsync(resource, action, _permissionContext.CurrentUserId);
        }

        /// <summary>
        /// 检查当前方法的权限（返回布尔值）
        /// </summary>
        /// <param name="methodName">方法名称（自动获取）</param>
        /// <returns>是否有权限</returns>
        protected async Task<bool> HasPermissionAsync([CallerMemberName] string methodName = null)
        {
            if (string.IsNullOrEmpty(methodName))
                return true;

            var method = GetType().GetMethod(methodName);
            if (method != null)
            {
                return await _permissionInterceptor.CheckMethodPermissionAsync(method, _permissionContext.CurrentUserId);
            }

            return true;
        }

        /// <summary>
        /// 检查指定资源和操作的权限（返回布尔值）
        /// </summary>
        /// <param name="resource">资源名称</param>
        /// <param name="action">操作名称</param>
        /// <returns>是否有权限</returns>
        protected async Task<bool> HasPermissionAsync(string resource, string action)
        {
            return await _permissionInterceptor.CheckPermissionAsync(resource, action, _permissionContext.CurrentUserId);
        }

        /// <summary>
        /// 获取当前用户ID
        /// </summary>
        /// <returns>当前用户ID</returns>
        protected int GetCurrentUserId()
        {
            if (!_permissionContext.CurrentUserId.HasValue)
                throw new UnauthorizedAccessException("用户未认证");
                
            return _permissionContext.CurrentUserId.Value;
        }

        /// <summary>
        /// 检查是否已认证
        /// </summary>
        /// <returns>是否已认证</returns>
        protected bool IsAuthenticated()
        {
            return _permissionContext.IsAuthenticated();
        }
    }
}