using DB_Core.Models.DTOs;
using DB_Core.Models.Models;
using DB_Core.Models.Services;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;

namespace Maui_L_M_System.ViewModels
{
    public class PermissionManagementViewModel : INotifyPropertyChanged
    {
        private readonly IPermissionManagementService _permissionManagementService;

        private ObservableCollection<Permission> _permissions;
        private Permission _selectedPermission;
        private bool _isPermissionSelected;

        public ObservableCollection<Permission> Permissions
        {
            get => _permissions;
            set
            {
                _permissions = value;
                OnPropertyChanged();
            }
        }

        public Permission SelectedPermission
        {
            get => _selectedPermission;
            set
            {
                _selectedPermission = value;
                IsPermissionSelected = value != null;
                OnPropertyChanged();
            }
        }

        public bool IsPermissionSelected
        {
            get => _isPermissionSelected;
            set
            {
                _isPermissionSelected = value;
                OnPropertyChanged();
            }
        }

        public ICommand LoadPermissionsCommand { get; }
        public ICommand AddPermissionCommand { get; }
        public ICommand EditPermissionCommand { get; }
        public ICommand DeletePermissionCommand { get; }

        public PermissionManagementViewModel(IPermissionManagementService permissionManagementService)
        {
            _permissionManagementService = permissionManagementService;

            Permissions = new ObservableCollection<Permission>();

            LoadPermissionsCommand = new Command(async () => await LoadPermissionsAsync());
            AddPermissionCommand = new Command(async () => await AddPermissionAsync());
            EditPermissionCommand = new Command(async () => await EditPermissionAsync(), () => IsPermissionSelected);
            DeletePermissionCommand = new Command(async () => await DeletePermissionAsync(), () => IsPermissionSelected);
        }

        private async Task LoadPermissionsAsync()
        {
            try
            {
                var permissions = await _permissionManagementService.GetAllPermissionsAsync();
                Permissions = new ObservableCollection<Permission>(permissions);
            }
            catch (Exception ex)
            {
                // 处理异常
                await Application.Current.MainPage.DisplayAlert("错误", $"加载权限失败: {ex.Message}", "确定");
            }
        }

        private async Task AddPermissionAsync()
        {
            // 实现添加权限逻辑
            await Application.Current.MainPage.DisplayAlert("提示", "添加权限功能待实现", "确定");
        }

        private async Task EditPermissionAsync()
        {
            // 实现编辑权限逻辑
            await Application.Current.MainPage.DisplayAlert("提示", "编辑权限功能待实现", "确定");
        }

        private async Task DeletePermissionAsync()
        {
            if (SelectedPermission == null) return;

            bool confirm = await Application.Current.MainPage.DisplayAlert(
                "确认删除", 
                $"确定要删除权限 {SelectedPermission.Resource}:{SelectedPermission.Action} 吗？", 
                "确定", 
                "取消");

            if (confirm)
            {
                try
                {
                    bool result = await _permissionManagementService.DeletePermissionAsync(SelectedPermission.Id);
                    if (result)
                    {
                        Permissions.Remove(SelectedPermission);
                        SelectedPermission = null;
                        await Application.Current.MainPage.DisplayAlert("成功", "权限删除成功", "确定");
                    }
                    else
                    {
                        await Application.Current.MainPage.DisplayAlert("错误", "权限删除失败", "确定");
                    }
                }
                catch (Exception ex)
                {
                    await Application.Current.MainPage.DisplayAlert("错误", $"删除权限失败: {ex.Message}", "确定");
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