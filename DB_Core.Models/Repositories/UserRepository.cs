using DB_Core.Interfaces;
using DB_Core.Models.Models;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace DB_Core.Models.Repositories
{
    /// <summary>
    /// 用户仓储接口
    /// </summary>
    public interface IUserRepository : IGenericRepository<User, int>
    {
        /// <summary>
        /// 根据用户名获取用户
        /// </summary>
        Task<User> GetByUsernameAsync(string username);
        
        /// <summary>
        /// 根据邮箱获取用户
        /// </summary>
        Task<User> GetByEmailAsync(string email);
        
        /// <summary>
        /// 获取用户的所有角色
        /// </summary>
        Task<IEnumerable<Role>> GetUserRolesAsync(int userId);
        
        /// <summary>
        /// 获取用户的所有权限
        /// </summary>
        Task<IEnumerable<Permission>> GetUserPermissionsAsync(int userId);
        
        /// <summary>
        /// 检查用户是否有特定权限
        /// </summary>
        Task<bool> HasPermissionAsync(int userId, string resource, string action);
        
        /// <summary>
        /// 更新用户最后登录时间
        /// </summary>
        Task<bool> UpdateLastLoginAsync(int userId);
        
        /// <summary>
        /// 增加失败登录次数
        /// </summary>
        Task<bool> IncrementFailedLoginAttemptsAsync(int userId);
        
        /// <summary>
        /// 重置失败登录次数
        /// </summary>
        Task<bool> ResetFailedLoginAttemptsAsync(int userId);
        
        /// <summary>
        /// 锁定用户账户
        /// </summary>
        Task<bool> LockUserAccountAsync(int userId, System.DateTime lockUntil);
    }

    /// <summary>
    /// 用户仓储实现
    /// </summary>
    public class UserRepository : BaseRepository<User, int>, IUserRepository
    {
        public UserRepository(IGenericRepository<User, int> genericRepository) 
            : base(genericRepository)
        {
        }

        public async Task<User> GetByUsernameAsync(string username)
        {
            return await FirstOrDefaultAsync(u => u.Name == username);
        }

        public async Task<User> GetByEmailAsync(string email)
        {
            return await FirstOrDefaultAsync(u => u.Email == email && !u.IsDeleted);
        }

        public async Task<IEnumerable<Role>> GetUserRolesAsync(int userId)
        {
            // 这里需要通过联表查询获取用户角色
            // 由于当前框架限制，这里返回空集合，实际实现需要在服务层处理
            return new List<Role>();
        }

        public async Task<IEnumerable<Permission>> GetUserPermissionsAsync(int userId)
        {
            // 这里需要通过联表查询获取用户权限
            // 由于当前框架限制，这里返回空集合，实际实现需要在服务层处理
            return new List<Permission>();
        }

        public async Task<bool> HasPermissionAsync(int userId, string resource, string action)
        {
            // 这里需要通过联表查询检查权限
            // 由于当前框架限制，这里返回false，实际实现需要在服务层处理
            return false;
        }

        public async Task<bool> UpdateLastLoginAsync(int userId)
        {
            var user = await GetByIdAsync(userId);
            if (user != null)
            {
                user.LastLogin = System.DateTime.UtcNow;
                user.UpdatedAt = System.DateTime.UtcNow;
                return await UpdateAsync(user);
            }
            return false;
        }

        public async Task<bool> IncrementFailedLoginAttemptsAsync(int userId)
        {
            var user = await GetByIdAsync(userId);
            if (user != null)
            {
                user.FailedLoginAttempts++;
                user.UpdatedAt = System.DateTime.UtcNow;
                return await UpdateAsync(user);
            }
            return false;
        }

        public async Task<bool> ResetFailedLoginAttemptsAsync(int userId)
        {
            var user = await GetByIdAsync(userId);
            if (user != null)
            {
                user.FailedLoginAttempts = 0;
                user.LockedUntil = null;
                user.UpdatedAt = System.DateTime.UtcNow;
                return await UpdateAsync(user);
            }
            return false;
        }

        public async Task<bool> LockUserAccountAsync(int userId, System.DateTime lockUntil)
        {
            var user = await GetByIdAsync(userId);
            if (user != null)
            {
                user.LockedUntil = lockUntil;
                user.UpdatedAt = System.DateTime.UtcNow;
                return await UpdateAsync(user);
            }
            return false;
        }
    }
}