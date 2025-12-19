using System;
using System.Collections.Generic;

namespace DB_Core.Models.DTOs
{
    /// <summary>
    /// 登录结果DTO
    /// </summary>
    public class LoginResult
    {
        /// <summary>
        /// 是否登录成功
        /// </summary>
        public bool IsSuccess { get; set; }
        
        /// <summary>
        /// 错误消息
        /// </summary>
        public string ErrorMessage { get; set; }
        
        /// <summary>
        /// 用户信息
        /// </summary>
        public UserInfo User { get; set; }
        
        /// <summary>
        /// 访问令牌
        /// </summary>
        public string AccessToken { get; set; }
        
        /// <summary>
        /// 令牌过期时间
        /// </summary>
        public DateTime? TokenExpiry { get; set; }
        
        /// <summary>
        /// 用户权限列表
        /// </summary>
        public List<string> Permissions { get; set; } = new List<string>();
        
        /// <summary>
        /// 用户角色列表
        /// </summary>
        public List<string> Roles { get; set; } = new List<string>();
    }
}