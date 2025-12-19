namespace DB_Core.Models.DTOs
{
    /// <summary>
    /// 权限检查请求DTO
    /// </summary>
    public class PermissionCheckRequest
    {
        /// <summary>
        /// 用户ID
        /// </summary>
        public int UserId { get; set; }
        
        /// <summary>
        /// 资源名称
        /// </summary>
        public string Resource { get; set; }
        
        /// <summary>
        /// 操作名称
        /// </summary>
        public string Action { get; set; }
        
        /// <summary>
        /// 资源ID（可选，用于特定资源的权限检查）
        /// </summary>
        public int? ResourceId { get; set; }
    }
}