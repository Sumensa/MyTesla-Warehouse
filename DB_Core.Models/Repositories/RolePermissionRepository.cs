using DB_Core.Interfaces;
using DB_Core.Models.Models;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace DB_Core.Models.Repositories
{
    /// <summary>
    /// 角色权限仓储接口
    /// </summary>
    public interface IRolePermissionRepository : IGenericRepository<RolePermission, int>
    {
        /// <summary>
        /// 获取角色的所有权限关联
        /// </summary>
        Task<IEnumerable<RolePermission>> GetByRoleIdAsync(int roleId);
        
        /// <summary>
        /// 获取权限的所有角色关联
        /// </summary>
        Task<IEnumerable<RolePermission>> GetByPermissionIdAsync(int permissionId);
        
        /// <summary>
        /// 获取角色的活跃权限关联
        /// </summary>
        Task<IEnumerable<RolePermission>> GetActiveByRoleIdAsync(int roleId);
        
        /// <summary>
        /// 检查角色是否有特定权限
        /// </summary>
        Task<bool> HasPermissionAsync(int roleId, int permissionId);
        
        /// <summary>
        /// 检查角色是否有特定权限（按资源和操作）
        /// </summary>
        Task<bool> HasPermissionAsync(int roleId, string resource, string action);
        
        /// <summary>
        /// 删除角色的所有权限
        /// </summary>
        Task<bool> RemoveAllRolePermissionsAsync(int roleId);
        
        /// <summary>
        /// 删除权限的所有角色
        /// </summary>
        Task<bool> RemoveAllPermissionRolesAsync(int permissionId);
    }

    /// <summary>
    /// 角色权限仓储实现
    /// </summary>
    public class RolePermissionRepository : BaseRepository<RolePermission, int>, IRolePermissionRepository
    {
        public RolePermissionRepository(IGenericRepository<RolePermission, int> genericRepository) 
            : base(genericRepository)
        {
        }

        public async Task<IEnumerable<RolePermission>> GetByRoleIdAsync(int roleId)
        {
            return await FindAsync(rp => rp.RoleId == roleId && !rp.IsDeleted);
        }

        public async Task<IEnumerable<RolePermission>> GetByPermissionIdAsync(int permissionId)
        {
            return await FindAsync(rp => rp.PermissionId == permissionId && !rp.IsDeleted);
        }

        public async Task<IEnumerable<RolePermission>> GetActiveByRoleIdAsync(int roleId)
        {
            return await FindAsync(rp => rp.RoleId == roleId && rp.IsActive && !rp.IsDeleted);
        }

        public async Task<bool> HasPermissionAsync(int roleId, int permissionId)
        {
            var rolePermission = await FirstOrDefaultAsync(rp => rp.RoleId == roleId && rp.PermissionId == permissionId && 
                                                               rp.IsActive && !rp.IsDeleted);
            return rolePermission != null;
        }

        public async Task<bool> HasPermissionAsync(int roleId, string resource, string action)
        {
            // 这里需要联表查询，由于框架限制，返回false
            // 实际实现需要在服务层处理
            return false;
        }

        public async Task<bool> RemoveAllRolePermissionsAsync(int roleId)
        {
            var rolePermissions = await GetByRoleIdAsync(roleId);
            foreach (var rolePermission in rolePermissions)
            {
                rolePermission.IsDeleted = true;
                rolePermission.UpdatedAt = System.DateTime.UtcNow;
                await UpdateAsync(rolePermission);
            }
            return true;
        }

        public async Task<bool> RemoveAllPermissionRolesAsync(int permissionId)
        {
            var rolePermissions = await GetByPermissionIdAsync(permissionId);
            foreach (var rolePermission in rolePermissions)
            {
                rolePermission.IsDeleted = true;
                rolePermission.UpdatedAt = System.DateTime.UtcNow;
                await UpdateAsync(rolePermission);
            }
            return true;
        }
    }
}