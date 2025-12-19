using DB_Core.Interfaces;
using DB_Core.Models.Models;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace DB_Core.Models.Repositories
{
    /// <summary>
    /// 角色仓储接口
    /// </summary>
    public interface IRoleRepository : IGenericRepository<Role, int>
    {
        /// <summary>
        /// 根据角色名获取角色
        /// </summary>
        Task<Role> GetByNameAsync(string roleName);
        
        /// <summary>
        /// 获取所有活跃角色
        /// </summary>
        Task<IEnumerable<Role>> GetActiveRolesAsync();
        
        /// <summary>
        /// 获取角色的所有权限
        /// </summary>
        Task<IEnumerable<Permission>> GetRolePermissionsAsync(int roleId);
        
        /// <summary>
        /// 获取角色的所有用户
        /// </summary>
        Task<IEnumerable<User>> GetRoleUsersAsync(int roleId);
        
        /// <summary>
        /// 检查角色是否有特定权限
        /// </summary>
        Task<bool> HasPermissionAsync(int roleId, string resource, string action);
    }

    /// <summary>
    /// 角色仓储实现
    /// </summary>
    public class RoleRepository : BaseRepository<Role, int>, IRoleRepository
    {
        public RoleRepository(IGenericRepository<Role, int> genericRepository) 
            : base(genericRepository)
        {
        }

        public async Task<Role> GetByNameAsync(string roleName)
        {
            return await FirstOrDefaultAsync(r => r.Name == roleName && !r.IsDeleted);
        }

        public async Task<IEnumerable<Role>> GetActiveRolesAsync()
        {
            return await FindAsync(r => r.IsActive && !r.IsDeleted);
        }

        public async Task<IEnumerable<Permission>> GetRolePermissionsAsync(int roleId)
        {
            // 这里需要通过联表查询获取角色权限
            // 由于当前框架限制，这里返回空集合，实际实现需要在服务层处理
            return new List<Permission>();
        }

        public async Task<IEnumerable<User>> GetRoleUsersAsync(int roleId)
        {
            // 这里需要通过联表查询获取角色用户
            // 由于当前框架限制，这里返回空集合，实际实现需要在服务层处理
            return new List<User>();
        }

        public async Task<bool> HasPermissionAsync(int roleId, string resource, string action)
        {
            // 这里需要通过联表查询检查权限
            // 由于当前框架限制，这里返回false，实际实现需要在服务层处理
            return false;
        }
    }
}