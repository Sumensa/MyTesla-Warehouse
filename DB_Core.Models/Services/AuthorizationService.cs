using DB_Core.Models.DTOs;
using DB_Core.Models.Models;
using DB_Core.Models.Repositories;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace DB_Core.Models.Services
{
    /// <summary>
    /// 授权服务接口
    /// </summary>
    public interface IAuthorizationService
    {
        /// <summary>
        /// 检查用户权限
        /// </summary>
        Task<bool> CheckPermissionAsync(PermissionCheckRequest request);
        
        /// <summary>
        /// 检查用户权限（简化版本）
        /// </summary>
        Task<bool> CheckPermissionAsync(int userId, string resource, string action);
        
        /// <summary>
        /// 获取用户所有权限
        /// </summary>
        Task<IEnumerable<string>> GetUserPermissionsAsync(int userId);
        
        /// <summary>
        /// 获取用户所有角色
        /// </summary>
        Task<IEnumerable<string>> GetUserRolesAsync(int userId);
        
        /// <summary>
        /// 检查用户是否有特定角色
        /// </summary>
        Task<bool> HasRoleAsync(int userId, string roleName);
        
        /// <summary>
        /// 为用户分配角色
        /// </summary>
        Task<bool> AssignRoleToUserAsync(int userId, int roleId, int assignedBy);
        
        /// <summary>
        /// 从用户移除角色
        /// </summary>
        Task<bool> RemoveRoleFromUserAsync(int userId, int roleId);
        
        /// <summary>
        /// 为角色分配权限
        /// </summary>
        Task<bool> AssignPermissionToRoleAsync(int roleId, int permissionId, int grantedBy);
        
        /// <summary>
        /// 从角色移除权限
        /// </summary>
        Task<bool> RemovePermissionFromRoleAsync(int roleId, int permissionId);
        
        /// <summary>
        /// 获取角色的所有权限
        /// </summary>
        Task<IEnumerable<string>> GetRolePermissionsAsync(int roleId);
        
        /// <summary>
        /// 刷新用户权限缓存
        /// </summary>
        Task RefreshUserPermissionsAsync(int userId);
    }

    /// <summary>
    /// 授权服务实现
    /// </summary>
    public class AuthorizationService : IAuthorizationService
    {
        private readonly IUserRepository _userRepository;
        private readonly IRoleRepository _roleRepository;
        private readonly IPermissionRepository _permissionRepository;
        private readonly IUserRoleRepository _userRoleRepository;
        private readonly IRolePermissionRepository _rolePermissionRepository;
        private readonly IPermissionChangeNotificationService _notificationService;

        // 简单的内存缓存，实际项目中应该使用更完善的缓存机制
        private readonly Dictionary<int, List<string>> _userPermissionsCache = new Dictionary<int, List<string>>();
        private readonly Dictionary<int, List<string>> _userRolesCache = new Dictionary<int, List<string>>();

        public AuthorizationService(
            IUserRepository userRepository,
            IRoleRepository roleRepository,
            IPermissionRepository permissionRepository,
            IUserRoleRepository userRoleRepository,
            IRolePermissionRepository rolePermissionRepository,
            IPermissionChangeNotificationService notificationService = null)
        {
            _userRepository = userRepository ?? throw new ArgumentNullException(nameof(userRepository));
            _roleRepository = roleRepository ?? throw new ArgumentNullException(nameof(roleRepository));
            _permissionRepository = permissionRepository ?? throw new ArgumentNullException(nameof(permissionRepository));
            _userRoleRepository = userRoleRepository ?? throw new ArgumentNullException(nameof(userRoleRepository));
            _rolePermissionRepository = rolePermissionRepository ?? throw new ArgumentNullException(nameof(rolePermissionRepository));
            _notificationService = notificationService; // 可选依赖
        }

        public async Task<bool> CheckPermissionAsync(PermissionCheckRequest request)
        {
            if (request == null)
                return false;

            return await CheckPermissionAsync(request.UserId, request.Resource, request.Action);
        }

        public async Task<bool> CheckPermissionAsync(int userId, string resource, string action)
        {
            try
            {
                // 检查用户是否存在且激活
                var user = await _userRepository.GetByIdAsync(userId);
                if (user == null || !user.IsActive)
                    return false;

                // 获取用户权限
                var userPermissions = await GetUserPermissionsAsync(userId);
                
                // 检查是否有对应的权限
                var permissionKey = $"{resource}:{action}";
                return userPermissions.Contains(permissionKey);
            }
            catch
            {
                return false;
            }
        }

        public async Task<IEnumerable<string>> GetUserPermissionsAsync(int userId)
        {
            try
            {
                // 检查缓存
                if (_userPermissionsCache.ContainsKey(userId))
                {
                    return _userPermissionsCache[userId];
                }

                var permissions = new List<string>();

                // 获取用户的所有活跃角色
                var userRoles = await _userRoleRepository.GetActiveByUserIdAsync(userId);
                
                foreach (var userRole in userRoles)
                {
                    // 获取角色的所有活跃权限
                    var rolePermissions = await _rolePermissionRepository.GetActiveByRoleIdAsync(userRole.RoleId);
                    
                    foreach (var rolePermission in rolePermissions)
                    {
                        var permission = await _permissionRepository.GetByIdAsync(rolePermission.PermissionId);
                        if (permission != null)
                        {
                            var permissionKey = $"{permission.Resource}:{permission.Action}";
                            if (!permissions.Contains(permissionKey))
                            {
                                permissions.Add(permissionKey);
                            }
                        }
                    }
                }

                // 缓存结果
                _userPermissionsCache[userId] = permissions;
                
                return permissions;
            }
            catch
            {
                return new List<string>();
            }
        }

        public async Task<IEnumerable<string>> GetUserRolesAsync(int userId)
        {
            try
            {
                // 检查缓存
                if (_userRolesCache.ContainsKey(userId))
                {
                    return _userRolesCache[userId];
                }

                var roles = new List<string>();

                // 获取用户的所有活跃角色
                var userRoles = await _userRoleRepository.GetActiveByUserIdAsync(userId);
                
                foreach (var userRole in userRoles)
                {
                    var role = await _roleRepository.GetByIdAsync(userRole.RoleId);
                    if (role != null && role.IsActive)
                    {
                        roles.Add(role.Name);
                    }
                }

                // 缓存结果
                _userRolesCache[userId] = roles;
                
                return roles;
            }
            catch
            {
                return new List<string>();
            }
        }

        public async Task<bool> HasRoleAsync(int userId, string roleName)
        {
            try
            {
                var userRoles = await GetUserRolesAsync(userId);
                return userRoles.Contains(roleName);
            }
            catch
            {
                return false;
            }
        }

        public async Task<bool> AssignRoleToUserAsync(int userId, int roleId, int assignedBy)
        {
            try
            {
                // 检查用户和角色是否存在
                var user = await _userRepository.GetByIdAsync(userId);
                var role = await _roleRepository.GetByIdAsync(roleId);
                
                if (user == null || role == null)
                    return false;

                // 检查是否已经有这个角色
                var existingUserRole = await _userRoleRepository.FirstOrDefaultAsync(ur => 
                    ur.UserId == userId && ur.RoleId == roleId && !ur.IsDeleted);
                
                if (existingUserRole != null)
                {
                    // 如果已存在但不活跃，则激活它
                    if (!existingUserRole.IsActive)
                    {
                        existingUserRole.IsActive = true;
                        existingUserRole.UpdatedAt = DateTime.UtcNow;
                        await _userRoleRepository.UpdateAsync(existingUserRole);
                        
                        // 清除缓存
                        await RefreshUserPermissionsAsync(userId);
                        return true;
                    }
                    return true; // 已经存在且活跃
                }

                // 创建新的用户角色关联
                var userRole = new UserRole
                {
                    UserId = userId,
                    RoleId = roleId,
                    AssignedBy = assignedBy,
                    AssignedAt = DateTime.UtcNow,
                    IsActive = true
                };

                await _userRoleRepository.AddAsync(userRole);
                
                // 清除缓存
                await RefreshUserPermissionsAsync(userId);
                
                // 发送权限变更通知
                if (_notificationService != null)
                {
                    role = await _roleRepository.GetByIdAsync(roleId);
                    await _notificationService.NotifyPermissionChangedAsync(userId, "RoleAssigned", 
                        $"用户被分配角色: {role?.Name ?? roleId.ToString()}");
                }
                
                return true;
            }
            catch
            {
                return false;
            }
        }

        public async Task<bool> RemoveRoleFromUserAsync(int userId, int roleId)
        {
            try
            {
                var userRole = await _userRoleRepository.FirstOrDefaultAsync(ur => 
                    ur.UserId == userId && ur.RoleId == roleId && !ur.IsDeleted);
                
                if (userRole != null)
                {
                    userRole.IsActive = false;
                    userRole.UpdatedAt = DateTime.UtcNow;
                    await _userRoleRepository.UpdateAsync(userRole);
                    
                    // 清除缓存
                    await RefreshUserPermissionsAsync(userId);
                    
                    // 发送权限变更通知
                    if (_notificationService != null)
                    {
                        var role = await _roleRepository.GetByIdAsync(roleId);
                        await _notificationService.NotifyPermissionChangedAsync(userId, "RoleRemoved", 
                            $"用户角色被移除: {role?.Name ?? roleId.ToString()}");
                    }
                    
                    return true;
                }
                
                return false;
            }
            catch
            {
                return false;
            }
        }

        public async Task<bool> AssignPermissionToRoleAsync(int roleId, int permissionId, int grantedBy)
        {
            try
            {
                // 检查角色和权限是否存在
                var role = await _roleRepository.GetByIdAsync(roleId);
                var permission = await _permissionRepository.GetByIdAsync(permissionId);
                
                if (role == null || permission == null)
                    return false;

                // 检查是否已经有这个权限
                var existingRolePermission = await _rolePermissionRepository.FirstOrDefaultAsync(rp => 
                    rp.RoleId == roleId && rp.PermissionId == permissionId && !rp.IsDeleted);
                
                if (existingRolePermission != null)
                {
                    // 如果已存在但不活跃，则激活它
                    if (!existingRolePermission.IsActive)
                    {
                        existingRolePermission.IsActive = true;
                        existingRolePermission.UpdatedAt = DateTime.UtcNow;
                        await _rolePermissionRepository.UpdateAsync(existingRolePermission);
                        
                        // 清除所有拥有此角色的用户的权限缓存
                        await RefreshRoleUsersPermissionsAsync(roleId);
                        return true;
                    }
                    return true; // 已经存在且活跃
                }

                // 创建新的角色权限关联
                var rolePermission = new RolePermission
                {
                    RoleId = roleId,
                    PermissionId = permissionId,
                    GrantedBy = grantedBy,
                    GrantedAt = DateTime.UtcNow,
                    IsActive = true
                };

                await _rolePermissionRepository.AddAsync(rolePermission);
                
                // 清除所有拥有此角色的用户的权限缓存
                await RefreshRoleUsersPermissionsAsync(roleId);
                
                // 发送权限变更通知给所有拥有此角色的用户
                if (_notificationService != null)
                {
                    var userRoles = await _userRoleRepository.GetByRoleIdAsync(roleId);
                    var userIds = userRoles.Select(ur => ur.UserId);
                    role = await _roleRepository.GetByIdAsync(roleId);
                    permission = await _permissionRepository.GetByIdAsync(permissionId);
                    await _notificationService.NotifyPermissionChangedAsync(userIds, "PermissionGranted", 
                        $"角色 {role?.Name} 获得权限: {permission?.Name}");
                }
                
                return true;
            }
            catch
            {
                return false;
            }
        }

        public async Task<bool> RemovePermissionFromRoleAsync(int roleId, int permissionId)
        {
            try
            {
                var rolePermission = await _rolePermissionRepository.FirstOrDefaultAsync(rp => 
                    rp.RoleId == roleId && rp.PermissionId == permissionId && !rp.IsDeleted);
                
                if (rolePermission != null)
                {
                    rolePermission.IsActive = false;
                    rolePermission.UpdatedAt = DateTime.UtcNow;
                    await _rolePermissionRepository.UpdateAsync(rolePermission);
                    
                    // 清除所有拥有此角色的用户的权限缓存
                    await RefreshRoleUsersPermissionsAsync(roleId);
                    
                    // 发送权限变更通知给所有拥有此角色的用户
                    if (_notificationService != null)
                    {
                        var userRoles = await _userRoleRepository.GetByRoleIdAsync(roleId);
                        var userIds = userRoles.Select(ur => ur.UserId);
                        var role = await _roleRepository.GetByIdAsync(roleId);
                        var permission = await _permissionRepository.GetByIdAsync(permissionId);
                        await _notificationService.NotifyPermissionChangedAsync(userIds, "PermissionRevoked", 
                            $"角色 {role?.Name} 失去权限: {permission?.Name}");
                    }
                    
                    return true;
                }
                
                return false;
            }
            catch
            {
                return false;
            }
        }

        public async Task<IEnumerable<string>> GetRolePermissionsAsync(int roleId)
        {
            try
            {
                var permissions = new List<string>();

                // 获取角色的所有活跃权限
                var rolePermissions = await _rolePermissionRepository.GetActiveByRoleIdAsync(roleId);
                
                foreach (var rolePermission in rolePermissions)
                {
                    var permission = await _permissionRepository.GetByIdAsync(rolePermission.PermissionId);
                    if (permission != null)
                    {
                        var permissionKey = $"{permission.Resource}:{permission.Action}";
                        permissions.Add(permissionKey);
                    }
                }

                return permissions;
            }
            catch
            {
                return new List<string>();
            }
        }

        public async Task RefreshUserPermissionsAsync(int userId)
        {
            // 清除用户权限和角色缓存
            if (_userPermissionsCache.ContainsKey(userId))
                _userPermissionsCache.Remove(userId);
            
            if (_userRolesCache.ContainsKey(userId))
                _userRolesCache.Remove(userId);
        }

        private async Task RefreshRoleUsersPermissionsAsync(int roleId)
        {
            try
            {
                // 获取拥有此角色的所有用户
                var userRoles = await _userRoleRepository.GetByRoleIdAsync(roleId);
                
                foreach (var userRole in userRoles)
                {
                    await RefreshUserPermissionsAsync(userRole.UserId);
                }
            }
            catch
            {
                // 忽略错误，继续执行
            }
        }
    }
}