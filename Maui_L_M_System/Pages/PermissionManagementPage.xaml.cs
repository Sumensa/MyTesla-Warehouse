using Maui_L_M_System.ViewModels;
using Microsoft.Maui.Controls;

namespace Maui_L_M_System.Pages
{
    public partial class PermissionManagementPage : ContentPage
    {
        public PermissionManagementPage(PermissionManagementViewModel viewModel)
        {
            InitializeComponent();
            BindingContext = viewModel;
        }

        protected override void OnAppearing()
        {
            base.OnAppearing();
            ((PermissionManagementViewModel)BindingContext).LoadPermissionsCommand.Execute(null);
        }

        private void OnAddPermissionClicked(object sender, EventArgs e)
        {
            ((PermissionManagementViewModel)BindingContext).AddPermissionCommand.Execute(null);
        }

        private void OnEditPermissionClicked(object sender, EventArgs e)
        {
            ((PermissionManagementViewModel)BindingContext).EditPermissionCommand.Execute(null);
        }

        private void OnDeletePermissionClicked(object sender, EventArgs e)
        {
            ((PermissionManagementViewModel)BindingContext).DeletePermissionCommand.Execute(null);
        }

        private void OnRefreshClicked(object sender, EventArgs e)
        {
            ((PermissionManagementViewModel)BindingContext).LoadPermissionsCommand.Execute(null);
        }
    }
}