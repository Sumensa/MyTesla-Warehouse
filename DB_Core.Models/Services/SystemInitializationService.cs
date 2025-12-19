using DB_Core.Models.Models;
using DB_Core.Models.Repositories;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace DB_Core.Models.Services
{
    /// <summary>
    /// 系统初始化服务接口
    /// </summary>
    public interface ISystemInitializationService
    {
        /// <summary>
        /// 初始化系统权限和角色
        /// </summary>
        Task<bool> InitializeSystemAsync();
        
        /// <summary>
        /// 创建默认管理员用户
        /// </summary>
        Task<bool> CreateDefaultAdminUserAsync(string username, string password, string email = null);
        
        /// <summary>
        /// 检查系统是否已初始化
        /// </summary>
        Task<bool> IsSystemInitializedAsync();
    }

    /// <summary>
    /// 系统初始化服务实现
    /// </summary>
    public class SystemInitializationService : ISystemInitializationService
    {
        private readonly IPermissionManagementService _permissionManagementService;
        private readonly IRoleManagementService _roleManagementService;
        private readonly IUserManagementService _userManagementService;
        private readonly IAuthorizationService _authorizationService;
        private readonly IUserRepository _userRepository;
        private readonly IRoleRepository _roleRepository;
        private readonly IPermissionRepository _permissionRepository;

        public SystemInitializationService(
            IPermissionManagementService permissionManagementService,
            IRoleManagementService roleManagementService,
            IUserManagementService userManagementService,
            IAuthorizationService authorizationService,
            IUserRepository userRepository,
            IRoleRepository roleRepository,
            IPermissionRepository permissionRepository)
        {
            _permissionManagementService = permissionManagementService ?? throw new ArgumentNullException(nameof(permissionManagementService));
            _roleManagementService = roleManagementService ?? throw new ArgumentNullException(nameof(roleManagementService));
            _userManagementService = userManagementService ?? throw new ArgumentNullException(nameof(userManagementService));
            _authorizationService = authorizationService ?? throw new ArgumentNullException(nameof(authorizationService));
            _userRepository = userRepository ?? throw new ArgumentNullException(nameof(userRepository));
            _roleRepository = roleRepository ?? throw new ArgumentNullException(nameof(roleRepository));
            _permissionRepository = permissionRepository ?? throw new ArgumentNullException(nameof(permissionRepository));
        }

        public async Task<bool> InitializeSystemAsync()
        {
            try
            {
                // 1. 初始化系统权限
                var permissionsInitialized = await _permissionManagementService.InitializeSystemPermissionsAsync();
                if (!permissionsInitialized)
                    return false;

                // 2. 创建系统默认角色
                var rolesInitialized = await InitializeSystemRolesAsync();
                if (!rolesInitialized)
                    return false;

                // 3. 为角色分配权限
                var rolePermissionsAssigned = await AssignPermissionsToRolesAsync();
                if (!rolePermissionsAssigned)
                    return false;

                return true;
            }
            catch
            {
                return false;
            }
        }

        public async Task<bool> CreateDefaultAdminUserAsync(string username, string password, string email = null)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
                    return false;

                // 检查用户是否已存在
                var existingUser = await _userRepository.GetByUsernameAsync(username);
                if (existingUser != null)
                    return false;

                // 创建管理员用户
                var adminUser = new User
                {
                    Name = username,
                    Email = email,
                    IsActive = true
                };

                var userId = await _userManagementService.CreateUserAsync(adminUser, password);
                if (userId == 0)
                    return false;

                // 获取管理员角色
                var adminRole = await _roleRepository.GetByNameAsync("系统管理员");
                if (adminRole == null)
                    return false;

                // 为用户分配管理员角色
                var roleAssigned = await _authorizationService.AssignRoleToUserAsync(userId, adminRole.Id, userId);
                
                return roleAssigned;
            }
            catch
            {
                return false;
            }
        }

        public async Task<bool> IsSystemInitializedAsync()
        {
            try
            {
                // 检查是否存在系统权限
                var systemPermissions = await _permissionManagementService.GetSystemPermissionsAsync();
                var permissionsExist = false;
                foreach (var permission in systemPermissions)
                {
                    permissionsExist = true;
                    break;
                }

                if (!permissionsExist)
                    return false;

                // 检查是否存在系统角色
                var adminRole = await _roleRepository.GetByNameAsync("系统管理员");
                if (adminRole == null)
                    return false;

                return true;
            }
            catch
            {
                return false;
            }
        }

        private async Task<bool> InitializeSystemRolesAsync()
        {
            try
            {
                var systemRoles = GetSystemRoleDefinitions();
                bool allSuccess = true;

                foreach (var roleDef in systemRoles)
                {
                    // 检查角色是否已存在
                    var existingRole = await _roleRepository.GetByNameAsync(roleDef.Name);
                    if (existingRole == null)
                    {
                        var role = new Role
                        {
                            Name = roleDef.Name,
                            Description = roleDef.Description,
                            IsSystemRole = true,
                            IsActive = true
                        };

                        var result = await _roleManagementService.CreateRoleAsync(role);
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

        private async Task<bool> AssignPermissionsToRolesAsync()
        {
            try
            {
                // 为系统管理员角色分配所有权限
                var adminRole = await _roleRepository.GetByNameAsync("系统管理员");
                if (adminRole != null)
                {
                    var allPermissions = await _permissionManagementService.GetAllPermissionsAsync();
                    var permissionIds = new List<int>();
                    
                    foreach (var permission in allPermissions)
                    {
                        permissionIds.Add(permission.Id);
                    }

                    await _roleManagementService.AssignPermissionsToRoleAsync(adminRole.Id, permissionIds, 1);
                }

                // 为设备操作员角色分配基本权限
                var operatorRole = await _roleRepository.GetByNameAsync("设备操作员");
                if (operatorRole != null)
                {
                    var operatorPermissions = new List<string>
                    {
                        "Device:View", "DataPoint:View", "Monitoring:View", "Monitoring:Execute",
                        "HistoricalData:View", "Analysis:View"
                    };

                    await AssignPermissionsByResourceActionAsync(operatorRole.Id, operatorPermissions, 1);
                }

                // 为数据分析师角色分配分析权限
                var analystRole = await _roleRepository.GetByNameAsync("数据分析师");
                if (analystRole != null)
                {
                    var analystPermissions = new List<string>
                    {
                        "Device:View", "DataPoint:View", "Monitoring:View",
                        "HistoricalData:View", "HistoricalData:Export",
                        "Analysis:View", "Analysis:Execute", "Analysis:Export"
                    };

                    await AssignPermissionsByResourceActionAsync(analystRole.Id, analystPermissions, 1);
                }

                // 为设备管理员角色分配设备管理权限
                var deviceAdminRole = await _roleRepository.GetByNameAsync("设备管理员");
                if (deviceAdminRole != null)
                {
                    var deviceAdminPermissions = new List<string>
                    {
                        "Device:View", "Device:Create", "Device:Edit", "Device:Delete", "Device:Manage",
                        "DataPoint:View", "DataPoint:Create", "DataPoint:Edit", "DataPoint:Delete",
                        "Monitoring:View", "Monitoring:Execute", "Monitoring:Manage",
                        "HistoricalData:View", "Analysis:View"
                    };

                    await AssignPermissionsByResourceActionAsync(deviceAdminRole.Id, deviceAdminPermissions, 1);
                }

                return true;
            }
            catch
            {
                return false;
            }
        }

        private async Task AssignPermissionsByResourceActionAsync(int roleId, List<string> resourceActions, int grantedBy)
        {
            try
            {
                var permissionIds = new List<int>();

                foreach (var resourceAction in resourceActions)
                {
                    var parts = resourceAction.Split(':');
                    if (parts.Length == 2)
                    {
                        var permission = await _permissionRepository.GetByResourceAndActionAsync(parts[0], parts[1]);
                        if (permission != null)
                        {
                            permissionIds.Add(permission.Id);
                        }
                    }
                }

                if (permissionIds.Count > 0)
                {
                    await _roleManagementService.AssignPermissionsToRoleAsync(roleId, permissionIds, grantedBy);
                }
            }
            catch
            {
                // 忽略错误，继续执行
            }
        }

        private List<RoleDefinition> GetSystemRoleDefinitions()
        {
            return new List<RoleDefinition>
            {
                new RoleDefinition("系统管理员", "拥有系统所有权限的超级管理员"),
                new RoleDefinition("设备管理员", "负责设备管理和配置的管理员"),
                new RoleDefinition("设备操作员", "负责设备日常操作和监控的操作员"),
                new RoleDefinition("数据分析师", "负责数据分析和报表生成的分析师"),
                new RoleDefinition("只读用户", "只能查看数据，无法进行任何修改操作的用户")
            };
        }

        private class RoleDefinition
        {
            public string Name { get; set; }
            public string Description { get; set; }

            public RoleDefinition(string name, string description)
            {
                Name = name;
                Description = description;
            }
        }
    }
}