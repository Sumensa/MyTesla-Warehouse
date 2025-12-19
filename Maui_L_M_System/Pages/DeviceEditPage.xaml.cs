using Maui_L_M_System.ViewModels;
using Microsoft.Maui.Controls;

namespace Maui_L_M_System.Pages
{
    [QueryProperty(nameof(DeviceId), "deviceId")]
    public partial class DeviceEditPage : ContentPage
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

        public DeviceEditPage(DeviceEditViewModel viewModel)
        {
            InitializeComponent();
            BindingContext = viewModel;
        }

        // 添加无参数构造函数用于Shell导航
        public DeviceEditPage() : this(App.Services.GetRequiredService<DeviceEditViewModel>())
        {
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            
            if (BindingContext is DeviceEditViewModel viewModel)
            {
                if (DeviceId > 0)
                {
                    await viewModel.InitializeAsync(DeviceId);
                }
                else
                {
                    viewModel.Initialize();
                }
            }
        }
    }
}