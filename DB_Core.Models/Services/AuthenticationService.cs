using DB_Core.Models.DTOs;
using DB_Core.Models.Models;
using DB_Core.Models.Repositories;
using System;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;

namespace DB_Core.Models.Services
{
    /// <summary>
    /// 认证服务接口
    /// </summary>
    public interface IAuthenticationService
    {
        /// <summary>
        /// 用户登录
        /// </summary>
        Task<LoginResult> LoginAsync(LoginRequest request);
        
        /// <summary>
        /// 用户登出
        /// </summary>
        Task<bool> LogoutAsync(int userId);
        
        /// <summary>
        /// 验证访问令牌
        /// </summary>
        Task<UserInfo> ValidateTokenAsync(string token);
        
        /// <summary>
        /// 刷新访问令牌
        /// </summary>
        Task<string> RefreshTokenAsync(string token);
        
        /// <summary>
        /// 修改密码
        /// </summary>
        Task<bool> ChangePasswordAsync(int userId, string oldPassword, string newPassword);
        
        /// <summary>
        /// 重置密码
        /// </summary>
        Task<bool> ResetPasswordAsync(int userId, string newPassword);
        
        /// <summary>
        /// 验证密码强度
        /// </summary>
        bool ValidatePasswordStrength(string password);
        
        /// <summary>
        /// 生成密码哈希
        /// </summary>
        string GeneratePasswordHash(string password, string salt);
        
        /// <summary>
        /// 生成盐值
        /// </summary>
        string GenerateSalt();
    }

    /// <summary>
    /// 认证服务实现
    /// </summary>
    public class AuthenticationService : IAuthenticationService
    {
        private readonly IUserRepository _userRepository;
        private readonly IAuthorizationService _authorizationService;
        private const int MaxFailedAttempts = 5;
        private const int LockoutMinutes = 30;

        public AuthenticationService(IUserRepository userRepository, IAuthorizationService authorizationService)
        {
            _userRepository = userRepository ?? throw new ArgumentNullException(nameof(userRepository));
            _authorizationService = authorizationService ?? throw new ArgumentNullException(nameof(authorizationService));
        }

        public async Task<LoginResult> LoginAsync(LoginRequest request)
        {
            try
            {
                if (request == null || string.IsNullOrWhiteSpace(request.Username) || string.IsNullOrWhiteSpace(request.Password))
                {
                    return new LoginResult
                    {
                        IsSuccess = false,
                        ErrorMessage = "用户名和密码不能为空"
                    };
                }

                // 获取用户
                var user = await _userRepository.GetByUsernameAsync(request.Username);
                if (user == null)
                {
                    return new LoginResult
                    {
                        IsSuccess = false,
                        ErrorMessage = "用户名或密码错误"
                    };
                }

                // 检查账户是否被锁定
                if (user.LockedUntil.HasValue && user.LockedUntil.Value > DateTime.UtcNow)
                {
                    return new LoginResult
                    {
                        IsSuccess = false,
                        ErrorMessage = $"账户已被锁定，请在 {user.LockedUntil.Value.ToLocalTime():yyyy-MM-dd HH:mm:ss} 后重试"
                    };
                }

                // 检查账户是否激活
                if (!user.IsActive)
                {
                    return new LoginResult
                    {
                        IsSuccess = false,
                        ErrorMessage = "账户已被禁用，请联系管理员"
                    };
                }

                // 验证密码
                var passwordHash = GeneratePasswordHash(request.Password, user.Salt);
                if (user.PasswordHash != passwordHash)
                {
                    // 增加失败次数
                    await _userRepository.IncrementFailedLoginAttemptsAsync(user.Id);
                    
                    // 检查是否需要锁定账户
                    if (user.FailedLoginAttempts + 1 >= MaxFailedAttempts)
                    {
                        var lockUntil = DateTime.UtcNow.AddMinutes(LockoutMinutes);
                        await _userRepository.LockUserAccountAsync(user.Id, lockUntil);
                        
                        return new LoginResult
                        {
                            IsSuccess = false,
                            ErrorMessage = $"密码错误次数过多，账户已被锁定 {LockoutMinutes} 分钟"
                        };
                    }

                    return new LoginResult
                    {
                        IsSuccess = false,
                        ErrorMessage = "用户名或密码错误"
                    };
                }

                // 登录成功，重置失败次数
                await _userRepository.ResetFailedLoginAttemptsAsync(user.Id);
                await _userRepository.UpdateLastLoginAsync(user.Id);

                // 获取用户权限和角色
                var userRoles = await _userRepository.GetUserRolesAsync(user.Id);
                var userPermissions = await _userRepository.GetUserPermissionsAsync(user.Id);

                // 生成访问令牌
                var token = GenerateAccessToken(user);
                var tokenExpiry = DateTime.UtcNow.AddHours(8); // 8小时过期

                return new LoginResult
                {
                    IsSuccess = true,
                    User = new UserInfo
                    {
                        Id = user.Id,
                        Name = user.Name,
                        Email = user.Email,
                        IsActive = user.IsActive,
                        LastLogin = user.LastLogin
                    },
                    AccessToken = token,
                    TokenExpiry = tokenExpiry
                };
            }
            catch (Exception ex)
            {
                return new LoginResult
                {
                    IsSuccess = false,
                    ErrorMessage = "登录过程中发生错误，请稍后重试"
                };
            }
        }

