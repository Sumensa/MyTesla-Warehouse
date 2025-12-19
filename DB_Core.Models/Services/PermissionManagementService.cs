using DB_Core.Models.Models;
using DB_Core.Models.Repositories;
using DB_Core.Models.Enums;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace DB_Core.Models.Services
{
    /// <summary>
    /// 权限管理服务接口
    /// </summary>
    public interface IPermissionManagementService
    {
        /// <summary>
        /// 获取所有权限
        /// </summary>
        Task<IEnumerable<Permission>> GetAllPermissionsAsync();
        
        /// <summary>
        /// 获取所有系统权限
        /// </summary>
        Task<IEnumerable<Permission>> GetSystemPermissionsAsync();
        
        /// <summary>
        /// 根据ID获取权限
        /// </summary>
        Task<Permission> GetPermissionByIdAsync(int permissionId);
        
        /// <summary>
        /// 根据名称获取权限
        /// </summary>
        Task<Permission> GetPermissionByNameAsync(string permissionName);
        
        /// <summary>
        /// 根据资源和操作获取权限
        /// </summary>
        Task<Permission> GetPermissionByResourceAndActionAsync(string resource, string action);
        
        /// <summary>
        /// 根据资源获取所有权限
        /// </summary>
        Task<IEnumerable<Permission>> GetPermissionsByResourceAsync(string resource);
        
        /// <summary>
        /// 创建新权限
        /// </summary>
        Task<int> CreatePermissionAsync(Permission permission);
        
        /// <summary>
        /// 更新权限信息
        /// </summary>
        Task<bool> UpdatePermissionAsync(Permission permission);
        
        /// <summary>
        /// 删除权限
        /// </summary>
        Task<bool> DeletePermissionAsync(int permissionId);
        
        /// <summary>
        /// 获取权限的所有角色
        /// </summary>
        Task<IEnumerable<Role>> GetPermissionRolesAsync(int permissionId);
        
        /// <summary>
        /// 初始化系统默认权限
        /// </summary>
        Task<bool> InitializeSystemPermissionsAsync();
        
        /// <summary>
        /// 检查权限名是否已存在
        /// </summary>
        Task<bool> PermissionNameExistsAsync(string permissionName, int? excludePermissionId = null);
        
        /// <summary>
        /// 检查资源和操作组合是否已存在
        /// </summary>
        Task<bool> ResourceActionExistsAsync(string resource, string action, int? excludePermissionId = null);
    }

    /// <summary>
    /// 权限管理服务实现
    /// </summary>
    public class PermissionManagementService : IPermissionManagementService
    {
        private readonly IPermissionRepository _permissionRepository;
        private readonly IRoleRepository _roleRepository;
        private readonly IRolePermissionRepository _rolePermissionRepository;

        public PermissionManagementService(
            IPermissionRepository permissionRepository,
            IRoleRepository roleRepository,
            IRolePermissionRepository rolePermissionRepository)
        {
            _permissionRepository = permissionRepository ?? throw new ArgumentNullException(nameof(permissionRepository));
            _roleRepository = roleRepository ?? throw new ArgumentNullException(nameof(roleRepository));
            _rolePermissionRepository = rolePermissionRepository ?? throw new ArgumentNullException(nameof(rolePermissionRepository));
        }

        public async Task<IEnumerable<Permission>> GetAllPermissionsAsync()
        {
            try
            {
                return await _permissionRepository.FindAsync(p => !p.IsDeleted);
            }
            catch
            {
                return new List<Permission>();
            }
        }

        public async Task<IEnumerable<Permission>> GetSystemPermissionsAsync()
        {
            try
            {
                return await _permissionRepository.GetSystemPermissionsAsync();
            }
            catch
            {
                return new List<Permission>();
            }
        }

        public async Task<Permission> GetPermissionByIdAsync(int permissionId)
        {
            try
            {
                var permission = await _permissionRepository.GetByIdAsync(permissionId);
                return (permission != null && !permission.IsDeleted) ? permission : null;
            }
            catch
            {
                return null;
            }
        }

        public async Task<Permission> GetPermissionByNameAsync(string permissionName)
        {
            try
            {
                return await _permissionRepository.GetByNameAsync(permissionName);
            }
            catch
            {
                return null;
            }
        }

        public async Task<Permission> GetPermissionByResourceAndActionAsync(string resource, string action)
        {
            try
            {
                return await _permissionRepository.GetByResourceAndActionAsync(resource, action);
            }
            catch
            {
                return null;
            }
        }

        public async Task<IEnumerable<Permission>> GetPermissionsByResourceAsync(string resource)
        {
            try
            {
                return await _permissionRepository.GetByResourceAsync(resource);
            }
            catch
            {
                return new List<Permission>();
            }
        }

        public async Task<int> CreatePermissionAsync(Permission permission)
        {
            try
            {
                if (permission == null || string.IsNullOrWhiteSpace(permission.Name) ||
                    string.IsNullOrWhiteSpace(permission.Resource) || string.IsNullOrWhiteSpace(permission.Action))
                    return 0;

                // 检查权限名是否已存在
                if (await PermissionNameExistsAsync(permission.Name))
                    return 0;

                // 检查资源和操作组合是否已存在
                if (await ResourceActionExistsAsync(permission.Resource, permission.Action))
                    return 0;

                permission.IsSystemPermission = false; // 用户创建的权限默认不是系统权限

                return await _permissionRepository.AddAsync(permission);
            }
            catch
            {
                return 0;
            }
        }

        public async Task<bool> UpdatePermissionAsync(Permission permission)
        {
            try
            {
                if (permission == null || string.IsNullOrWhiteSpace(permission.Name) ||
                    string.IsNullOrWhiteSpace(permission.Resource) || string.IsNullOrWhiteSpace(permission.Action))
                    return false;

                var existingPermission = await _permissionRepository.GetByIdAsync(permission.Id);
                if (existingPermission == null || existingPermission.IsDeleted)
                    return false;

                // 系统权限不允许修改核心字段
                if (existingPermission.IsSystemPermission && 
                    (existingPermission.Name != permission.Name || 
                     existingPermission.Resource != permission.Resource || 
                     existingPermission.Action != permission.Action))
                    return false;

                // 检查权限名是否被其他权限使用
                if (await PermissionNameExistsAsync(permission.Name, permission.Id))
                    return false;

                // 检查资源和操作组合是否被其他权限使用
                if (await ResourceActionExistsAsync(permission.Resource, permission.Action, permission.Id))
                    return false;

                // 更新允许修改的字段
                existingPermission.Name = permission.Name;
                existingPermission.Description = permission.Description;
                existingPermission.Resource = permission.Resource;
                existingPermission.Action = permission.Action;
                existingPermission.UpdatedAt = DateTime.UtcNow;

                return await _permissionRepository.UpdateAsync(existingPermission);
            }
            catch
            {
                return false;
            }
        }

        public async Task<bool> DeletePermissionAsync(int permissionId)
        {
            try
            {
                var permission = await _permissionRepository.GetByIdAsync(permissionId);
                if (permission == null || permission.IsDeleted)
                    return false;

                // 系统权限不允许删除
                if (permission.IsSystemPermission)
                    return false;

                // 软删除权限
                var result = await _permissionRepository.SoftDeleteAsync(permissionId);
                
                if (result)
                {
                    // 删除权限的所有角色关联
                    await _rolePermissionRepository.RemoveAllPermissionRolesAsync(permissionId);
                }

                return result;
            }
            catch
            {
                return false;
            }
        }

        public async Task<IEnumerable<Role>> GetPermissionRolesAsync(int permissionId)
        {
            try
            {
                var roles = new List<Role>();
                var rolePermissions = await _rolePermissionRepository.GetByPermissionIdAsync(permissionId);

                foreach (var rolePermission in rolePermissions)
                {
                    var role = await _roleRepository.GetByIdAsync(rolePermission.RoleId);
                    if (role != null && !role.IsDeleted && role.IsActive)
                    {
                        roles.Add(role);
                    }
                }

                return roles;
            }
            catch
            {
                return new List<Role>();
            }
        }

        public async Task<bool> InitializeSystemPermissionsAsync()
        {
            try
            {
                var systemPermissions = GetSystemPermissionDefinitions();
                bool allSuccess = true;

                foreach (var permissionDef in systemPermissions)
                {
                    // 检查权限是否已存在
                    var existingPermission = await GetPermissionByResourceAndActionAsync(
                        permissionDef.Resource, permissionDef.Action);

                    if (existingPermission == null)
                    {
                        var permission = new Permission
                        {
                            Name = permissionDef.Name,
                            Description = permissionDef.Description,
                            Resource = permissionDef.Resource,
                            Action = permissionDef.Action,
                            IsSystemPermission = true
                        };

                        var result = await _permissionRepository.AddAsync(permission);
                        if (result == 0)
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

        public async Task<bool> PermissionNameExistsAsync(string permissionName, int? excludePermissionId = null)
        {
            try
            {
                var existingPermission = await _permissionRepository.GetByNameAsync(permissionName);
                if (existingPermission == null)
                    return false;

                if (excludePermissionId.HasValue && existingPermission.Id == excludePermissionId.Value)
                    return false;

                return true;
            }
            catch
            {
                return false;
            }
        }

        public async Task<bool> ResourceActionExistsAsync(string resource, string action, int? excludePermissionId = null)
        {
            try
            {
                var existingPermission = await _permissionRepository.GetByResourceAndActionAsync(resource, action);
                if (existingPermission == null)
                    return false;

                if (excludePermissionId.HasValue && existingPermission.Id == excludePermissionId.Value)
                    return false;

                return true;
            }
            catch
            {
                return false;
            }
        }

        private List<PermissionDefinition> GetSystemPermissionDefinitions()
        {
            return new List<PermissionDefinition>
            {
                // 设备管理权限
                new PermissionDefinition("设备查看", "查看设备信息", "Device", "View"),
                new PermissionDefinition("设备创建", "创建新设备", "Device", "Create"),
                new PermissionDefinition("设备编辑", "编辑设备信息", "Device", "Edit"),
                new PermissionDefinition("设备删除", "删除设备", "Device", "Delete"),
                new PermissionDefinition("设备管理", "完全管理设备", "Device", "Manage"),

                // 数据点权限
                new PermissionDefinition("数据点查看", "查看数据点配置", "DataPoint", "View"),
                new PermissionDefinition("数据点创建", "创建数据点", "DataPoint", "Create"),
                new PermissionDefinition("数据点编辑", "编辑数据点配置", "DataPoint", "Edit"),
                new PermissionDefinition("数据点删除", "删除数据点", "DataPoint", "Delete"),

                // 实时监控权限
                new PermissionDefinition("监控查看", "查看实时监控数据", "Monitoring", "View"),
                new PermissionDefinition("监控操作", "执行监控操作", "Monitoring", "Execute"),
                new PermissionDefinition("监控管理", "管理监控配置", "Monitoring", "Manage"),

                // 历史数据权限
                new PermissionDefinition("历史数据查看", "查看历史数据", "HistoricalData", "View"),
                new PermissionDefinition("历史数据导出", "导出历史数据", "HistoricalData", "Export"),
                new PermissionDefinition("历史数据删除", "删除历史数据", "HistoricalData", "Delete"),

                // 数据分析权限
                new PermissionDefinition("数据分析查看", "查看数据分析结果", "Analysis", "View"),
                new PermissionDefinition("数据分析执行", "执行数据分析", "Analysis", "Execute"),
                new PermissionDefinition("数据分析导出", "导出分析结果", "Analysis", "Export"),

                // 用户管理权限
                new PermissionDefinition("用户查看", "查看用户信息", "User", "View"),
                new PermissionDefinition("用户创建", "创建新用户", "User", "Create"),
                new PermissionDefinition("用户编辑", "编辑用户信息", "User", "Edit"),
                new PermissionDefinition("用户删除", "删除用户", "User", "Delete"),
                new PermissionDefinition("用户管理", "完全管理用户", "User", "Manage"),

                // 角色管理权限
                new PermissionDefinition("角色查看", "查看角色信息", "Role", "View"),
                new PermissionDefinition("角色创建", "创建新角色", "Role", "Create"),
                new PermissionDefinition("角色编辑", "编辑角色信息", "Role", "Edit"),
                new PermissionDefinition("角色删除", "删除角色", "Role", "Delete"),
                new PermissionDefinition("角色管理", "完全管理角色", "Role", "Manage"),

                // 权限管理权限
                new PermissionDefinition("权限查看", "查看权限信息", "Permission", "View"),
                new PermissionDefinition("权限管理", "管理权限分配", "Permission", "Manage"),

                // 系统配置权限
                new PermissionDefinition("系统配置查看", "查看系统配置", "SystemConfig", "View"),
                new PermissionDefinition("系统配置管理", "管理系统配置", "SystemConfig", "Manage"),

                // 报警管理权限
                new PermissionDefinition("报警查看", "查看报警信息", "Alert", "View"),
                new PermissionDefinition("报警管理", "管理报警配置", "Alert", "Manage")
            };
        }

        private class PermissionDefinition
        {
            public string Name { get; set; }
            public string Description { get; set; }
            public string Resource { get; set; }
            public string Action { get; set; }

            public PermissionDefinition(string name, string description, string resource, string action)
            {
                Name = name;
                Description = description;
                Resource = resource;
                Action = action;
            }
        }
    }
}