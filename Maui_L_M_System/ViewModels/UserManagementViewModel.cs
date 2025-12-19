using DB_Core.Models.DTOs;
using DB_Core.Models.Models;
using DB_Core.Models.Services;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;

namespace Maui_L_M_System.ViewModels
{
    public class UserManagementViewModel : INotifyPropertyChanged
    {
        private readonly IUserManagementService _userManagementService;
        private readonly IAuthenticationService _authenticationService;
        private readonly IAuthorizationService _authorizationService;

        private ObservableCollection<UserInfo> _users;
        private UserInfo _selectedUser;
        private bool _isUserSelected;

        public ObservableCollection<UserInfo> Users
        {
            get => _users;
            set
            {
                _users = value;
                OnPropertyChanged();
            }
        }

        public UserInfo SelectedUser
        {
            get => _selectedUser;
            set
            {
                _selectedUser = value;
                IsUserSelected = value != null;
                OnPropertyChanged();
            }
        }

        public bool IsUserSelected
        {
            get => _isUserSelected;
            set
            {
                _isUserSelected = value;
                OnPropertyChanged();
            }
        }

        public ICommand LoadUsersCommand { get; }
        public ICommand AddUserCommand { get; }
        public ICommand EditUserCommand { get; }
        public ICommand DeleteUserCommand { get; }

        public UserManagementViewModel(
            IUserManagementService userManagementService,
            IAuthenticationService authenticationService,
            IAuthorizationService authorizationService)
        {
            _userManagementService = userManagementService;
            _authenticationService = authenticationService;
            _authorizationService = authorizationService;

            Users = new ObservableCollection<UserInfo>();

            LoadUsersCommand = new Command(async () => await LoadUsersAsync());
            AddUserCommand = new Command(async () => await AddUserAsync());
            EditUserCommand = new Command(async () => await EditUserAsync(), () => IsUserSelected);
            DeleteUserCommand = new Command(async () => await DeleteUserAsync(), () => IsUserSelected);
        }

        private async Task LoadUsersAsync()
        {
            try
            {
                var users = await _userManagementService.GetAllUsersAsync();
                Users = new ObservableCollection<UserInfo>(users);
            }
            catch (Exception ex)
            {
                // 处理异常
                await Application.Current.MainPage.DisplayAlert("错误", $"加载用户失败: {ex.Message}", "确定");
            }
        }

        private async Task AddUserAsync()
        {
            // 实现添加用户逻辑
            await Application.Current.MainPage.DisplayAlert("提示", "添加用户功能待实现", "确定");
        }

        private async Task EditUserAsync()
        {
            // 实现编辑用户逻辑
            await Application.Current.MainPage.DisplayAlert("提示", "编辑用户功能待实现", "确定");
        }

        private async Task DeleteUserAsync()
        {
            if (SelectedUser == null) return;

            bool confirm = await Application.Current.MainPage.DisplayAlert(
                "确认删除", 
                $"确定要删除用户 {SelectedUser.Name} 吗？", 
                "确定", 
                "取消");

            if (confirm)
            {
                try
                {
                    bool result = await _userManagementService.DeleteUserAsync(SelectedUser.Id);
                    if (result)
                    {
                        Users.Remove(SelectedUser);
                        SelectedUser = null;
                        await Application.Current.MainPage.DisplayAlert("成功", "用户删除成功", "确定");
                    }
                    else
                    {
                        await Application.Current.MainPage.DisplayAlert("错误", "用户删除失败", "确定");
                    }
                }
                catch (Exception ex)
                {
                    await Application.Current.MainPage.DisplayAlert("错误", $"删除用户失败: {ex.Message}", "确定");
                }
            }
        }

        public event PropertyChangedEventHandler PropertyChanged;

        protected virtual void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}