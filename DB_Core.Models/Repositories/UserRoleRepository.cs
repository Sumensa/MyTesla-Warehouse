using DB_Core.Interfaces;
using DB_Core.Models.Models;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace DB_Core.Models.Repositories
{
    /// <summary>
    /// 用户角色仓储接口
    /// </summary>
    public interface IUserRoleRepository : IGenericRepository<UserRole, int>
    {
        /// <summary>
        /// 获取用户的所有角色关联
        /// </summary>
        Task<IEnumerable<UserRole>> GetByUserIdAsync(int userId);
        
        /// <summary>
        /// 获取角色的所有用户关联
        /// </summary>
        Task<IEnumerable<UserRole>> GetByRoleIdAsync(int roleId);
        
        /// <summary>
        /// 获取用户的活跃角色关联
        /// </summary>
        Task<IEnumerable<UserRole>> GetActiveByUserIdAsync(int userId);
        
        /// <summary>
        /// 检查用户是否有特定角色
        /// </summary>
        Task<bool> HasRoleAsync(int userId, int roleId);
        
        /// <summary>
        /// 检查用户是否有特定角色（按名称）
        /// </summary>
        Task<bool> HasRoleAsync(int userId, string roleName);
        
        /// <summary>
        /// 删除用户的所有角色
        /// </summary>
        Task<bool> RemoveAllUserRolesAsync(int userId);
        
        /// <summary>
        /// 删除角色的所有用户
        /// </summary>
        Task<bool> RemoveAllRoleUsersAsync(int roleId);
    }

    /// <summary>
    /// 用户角色仓储实现
    /// </summary>
    public class UserRoleRepository : BaseRepository<UserRole, int>, IUserRoleRepository
    {
        public UserRoleRepository(IGenericRepository<UserRole, int> genericRepository) 
            : base(genericRepository)
        {
        }

        public async Task<IEnumerable<UserRole>> GetByUserIdAsync(int userId)
        {
            return await FindAsync(ur => ur.UserId == userId && !ur.IsDeleted);
        }

        public async Task<IEnumerable<UserRole>> GetByRoleIdAsync(int roleId)
        {
            return await FindAsync(ur => ur.RoleId == roleId && !ur.IsDeleted);
        }

        public async Task<IEnumerable<UserRole>> GetActiveByUserIdAsync(int userId)
        {
            return await FindAsync(ur => ur.UserId == userId && ur.IsActive && !ur.IsDeleted &&
                                        (ur.ExpiresAt == null || ur.ExpiresAt > System.DateTime.UtcNow));
        }

        public async Task<bool> HasRoleAsync(int userId, int roleId)
        {
            var userRole = await FirstOrDefaultAsync(ur => ur.UserId == userId && ur.RoleId == roleId && 
                                                          ur.IsActive && !ur.IsDeleted &&
                                                          (ur.ExpiresAt == null || ur.ExpiresAt > System.DateTime.UtcNow));
            return userRole != null;
        }

        public async Task<bool> HasRoleAsync(int userId, string roleName)
        {
            // 这里需要联表查询，由于框架限制，返回false
            // 实际实现需要在服务层处理
            return false;
        }

        public async Task<bool> RemoveAllUserRolesAsync(int userId)
        {
            var userRoles = await GetByUserIdAsync(userId);
            foreach (var userRole in userRoles)
            {
                userRole.IsDeleted = true;
                userRole.UpdatedAt = System.DateTime.UtcNow;
                await UpdateAsync(userRole);
            }
            return true;
        }

        public async Task<bool> RemoveAllRoleUsersAsync(int roleId)
        {
            var userRoles = await GetByRoleIdAsync(roleId);
            foreach (var userRole in userRoles)
            {
                userRole.IsDeleted = true;
                userRole.UpdatedAt = System.DateTime.UtcNow;
                await UpdateAsync(userRole);
            }
            return true;
        }
    }
}