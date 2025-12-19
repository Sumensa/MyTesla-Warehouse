using Maui_L_M_System.ViewModels;
using Microsoft.Maui.Controls;

namespace Maui_L_M_System.Pages
{
    public partial class UserManagementPage : ContentPage
    {
        public UserManagementPage(UserManagementViewModel viewModel)
        {
            InitializeComponent();
            BindingContext = viewModel;
        }

        protected override void OnAppearing()
        {
            base.OnAppearing();
            ((UserManagementViewModel)BindingContext).LoadUsersCommand.Execute(null);
        }

        private void OnAddUserClicked(object sender, EventArgs e)
        {
            ((UserManagementViewModel)BindingContext).AddUserCommand.Execute(null);
        }

        private void OnEditUserClicked(object sender, EventArgs e)
        {
            ((UserManagementViewModel)BindingContext).EditUserCommand.Execute(null);
        }

        private void OnDeleteUserClicked(object sender, EventArgs e)
        {
            ((UserManagementViewModel)BindingContext).DeleteUserCommand.Execute(null);
        }

        private void OnRefreshClicked(object sender, EventArgs e)
        {
            ((UserManagementViewModel)BindingContext).LoadUsersCommand.Execute(null);
        }
    }
}