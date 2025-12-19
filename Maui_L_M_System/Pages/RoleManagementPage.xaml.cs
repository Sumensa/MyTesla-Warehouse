using Maui_L_M_System.ViewModels;
using Microsoft.Maui.Controls;

namespace Maui_L_M_System.Pages
{
    public partial class RoleManagementPage : ContentPage
    {
        public RoleManagementPage(RoleManagementViewModel viewModel)
        {
            InitializeComponent();
            BindingContext = viewModel;
        }

        protected override void OnAppearing()
        {
            base.OnAppearing();
            ((RoleManagementViewModel)BindingContext).LoadRolesCommand.Execute(null);
        }

        private void OnAddRoleClicked(object sender, EventArgs e)
        {
            ((RoleManagementViewModel)BindingContext).AddRoleCommand.Execute(null);
        }

        private void OnEditRoleClicked(object sender, EventArgs e)
        {
            ((RoleManagementViewModel)BindingContext).EditRoleCommand.Execute(null);
        }

        private void OnDeleteRoleClicked(object sender, EventArgs e)
        {
            ((RoleManagementViewModel)BindingContext).DeleteRoleCommand.Execute(null);
        }

        private void OnAssignPermissionsClicked(object sender, EventArgs e)
        {
            ((RoleManagementViewModel)BindingContext).AssignPermissionsCommand.Execute(null);
        }

        private void OnRefreshClicked(object sender, EventArgs e)
        {
            ((RoleManagementViewModel)BindingContext).LoadRolesCommand.Execute(null);
        }
    }
}