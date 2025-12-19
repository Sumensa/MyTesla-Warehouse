using System;

namespace DB_Core.Models.Attributes
{
    /// <summary>
    /// 权限验证特性
    /// </summary>
    [AttributeUsage(AttributeTargets.Method | AttributeTargets.Class, AllowMultiple = false)]
    public class RequirePermissionAttribute : Attribute
    {
        /// <summary>
        /// 资源名称
        /// </summary>
        public string Resource { get; }
        
        /// <summary>
        /// 操作名称
        /// </summary>
        public string Action { get; }
        
        /// <summary>
        /// 权限描述
        /// </summary>
        public string Description { get; set; }
        
        /// <summary>
        /// 是否允许匿名访问
        /// </summary>
        public bool AllowAnonymous { get; set; } = false;

        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="resource">资源名称</param>
        /// <param name="action">操作名称</param>
        public RequirePermissionAttribute(string resource, string action)
        {
            Resource = resource ?? throw new ArgumentNullException(nameof(resource));
            Action = action ?? throw new ArgumentNullException(nameof(action));
        }
    }
}