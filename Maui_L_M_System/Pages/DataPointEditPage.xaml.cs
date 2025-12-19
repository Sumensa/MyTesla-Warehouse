using Maui_L_M_System.ViewModels;
using Microsoft.Maui.Controls;

namespace Maui_L_M_System.Pages
{
    [QueryProperty(nameof(DeviceId), "deviceId")]
    [QueryProperty(nameof(DataPointId), "dataPointId")]
    public partial class DataPointEditPage : ContentPage
    {
        private int _deviceId;
        private int _dataPointId;
        
        public int DeviceId
        {
            get => _deviceId;
            set
            {
                _deviceId = value;
                OnPropertyChanged();
            }
        }
        
        public int DataPointId
        {
            get => _dataPointId;
            set
            {
                _dataPointId = value;
                OnPropertyChanged();
            }
        }

        public DataPointEditPage(DataPointEditViewModel viewModel)
        {
            InitializeComponent();
            BindingContext = viewModel;
        }

        // 添加无参数构造函数用于Shell导航
        public DataPointEditPage() : this(App.Services.GetRequiredService<DataPointEditViewModel>())
        {
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            
            if (BindingContext is DataPointEditViewModel viewModel && DeviceId > 0)
            {
                if (DataPointId > 0)
                {
                    await viewModel.InitializeAsync(DeviceId, DataPointId);
                }
                else
                {
                    await viewModel.InitializeAsync(DeviceId);
                }
            }
        }
    }
}