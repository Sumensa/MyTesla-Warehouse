using System;
using Maui_L_M_System.ViewModels;
using Microsoft.Maui.Controls;

namespace Maui_L_M_System.Pages
{
    public partial class EquipmentPage : ContentPage
    {
        public EquipmentPage(DeviceManagementViewModel viewModel)
        {
            InitializeComponent();
            BindingContext = viewModel;
        }

        // 添加无参数构造函数用于Shell导航
        public EquipmentPage() : this(App.Services.GetRequiredService<DeviceManagementViewModel>())
        {
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            
            if (BindingContext is DeviceManagementViewModel viewModel)
            {
                await viewModel.InitializeAsync();
            }
        }

        // 测试导航方法
        public async void TestNavigation()
        {
            try
            {
                await Shell.Current.GoToAsync("DeviceEdit");
            }
            catch (Exception ex)
            {
                await DisplayAlert("导航错误", ex.Message, "确定");
            }
        }
    }
}