        public async Task<bool> LogoutAsync(int userId)
        {
            try
            {
                // 这里可以实现令牌黑名单或其他登出逻辑
                return true;
            }
            catch
            {
                return false;
            }
        }

        public async Task<UserInfo> ValidateTokenAsync(string token)
        {
            try
            {
                // 这里应该实现JWT令牌验证逻辑
                // 由于简化实现，这里返回null
                return null;
            }
            catch
            {
                return null;
            }
        }

        public async Task<string> RefreshTokenAsync(string token)
        {
            try
            {
                // 这里应该实现令牌刷新逻辑
                return null;
            }
            catch
            {
                return null;
            }
        }

        public async Task<bool> ChangePasswordAsync(int userId, string oldPassword, string newPassword)
        {
            try
            {
                var user = await _userRepository.GetByIdAsync(userId);
                if (user == null)
                {
                    return false;
                }

                // 验证旧密码
                var oldPasswordHash = GeneratePasswordHash(oldPassword, user.Salt);
                if (user.PasswordHash != oldPasswordHash)
                {
                    return false;
                }

                // 验证新密码强度
                if (!ValidatePasswordStrength(newPassword))
                {
                    return false;
                }

                // 生成新的盐值和密码哈希
                var newSalt = GenerateSalt();
                var newPasswordHash = GeneratePasswordHash(newPassword, newSalt);

                user.Salt = newSalt;
                user.PasswordHash = newPasswordHash;
                user.UpdatedAt = DateTime.UtcNow;

                return await _userRepository.UpdateAsync(user);
            }
            catch
            {
                return false;
            }
        }

        public async Task<bool> ResetPasswordAsync(int userId, string newPassword)
        {
            try
            {
                var user = await _userRepository.GetByIdAsync(userId);
                if (user == null)
                {
                    return false;
                }

                // 验证新密码强度
                if (!ValidatePasswordStrength(newPassword))
                {
                    return false;
                }

                // 生成新的盐值和密码哈希
                var newSalt = GenerateSalt();
                var newPasswordHash = GeneratePasswordHash(newPassword, newSalt);

                user.Salt = newSalt;
                user.PasswordHash = newPasswordHash;
                user.UpdatedAt = DateTime.UtcNow;
                user.FailedLoginAttempts = 0;
                user.LockedUntil = null;

                return await _userRepository.UpdateAsync(user);
            }
            catch
            {
                return false;
            }
        }

        public bool ValidatePasswordStrength(string password)
        {
            if (string.IsNullOrWhiteSpace(password))
                return false;

            // 密码长度至少8位
            if (password.Length < 8)
                return false;

            // 至少包含一个数字
            bool hasNumber = false;
            // 至少包含一个字母
            bool hasLetter = false;

            foreach (char c in password)
            {
                if (char.IsDigit(c))
                    hasNumber = true;
                if (char.IsLetter(c))
                    hasLetter = true;
            }

            return hasNumber && hasLetter;
        }

        public string GeneratePasswordHash(string password, string salt)
        {
            using (var sha256 = SHA256.Create())
            {
                var saltedPassword = password + salt;
                var hashedBytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(saltedPassword));
                return Convert.ToBase64String(hashedBytes);
            }
        }

        public string GenerateSalt()
        {
            var saltBytes = new byte[32];
            using (var rng = RandomNumberGenerator.Create())
            {
                rng.GetBytes(saltBytes);
            }
            return Convert.ToBase64String(saltBytes);
        }

        private string GenerateAccessToken(User user)
        {
            // 这里应该实现JWT令牌生成逻辑
            // 简化实现，返回一个基于用户ID和时间戳的简单令牌
            var tokenData = $"{user.Id}:{DateTime.UtcNow.Ticks}";
            var tokenBytes = Encoding.UTF8.GetBytes(tokenData);
            return Convert.ToBase64String(tokenBytes);
        }
    }
}