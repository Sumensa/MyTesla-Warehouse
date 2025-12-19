using Maui_L_M_System.Global;
using Maui_L_M_System.ViewModels;
using Microsoft.Maui.Controls;

namespace Maui_L_M_System.Pages
{
    public partial class MonitoringPage : ContentPage
    {
        MonitoringViewModel _viewModel;
        public MonitoringPage(MonitoringViewModel viewModel)
        {
            InitializeComponent();
            _viewModel = viewModel;
            BindingContext = viewModel;
            CoreAction.ReferenceCollectionView += () => {
                MainThread.BeginInvokeOnMainThread(() =>
                {
                    // 1. 先设为 null，触发解绑
                    RealTimeDataCollectionView.ItemsSource = null;
                    // 2. 重新赋值，触发重新绑定（UI 刷新）
                    RealTimeDataCollectionView.ItemsSource = _viewModel.RealTimeData;
                });
            };

        }

        // 添加无参数构造函数用于Shell导航
        public MonitoringPage() : this(App.Services.GetRequiredService<MonitoringViewModel>())
        {
            
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            
            if (BindingContext is MonitoringViewModel viewModel)
            {
                await viewModel.InitializeAsync();
            }
        }

        protected override void OnDisappearing()
        {
            base.OnDisappearing();
            
            // 页面消失时只保存状态，不停止监控
            // 监控继续在后台运行，用户可以切换回来查看状态
        }
    }
}