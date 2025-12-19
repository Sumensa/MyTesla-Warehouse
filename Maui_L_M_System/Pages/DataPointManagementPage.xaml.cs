using Maui_L_M_System.ViewModels;
using Microsoft.Maui.Controls;

namespace Maui_L_M_System.Pages
{
    [QueryProperty(nameof(DeviceId), "deviceId")]
    public partial class DataPointManagementPage : ContentPage
    {
        private int _deviceId;
        
        public int DeviceId
        {
            get => _deviceId;
            set
            {
                _deviceId = value;
                OnPropertyChanged();
            }
        }

        public DataPointManagementPage(DataPointManagementViewModel viewModel)
        {
            InitializeComponent();
            BindingContext = viewModel;
        }

        // 添加无参数构造函数用于Shell导航
        public DataPointManagementPage() : this(App.Services.GetRequiredService<DataPointManagementViewModel>())
        {
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            
            if (BindingContext is DataPointManagementViewModel viewModel && DeviceId > 0)
            {
                await viewModel.InitializeAsync(DeviceId);
            }
        }
    }
}