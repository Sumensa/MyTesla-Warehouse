using System;
using Microsoft.Maui.Controls;
using DB_Core.Models.Services;
using DB_Core.Models.DTOs;
using System.Threading.Tasks;

namespace Maui_L_M_System.Pages
{
    public partial class LoginPage : ContentPage
    {
        private readonly IAuthenticationService _authenticationService;
        private readonly IPermissionContextService _permissionContextService;

        public LoginPage(IAuthenticationService authenticationService, IPermissionContextService permissionContextService)
        {
            InitializeComponent();
            _authenticationService = authenticationService;
            _permissionContextService = permissionContextService;
        }

        private async void OnLoginClicked(object sender, EventArgs e)
        {
            var username = UsernameEntry.Text;
            var password = PasswordEntry.Text;

            // 简单验证
            if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password))
            {
                ErrorLabel.Text = "用户名和密码不能为空";
                ErrorLabel.IsVisible = true;
                return;
            }

            // 调用认证服务进行登录
            var loginRequest = new LoginRequest
            {
                Username = username,
                Password = password
            };

            try
            {
                var loginResult = await _authenticationService.LoginAsync(loginRequest);
                
                if (loginResult.IsSuccess)
                {
                    // 设置当前用户到权限上下文
                    _permissionContextService.SetCurrentUser(loginResult.User.Id);
                    
                    // 登录成功，跳转到主页面
                    var appShell = App.Services.GetRequiredService<AppShell>();
                    Application.Current.MainPage = appShell;
                }
                else
                {
                    ErrorLabel.Text = loginResult.ErrorMessage;
                    ErrorLabel.IsVisible = true;
                }
            }
            catch (Exception ex)
            {
                ErrorLabel.Text = "登录过程中发生错误，请稍后重试";
                ErrorLabel.IsVisible = true;
            }
        }

        private bool ValidateUser(string username, string password)
        {
            // 不再使用这个简单的验证方法
            return true;
        }
    }
}