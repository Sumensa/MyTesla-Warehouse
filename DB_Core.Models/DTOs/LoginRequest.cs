using System.ComponentModel.DataAnnotations;

namespace DB_Core.Models.DTOs
{
    /// <summary>
    /// 登录请求DTO
    /// </summary>
    public class LoginRequest
    {
        [Required(ErrorMessage = "用户名不能为空")]
        public string Username { get; set; }
        
        [Required(ErrorMessage = "密码不能为空")]
        public string Password { get; set; }
        
        /// <summary>
        /// 记住我
        /// </summary>
        public bool RememberMe { get; set; } = false;
    }
}