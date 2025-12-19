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
    /// 用户管理服务接口
    /// </summary>
    public interface IUserManagementService
    {
        /// <summary>
        /// 获取所有用户
        /// </summary>
        Task<IEnumerable<UserInfo>> GetAllUsersAsync();
        
        /// <summary>
        /// 根据ID获取用户
        /// </summary>
        Task<UserInfo> GetUserByIdAsync(int userId);
        
        /// <summary>
        /// 创建新用户
        /// </summary>
        Task<int> CreateUserAsync(User user, string password);
        
        /// <summary>
        /// 更新用户信息
        /// </summary>
        Task<bool> UpdateUserAsync(User user);
        
        /// <summary>
        /// 删除用户
        /// </summary>
        Task<bool> DeleteUserAsync(int userId);
        
        /// <summary>
        /// 激活/禁用用户
        /// </summary>
        Task<bool> SetUserActiveStatusAsync(int userId, bool isActive);
        
        /// <summary>
        /// 获取用户详细信息（包含角色和权限）
        /// </summary>
        Task<UserInfo> GetUserDetailsAsync(int userId);
        
        /// <summary>
        /// 搜索用户
        /// </summary>
        Task<IEnumerable<UserInfo>> SearchUsersAsync(string searchTerm);
        
        /// <summary>
        /// 获取分页用户列表
        /// </summary>
        Task<IEnumerable<UserInfo>> GetUsersPagedAsync(int pageNumber, int pageSize);
        
        /// <summary>
        /// 获取用户总数
        /// </summary>
        Task<int> GetUserCountAsync();
    }

    /// <summary>
    /// 用户管理服务实现
    /// </summary>
    public class UserManagementService : IUserManagementService
    {
        private readonly IUserRepository _userRepository;
        private readonly IAuthenticationService _authenticationService;
        private readonly IAuthorizationService _authorizationService;

        public UserManagementService(
            IUserRepository userRepository,
            IAuthenticationService authenticationService,
            IAuthorizationService authorizationService)
        {
            _userRepository = userRepository ?? throw new ArgumentNullException(nameof(userRepository));
            _authenticationService = authenticationService ?? throw new ArgumentNullException(nameof(authenticationService));
            _authorizationService = authorizationService ?? throw new ArgumentNullException(nameof(authorizationService));
        }

        public async Task<IEnumerable<UserInfo>> GetAllUsersAsync()
        {
            try
            {
                var users = await _userRepository.FindAsync(u => !u.IsDeleted);
                var userInfos = new List<UserInfo>();

                foreach (var user in users)
                {
                    var userInfo = await ConvertToUserInfoAsync(user);
                    userInfos.Add(userInfo);
                }

                return userInfos;
            }
            catch
            {
                return new List<UserInfo>();
            }
        }

        public async Task<UserInfo> GetUserByIdAsync(int userId)
        {
            try
            {
                var user = await _userRepository.GetByIdAsync(userId);
                if (user == null || user.IsDeleted)
                    return null;

                return await ConvertToUserInfoAsync(user);
            }
            catch
            {
                return null;
            }
        }

        public async Task<int> CreateUserAsync(User user, string password)
        {
            try
            {
                if (user == null || string.IsNullOrWhiteSpace(password))
                    return 0;

                // 检查用户名是否已存在
                var existingUser = await _userRepository.GetByUsernameAsync(user.Name);
                if (existingUser != null)
                    return 0;

                // 检查邮箱是否已存在
                if (!string.IsNullOrWhiteSpace(user.Email))
                {
                    var existingEmailUser = await _userRepository.GetByEmailAsync(user.Email);
                    if (existingEmailUser != null)
                        return 0;
                }

                // 验证密码强度
                if (!_authenticationService.ValidatePasswordStrength(password))
                    return 0;

                // 生成密码哈希
                user.Salt = _authenticationService.GenerateSalt();
                user.PasswordHash = _authenticationService.GeneratePasswordHash(password, user.Salt);
                user.IsActive = true;
                user.FailedLoginAttempts = 0;

                return await _userRepository.AddAsync(user);
            }
            catch
            {
                return 0;
            }
        }

        public async Task<bool> UpdateUserAsync(User user)
        {
            try
            {
                if (user == null)
                    return false;

                var existingUser = await _userRepository.GetByIdAsync(user.Id);
                if (existingUser == null || existingUser.IsDeleted)
                    return false;

                // 检查用户名是否被其他用户使用
                var userWithSameName = await _userRepository.GetByUsernameAsync(user.Name);
                if (userWithSameName != null && userWithSameName.Id != user.Id)
                    return false;

                // 检查邮箱是否被其他用户使用
                if (!string.IsNullOrWhiteSpace(user.Email))
                {
                    var userWithSameEmail = await _userRepository.GetByEmailAsync(user.Email);
                    if (userWithSameEmail != null && userWithSameEmail.Id != user.Id)
                        return false;
                }

                // 更新允许修改的字段
                existingUser.Name = user.Name;
                existingUser.Email = user.Email;
                existingUser.UpdatedAt = DateTime.UtcNow;

                return await _userRepository.UpdateAsync(existingUser);
            }
            catch
            {
                return false;
            }
        }

        public async Task<bool> DeleteUserAsync(int userId)
        {
            try
            {
                return await _userRepository.SoftDeleteAsync(userId);
            }
            catch
            {
                return false;
            }
        }

        public async Task<bool> SetUserActiveStatusAsync(int userId, bool isActive)
        {
            try
            {
                var user = await _userRepository.GetByIdAsync(userId);
                if (user == null || user.IsDeleted)
                    return false;

                user.IsActive = isActive;
                user.UpdatedAt = DateTime.UtcNow;

                // 如果禁用用户，清除权限缓存
                if (!isActive)
                {
                    await _authorizationService.RefreshUserPermissionsAsync(userId);
                }

                return await _userRepository.UpdateAsync(user);
            }
            catch
            {
                return false;
            }
        }

        public async Task<UserInfo> GetUserDetailsAsync(int userId)
        {
            try
            {
                var user = await _userRepository.GetByIdAsync(userId);
                if (user == null || user.IsDeleted)
                    return null;

                var userInfo = await ConvertToUserInfoAsync(user);
                
                // 获取详细的角色和权限信息
                userInfo.Roles = (await _authorizationService.GetUserRolesAsync(userId)).ToList();
                userInfo.Permissions = (await _authorizationService.GetUserPermissionsAsync(userId)).ToList();

                return userInfo;
            }
            catch
            {
                return null;
            }
        }

        public async Task<IEnumerable<UserInfo>> SearchUsersAsync(string searchTerm)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(searchTerm))
                    return await GetAllUsersAsync();

                var users = await _userRepository.FindAsync(u => 
                    !u.IsDeleted && 
                    (u.Name.Contains(searchTerm) || 
                     (u.Email != null && u.Email.Contains(searchTerm))));

                var userInfos = new List<UserInfo>();
                foreach (var user in users)
                {
                    var userInfo = await ConvertToUserInfoAsync(user);
                    userInfos.Add(userInfo);
                }

                return userInfos;
            }
            catch
            {
                return new List<UserInfo>();
            }
        }

        public async Task<IEnumerable<UserInfo>> GetUsersPagedAsync(int pageNumber, int pageSize)
        {
            try
            {
                var users = await _userRepository.GetPagedAsync(pageNumber, pageSize);
                var userInfos = new List<UserInfo>();

                foreach (var user in users)
                {
                    if (!user.IsDeleted)
                    {
                        var userInfo = await ConvertToUserInfoAsync(user);
                        userInfos.Add(userInfo);
                    }
                }

                return userInfos;
            }
            catch
            {
                return new List<UserInfo>();
            }
        }

        public async Task<int> GetUserCountAsync()
        {
            try
            {
                return await _userRepository.CountAsync(u => !u.IsDeleted);
            }
            catch
            {
                return 0;
            }
        }

        private async Task<UserInfo> ConvertToUserInfoAsync(User user)
        {
            var userInfo = new UserInfo
            {
                Id = user.Id,
                Name = user.Name,
                Email = user.Email,
                IsActive = user.IsActive,
                LastLogin = user.LastLogin
            };

            // 获取基本的角色信息
            try
            {
                userInfo.Roles = (await _authorizationService.GetUserRolesAsync(user.Id)).ToList();
            }
            catch
            {
                userInfo.Roles = new List<string>();
            }

            return userInfo;
        }
    }
}