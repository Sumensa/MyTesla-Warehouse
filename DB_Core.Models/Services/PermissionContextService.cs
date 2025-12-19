using System;
using System.Threading;

namespace DB_Core.Models.Services
{
    /// <summary>
    /// 权限上下文服务接口
    /// </summary>
    public interface IPermissionContextService
    {
        /// <summary>
        /// 当前用户ID
        /// </summary>
        int? CurrentUserId { get; }
        
        /// <summary>
        /// 设置当前用户
        /// </summary>
        /// <param name="userId">用户ID</param>
        void SetCurrentUser(int userId);
        
        /// <summary>
        /// 清除当前用户
        /// </summary>
        void ClearCurrentUser();
        
        /// <summary>
        /// 检查是否已认证
        /// </summary>
        /// <returns>是否已认证</returns>
        bool IsAuthenticated();
    }

    /// <summary>
    /// 权限上下文服务实现
    /// </summary>
    public class PermissionContextService : IPermissionContextService
    {
        private readonly AsyncLocal<int?> _currentUserId = new AsyncLocal<int?>();

        /// <summary>
        /// 当前用户ID
        /// </summary>
        public int? CurrentUserId => _currentUserId.Value;

        /// <summary>
        /// 设置当前用户
        /// </summary>
        /// <param name="userId">用户ID</param>
        public void SetCurrentUser(int userId)
        {
            if (userId <= 0)
                throw new ArgumentException("用户ID必须大于0", nameof(userId));
                
            _currentUserId.Value = userId;
        }

        /// <summary>
        /// 清除当前用户
        /// </summary>
        public void ClearCurrentUser()
        {
            _currentUserId.Value = null;
        }

        /// <summary>
        /// 检查是否已认证
        /// </summary>
        /// <returns>是否已认证</returns>
        public bool IsAuthenticated()
        {
            return _currentUserId.Value.HasValue && _currentUserId.Value.Value > 0;
        }
    }
}