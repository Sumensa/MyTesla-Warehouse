using DB_Core.Models.Models;
using DB_Core.Models.Repositories;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace DB_Core.Models.Services
{
    /// <summary>
    /// 角色管理服务接口
    /// </summary>
    public interface IRoleManagementService
    {
        /// <summary>
        /// 获取所有角色
        /// </summary>
        Task<IEnumerable<Role>> GetAllRolesAsync();
        
        /// <summary>
        /// 获取所有活跃角色
        /// </summary>
        Task<IEnumerable<Role>> GetActiveRolesAsync();
        
        /// <summary>
        /// 根据ID获取角色
        /// </summary>
        Task<Role> GetRoleByIdAsync(int roleId);
        
        /// <summary>
        /// 根据名称获取角色
        /// </summary>
        Task<Role> GetRoleByNameAsync(string roleName);
        
        /// <summary>
        /// 创建新角色
        /// </summary>
        Task<int> CreateRoleAsync(Role role);
        
        /// <summary>
        /// 更新角色信息
        /// </summary>
        Task<bool> UpdateRoleAsync(Role role);
        
        /// <summary>
        /// 删除角色
        /// </summary>
        Task<bool> DeleteRoleAsync(int roleId);
        
        /// <summary>
        /// 激活/禁用角色
        /// </summary>
        Task<bool> SetRoleActiveStatusAsync(int roleId, bool isActive);
        
        /// <summary>
        /// 获取角色的所有权限
        /// </summary>
        Task<IEnumerable<Permission>> GetRolePermissionsAsync(int roleId);
        
        /// <summary>
        /// 获取角色的所有用户
        /// </summary>
        Task<IEnumerable<User>> GetRoleUsersAsync(int roleId);
        
        /// <summary>
        /// 为角色分配权限
        /// </summary>
        Task<bool> AssignPermissionsToRoleAsync(int roleId, IEnumerable<int> permissionIds, int grantedBy);
        
        /// <summary>
        /// 从角色移除权限
        /// </summary>
        Task<bool> RemovePermissionsFromRoleAsync(int roleId, IEnumerable<int> permissionIds);
        
        /// <summary>
        /// 检查角色名是否已存在
        /// </summary>
        Task<bool> RoleNameExistsAsync(string roleName, int? excludeRoleId = null);
    }

    /// <summary>
    /// 角色管理服务实现
    /// </summary>
    public class RoleManagementService : IRoleManagementService
    {
        private readonly IRoleRepository _roleRepository;
        private readonly IPermissionRepository _permissionRepository;
        private readonly IUserRepository _userRepository;
        private readonly IRolePermissionRepository _rolePermissionRepository;
        private readonly IUserRoleRepository _userRoleRepository;
        private readonly IAuthorizationService _authorizationService;

        public RoleManagementService(
            IRoleRepository roleRepository,
            IPermissionRepository permissionRepository,
            IUserRepository userRepository,
            IRolePermissionRepository rolePermissionRepository,
            IUserRoleRepository userRoleRepository,
            IAuthorizationService authorizationService)
        {
            _roleRepository = roleRepository ?? throw new ArgumentNullException(nameof(roleRepository));
            _permissionRepository = permissionRepository ?? throw new ArgumentNullException(nameof(permissionRepository));
            _userRepository = userRepository ?? throw new ArgumentNullException(nameof(userRepository));
            _rolePermissionRepository = rolePermissionRepository ?? throw new ArgumentNullException(nameof(rolePermissionRepository));
            _userRoleRepository = userRoleRepository ?? throw new ArgumentNullException(nameof(userRoleRepository));
            _authorizationService = authorizationService ?? throw new ArgumentNullException(nameof(authorizationService));
        }

        public async Task<IEnumerable<Role>> GetAllRolesAsync()
        {
            try
            {
                return await _roleRepository.FindAsync(r => !r.IsDeleted);
            }
            catch
            {
                return new List<Role>();
            }
        }

        public async Task<IEnumerable<Role>> GetActiveRolesAsync()
        {
            try
            {
                return await _roleRepository.GetActiveRolesAsync();
            }
            catch
            {
                return new List<Role>();
            }
        }

        public async Task<Role> GetRoleByIdAsync(int roleId)
        {
            try
            {
                var role = await _roleRepository.GetByIdAsync(roleId);
                return (role != null && !role.IsDeleted) ? role : null;
            }
            catch
            {
                return null;
            }
        }

        public async Task<Role> GetRoleByNameAsync(string roleName)
        {
            try
            {
                return await _roleRepository.GetByNameAsync(roleName);
            }
            catch
            {
                return null;
            }
        }

        public async Task<int> CreateRoleAsync(Role role)
        {
            try
            {
                if (role == null || string.IsNullOrWhiteSpace(role.Name))
                    return 0;

                // 检查角色名是否已存在
                if (await RoleNameExistsAsync(role.Name))
                    return 0;

                role.IsActive = true;
                role.IsSystemRole = false; // 用户创建的角色默认不是系统角色

                return await _roleRepository.AddAsync(role);
            }
            catch
            {
                return 0;
            }
        }

        public async Task<bool> UpdateRoleAsync(Role role)
        {
            try
            {
                if (role == null || string.IsNullOrWhiteSpace(role.Name))
                    return false;

                var existingRole = await _roleRepository.GetByIdAsync(role.Id);
                if (existingRole == null || existingRole.IsDeleted)
                    return false;

                // 系统角色不允许修改名称
                if (existingRole.IsSystemRole && existingRole.Name != role.Name)
                    return false;

                // 检查角色名是否被其他角色使用
                if (await RoleNameExistsAsync(role.Name, role.Id))
                    return false;

                // 更新允许修改的字段
                existingRole.Name = role.Name;
                existingRole.Description = role.Description;
                existingRole.UpdatedAt = DateTime.UtcNow;

                return await _roleRepository.UpdateAsync(existingRole);
            }
            catch
            {
                return false;
            }
        }

        public async Task<bool> DeleteRoleAsync(int roleId)
        {
            try
            {
                var role = await _roleRepository.GetByIdAsync(roleId);
                if (role == null || role.IsDeleted)
                    return false;

                // 系统角色不允许删除
                if (role.IsSystemRole)
                    return false;

                // 软删除角色
                var result = await _roleRepository.SoftDeleteAsync(roleId);
                
                if (result)
                {
                    // 删除角色的所有用户关联
                    await _userRoleRepository.RemoveAllRoleUsersAsync(roleId);
                    
                    // 删除角色的所有权限关联
                    await _rolePermissionRepository.RemoveAllRolePermissionsAsync(roleId);
                    
                    // 刷新所有相关用户的权限缓存
                    await RefreshRoleUsersPermissionsAsync(roleId);
                }

                return result;
            }
            catch
            {
                return false;
            }
        }

        public async Task<bool> SetRoleActiveStatusAsync(int roleId, bool isActive)
        {
            try
            {
                var role = await _roleRepository.GetByIdAsync(roleId);
                if (role == null || role.IsDeleted)
                    return false;

                role.IsActive = isActive;
                role.UpdatedAt = DateTime.UtcNow;

                var result = await _roleRepository.UpdateAsync(role);
                
                if (result)
                {
                    // 刷新所有相关用户的权限缓存
                    await RefreshRoleUsersPermissionsAsync(roleId);
                }

                return result;
            }
            catch
            {
                return false;
            }
        }

        public async Task<IEnumerable<Permission>> GetRolePermissionsAsync(int roleId)
        {
            try
            {
                var permissions = new List<Permission>();
                var rolePermissions = await _rolePermissionRepository.GetActiveByRoleIdAsync(roleId);

                foreach (var rolePermission in rolePermissions)
                {
                    var permission = await _permissionRepository.GetByIdAsync(rolePermission.PermissionId);
                    if (permission != null && !permission.IsDeleted)
                    {
                        permissions.Add(permission);
                    }
                }

                return permissions;
            }
            catch
            {
                return new List<Permission>();
            }
        }

        public async Task<IEnumerable<User>> GetRoleUsersAsync(int roleId)
        {
            try
            {
                var users = new List<User>();
                var userRoles = await _userRoleRepository.GetActiveByUserIdAsync(roleId);

                foreach (var userRole in userRoles)
                {
                    var user = await _userRepository.GetByIdAsync(userRole.UserId);
                    if (user != null && !user.IsDeleted)
                    {
                        users.Add(user);
                    }
                }

                return users;
            }
            catch
            {
                return new List<User>();
            }
        }

        public async Task<bool> AssignPermissionsToRoleAsync(int roleId, IEnumerable<int> permissionIds, int grantedBy)
        {
            try
            {
                var role = await _roleRepository.GetByIdAsync(roleId);
                if (role == null || role.IsDeleted || !role.IsActive)
                    return false;

                bool allSuccess = true;

                foreach (var permissionId in permissionIds)
                {
                    var permission = await _permissionRepository.GetByIdAsync(permissionId);
                    if (permission != null && !permission.IsDeleted)
                    {
                        var success = await _authorizationService.AssignPermissionToRoleAsync(roleId, permissionId, grantedBy);
                        if (!success)
                            allSuccess = false;
                    }
                }

                return allSuccess;
            }
            catch
            {
                return false;
            }
        }

        public async Task<bool> RemovePermissionsFromRoleAsync(int roleId, IEnumerable<int> permissionIds)
        {
            try
            {
                bool allSuccess = true;

                foreach (var permissionId in permissionIds)
                {
                    var success = await _authorizationService.RemovePermissionFromRoleAsync(roleId, permissionId);
                    if (!success)
                        allSuccess = false;
                }

                return allSuccess;
            }
            catch
            {
                return false;
            }
        }

        public async Task<bool> RoleNameExistsAsync(string roleName, int? excludeRoleId = null)
        {
            try
            {
                var existingRole = await _roleRepository.GetByNameAsync(roleName);
                if (existingRole == null)
                    return false;

                if (excludeRoleId.HasValue && existingRole.Id == excludeRoleId.Value)
                    return false;

                return true;
            }
            catch
            {
                return false;
            }
        }

        private async Task RefreshRoleUsersPermissionsAsync(int roleId)
        {
            try
            {
                var userRoles = await _userRoleRepository.GetByRoleIdAsync(roleId);
                foreach (var userRole in userRoles)
                {
                    await _authorizationService.RefreshUserPermissionsAsync(userRole.UserId);
                }
            }
            catch
            {
                // 忽略错误，继续执行
            }
        }
    }
}