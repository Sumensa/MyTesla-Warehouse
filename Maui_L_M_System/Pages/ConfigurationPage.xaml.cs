using Maui_L_M_System.ViewModels;

namespace Maui_L_M_System.Pages;

public partial class ConfigurationPage : ContentPage
{
    public ConfigurationPage(ConfigurationViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }

    // 添加无参数构造函数用于Shell导航
    public ConfigurationPage() : this(App.Services.GetRequiredService<ConfigurationViewModel>())
    {
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        
        if (BindingContext is ConfigurationViewModel viewModel)
        {
            await viewModel.InitializeAsync();
        }
    }
}