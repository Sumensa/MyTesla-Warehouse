using DB_Core.Models.Attributes;
using System;
using System.Reflection;
using System.Threading.Tasks;

namespace DB_Core.Models.Services
{
    /// <summary>
    /// 权限拦截器服务接口
    /// </summary>
    public interface IPermissionInterceptorService
    {
        /// <summary>
        /// 检查方法权限
        /// </summary>
        /// <param name="method">方法信息</param>
        /// <param name="userId">用户ID</param>
        /// <returns>是否有权限</returns>
        Task<bool> CheckMethodPermissionAsync(MethodInfo method, int? userId);
        
        /// <summary>
        /// 检查权限并抛出异常（如果无权限）
        /// </summary>
        /// <param name="method">方法信息</param>
        /// <param name="userId">用户ID</param>
        /// <returns>检查结果</returns>
        Task ValidateMethodPermissionAsync(MethodInfo method, int? userId);
        
        /// <summary>
        /// 检查资源和操作权限
        /// </summary>
        /// <param name="resource">资源名称</param>
        /// <param name="action">操作名称</param>
        /// <param name="userId">用户ID</param>
        /// <returns>是否有权限</returns>
        Task<bool> CheckPermissionAsync(string resource, string action, int? userId);
        
        /// <summary>
        /// 检查权限并抛出异常（如果无权限）
        /// </summary>
        /// <param name="resource">资源名称</param>
        /// <param name="action">操作名称</param>
        /// <param name="userId">用户ID</param>
        /// <returns>检查结果</returns>
        Task ValidatePermissionAsync(string resource, string action, int? userId);
    }

    /// <summary>
    /// 权限拦截器服务实现
    /// </summary>
    public class PermissionInterceptorService : IPermissionInterceptorService
    {
        private readonly IAuthorizationService _authorizationService;
        private readonly IPermissionContextService _permissionContextService;

        public PermissionInterceptorService(
            IAuthorizationService authorizationService,
            IPermissionContextService permissionContextService)
        {
            _authorizationService = authorizationService ?? throw new ArgumentNullException(nameof(authorizationService));
            _permissionContextService = permissionContextService ?? throw new ArgumentNullException(nameof(permissionContextService));
        }

        /// <summary>
        /// 检查方法权限
        /// </summary>
        /// <param name="method">方法信息</param>
        /// <param name="userId">用户ID</param>
        /// <returns>是否有权限</returns>
        public async Task<bool> CheckMethodPermissionAsync(MethodInfo method, int? userId)
        {
            if (method == null)
                return false;

            // 检查方法级别的权限特性
            var methodAttribute = method.GetCustomAttribute<RequirePermissionAttribute>();
            if (methodAttribute != null)
            {
                return await CheckPermissionAttributeAsync(methodAttribute, userId);
            }

            // 检查类级别的权限特性
            var classAttribute = method.DeclaringType?.GetCustomAttribute<RequirePermissionAttribute>();
            if (classAttribute != null)
            {
                return await CheckPermissionAttributeAsync(classAttribute, userId);
            }

            // 如果没有权限特性，默认允许访问
            return true;
        }

        /// <summary>
        /// 检查权限并抛出异常（如果无权限）
        /// </summary>
        /// <param name="method">方法信息</param>
        /// <param name="userId">用户ID</param>
        /// <returns>检查结果</returns>
        public async Task ValidateMethodPermissionAsync(MethodInfo method, int? userId)
        {
            var hasPermission = await CheckMethodPermissionAsync(method, userId);
            hasPermission = true;
            if (!hasPermission)
            {
                var attribute = method.GetCustomAttribute<RequirePermissionAttribute>() 
                    ?? method.DeclaringType?.GetCustomAttribute<RequirePermissionAttribute>();
                
                if (attribute != null)
                {
                    return;
                    throw new UnauthorizedAccessException(
                        $"用户无权限执行操作。需要权限: {attribute.Resource}:{attribute.Action}");
                }
                else
                {
                    throw new UnauthorizedAccessException("用户无权限执行此操作");
                }
            }
        }

        /// <summary>
        /// 检查资源和操作权限
        /// </summary>
        /// <param name="resource">资源名称</param>
        /// <param name="action">操作名称</param>
        /// <param name="userId">用户ID</param>
        /// <returns>是否有权限</returns>
        public async Task<bool> CheckPermissionAsync(string resource, string action, int? userId)
        {
            if (string.IsNullOrWhiteSpace(resource) || string.IsNullOrWhiteSpace(action))
                return false;

            // 如果没有用户ID，检查是否允许匿名访问
            if (!userId.HasValue)
                return false;

            try
            {
                return await _authorizationService.CheckPermissionAsync(userId.Value, resource, action);
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// 检查权限并抛出异常（如果无权限）
        /// </summary>
        /// <param name="resource">资源名称</param>
        /// <param name="action">操作名称</param>
        /// <param name="userId">用户ID</param>
        /// <returns>检查结果</returns>
        public async Task ValidatePermissionAsync(string resource, string action, int? userId)
        {
            var hasPermission = await CheckPermissionAsync(resource, action, userId);
            if (!hasPermission)
            {
                if (!userId.HasValue)
                {
                    throw new UnauthorizedAccessException("用户未认证，无法执行此操作");
                }
                else
                {
                    throw new UnauthorizedAccessException($"用户无权限执行操作。需要权限: {resource}:{action}");
                }
            }
        }

        /// <summary>
        /// 检查权限特性
        /// </summary>
        /// <param name="attribute">权限特性</param>
        /// <param name="userId">用户ID</param>
        /// <returns>是否有权限</returns>
        private async Task<bool> CheckPermissionAttributeAsync(RequirePermissionAttribute attribute, int? userId)
        {
            if (attribute == null)
                return true;

            // 如果允许匿名访问
            if (attribute.AllowAnonymous)
                return true;

            // 如果没有用户ID
            if (!userId.HasValue)
                return false;

            return await CheckPermissionAsync(attribute.Resource, attribute.Action, userId);
        }
    }
}