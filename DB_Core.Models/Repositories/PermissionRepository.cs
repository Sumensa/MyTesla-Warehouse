using DB_Core.Interfaces;
using DB_Core.Models.Models;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace DB_Core.Models.Repositories
{
    /// <summary>
    /// 权限仓储接口
    /// </summary>
    public interface IPermissionRepository : IGenericRepository<Permission, int>
    {
        /// <summary>
        /// 根据权限名获取权限
        /// </summary>
        Task<Permission> GetByNameAsync(string permissionName);
        
        /// <summary>
        /// 根据资源和操作获取权限
        /// </summary>
        Task<Permission> GetByResourceAndActionAsync(string resource, string action);
        
        /// <summary>
        /// 获取所有系统权限
        /// </summary>
        Task<IEnumerable<Permission>> GetSystemPermissionsAsync();
        
        /// <summary>
        /// 根据资源获取所有权限
        /// </summary>
        Task<IEnumerable<Permission>> GetByResourceAsync(string resource);
        
        /// <summary>
        /// 获取权限的所有角色
        /// </summary>
        Task<IEnumerable<Role>> GetPermissionRolesAsync(int permissionId);
    }

    /// <summary>
    /// 权限仓储实现
    /// </summary>
    public class PermissionRepository : BaseRepository<Permission, int>, IPermissionRepository
    {
        public PermissionRepository(IGenericRepository<Permission, int> genericRepository) 
            : base(genericRepository)
        {
        }

        public async Task<Permission> GetByNameAsync(string permissionName)
        {
            return await FirstOrDefaultAsync(p => p.Name == permissionName && !p.IsDeleted);
        }

        public async Task<Permission> GetByResourceAndActionAsync(string resource, string action)
        {
            return await FirstOrDefaultAsync(p => p.Resource == resource && p.Action == action && !p.IsDeleted);
        }

        public async Task<IEnumerable<Permission>> GetSystemPermissionsAsync()
        {
            return await FindAsync(p => p.IsSystemPermission && !p.IsDeleted);
        }

        public async Task<IEnumerable<Permission>> GetByResourceAsync(string resource)
        {
            return await FindAsync(p => p.Resource == resource && !p.IsDeleted);
        }

        public async Task<IEnumerable<Role>> GetPermissionRolesAsync(int permissionId)
        {
            // 这里需要通过联表查询获取权限角色
            // 由于当前框架限制，这里返回空集合，实际实现需要在服务层处理
            return new List<Role>();
        }
    }
}