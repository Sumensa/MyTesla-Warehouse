using DB_Core.Models.DTOs;
using DB_Core.Models.Models;
using DB_Core.Models.Services;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;

namespace Maui_L_M_System.ViewModels
{
    public class RoleManagementViewModel : INotifyPropertyChanged
    {
        private readonly IRoleManagementService _roleManagementService;
        private readonly IAuthorizationService _authorizationService;

        private ObservableCollection<Role> _roles;
        private Role _selectedRole;
        private bool _isRoleSelected;

        public ObservableCollection<Role> Roles
        {
            get => _roles;
            set
            {
                _roles = value;
                OnPropertyChanged();
            }
        }

        public Role SelectedRole
        {
            get => _selectedRole;
            set
            {
                _selectedRole = value;
                IsRoleSelected = value != null;
                OnPropertyChanged();
            }
        }

        public bool IsRoleSelected
        {
            get => _isRoleSelected;
            set
            {
                _isRoleSelected = value;
                OnPropertyChanged();
                ((Command)EditRoleCommand).ChangeCanExecute();
                ((Command)DeleteRoleCommand).ChangeCanExecute();
                ((Command)AssignPermissionsCommand).ChangeCanExecute();
            }
        }

        public ICommand LoadRolesCommand { get; }
        public ICommand AddRoleCommand { get; }
        public ICommand EditRoleCommand { get; }
        public ICommand DeleteRoleCommand { get; }
        public ICommand AssignPermissionsCommand { get; }

        public RoleManagementViewModel(
            IRoleManagementService roleManagementService,
            IAuthorizationService authorizationService)
        {
            _roleManagementService = roleManagementService;
            _authorizationService = authorizationService;

            Roles = new ObservableCollection<Role>();

            LoadRolesCommand = new Command(async () => await LoadRolesAsync());
            AddRoleCommand = new Command(async () => await AddRoleAsync());
            EditRoleCommand = new Command(async () => await EditRoleAsync(), () => IsRoleSelected);
            DeleteRoleCommand = new Command(async () => await DeleteRoleAsync(), () => IsRoleSelected);
            AssignPermissionsCommand = new Command(async () => await AssignPermissionsAsync(), () => IsRoleSelected);
        }

        private async Task LoadRolesAsync()
        {
            try
            {
                var roles = await _roleManagementService.GetAllRolesAsync();
                Roles = new ObservableCollection<Role>(roles);
            }
            catch (Exception ex)
            {
                // 处理异常
                await Application.Current.MainPage.DisplayAlert("错误", $"加载角色失败: {ex.Message}", "确定");
            }
        }

        private async Task AddRoleAsync()
        {
            // 实现添加角色逻辑
            await Application.Current.MainPage.DisplayAlert("提示", "添加角色功能待实现", "确定");
        }

        private async Task EditRoleAsync()
        {
            // 实现编辑角色逻辑
            await Application.Current.MainPage.DisplayAlert("提示", "编辑角色功能待实现", "确定");
        }

        private async Task DeleteRoleAsync()
        {
            if (SelectedRole == null) return;

            bool confirm = await Application.Current.MainPage.DisplayAlert(
                "确认删除", 
                $"确定要删除角色 {SelectedRole.Name} 吗？", 
                "确定", 
                "取消");

            if (confirm)
            {
                try
                {
                    bool result = await _roleManagementService.DeleteRoleAsync(SelectedRole.Id);
                    if (result)
                    {
                        Roles.Remove(SelectedRole);
                        SelectedRole = null;
                        await Application.Current.MainPage.DisplayAlert("成功", "角色删除成功", "确定");
                    }
                    else
                    {
                        await Application.Current.MainPage.DisplayAlert("错误", "角色删除失败", "确定");
                    }
                }
                catch (Exception ex)
                {
                    await Application.Current.MainPage.DisplayAlert("错误", $"删除角色失败: {ex.Message}", "确定");
                }
            }
        }

        private async Task AssignPermissionsAsync()
        {
            // 实现分配权限逻辑
            await Application.Current.MainPage.DisplayAlert("提示", "分配权限功能待实现", "确定");
        }

        public event PropertyChangedEventHandler PropertyChanged;

        protected virtual void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}