using DB_Core.Models.Services;
using Microsoft.Extensions.DependencyInjection;
using System;

namespace DB_Core.Models.Extensions
{
    /// <summary>
    /// 权限服务扩展方法
    /// </summary>
    public static class PermissionServiceExtensions
    {
        /// <summary>
        /// 添加权限管理服务
        /// </summary>
        /// <param name="services">服务集合</param>
        /// <returns>服务集合</returns>
        public static IServiceCollection AddPermissionServices(this IServiceCollection services)
        {
            if (services == null)
                throw new ArgumentNullException(nameof(services));

            // 注册权限相关服务
            services.AddScoped<IPermissionContextService, PermissionContextService>();
            services.AddScoped<IPermissionInterceptorService, PermissionInterceptorService>();
            services.AddSingleton<IPermissionChangeNotificationService, PermissionChangeNotificationService>();
            
            // 注册权限管理服务
            services.AddScoped<IAuthorizationService, AuthorizationService>();
            services.AddScoped<IRoleManagementService, RoleManagementService>();
            services.AddScoped<IPermissionManagementService, PermissionManagementService>();
            services.AddScoped<IUserManagementService, UserManagementService>();
            services.AddScoped<IAuthenticationService, AuthenticationService>();
            services.AddScoped<ISystemInitializationService, SystemInitializationService>();

            return services;
        }

        /// <summary>
        /// 添加权限管理服务（带配置）
        /// </summary>
        /// <param name="services">服务集合</param>
        /// <param name="configureOptions">配置选项</param>
        /// <returns>服务集合</returns>
        public static IServiceCollection AddPermissionServices(this IServiceCollection services, 
            Action<PermissionServiceOptions> configureOptions)
        {
            if (services == null)
                throw new ArgumentNullException(nameof(services));

            var options = new PermissionServiceOptions();
            configureOptions?.Invoke(options);

            services.AddSingleton(options);
            services.AddPermissionServices();

            return services;
        }
    }

    /// <summary>
    /// 权限服务配置选项
    /// </summary>
    public class PermissionServiceOptions
    {
        /// <summary>
        /// 是否启用权限缓存
        /// </summary>
        public bool EnablePermissionCache { get; set; } = true;

        /// <summary>
        /// 权限缓存过期时间（分钟）
        /// </summary>
        public int PermissionCacheExpirationMinutes { get; set; } = 30;

        /// <summary>
        /// 是否启用权限变更通知
        /// </summary>
        public bool EnablePermissionChangeNotification { get; set; } = true;

        /// <summary>
        /// 权限变更历史保留数量
        /// </summary>
        public int PermissionChangeHistoryLimit { get; set; } = 100;

        /// <summary>
        /// 是否启用匿名访问
        /// </summary>
        public bool EnableAnonymousAccess { get; set; } = false;

        /// <summary>
        /// 默认管理员角色名称
        /// </summary>
        public string DefaultAdminRoleName { get; set; } = "Administrator";

        /// <summary>
        /// 默认用户角色名称
        /// </summary>
        public string DefaultUserRoleName { get; set; } = "User";
    }
}