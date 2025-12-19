using Maui_L_M_System.ViewModels;

namespace Maui_L_M_System.Pages;

/// <summary>
/// 数据分析页面
/// </summary>
public partial class DataAnalysisPage : ContentPage
{
    private readonly DataAnalysisViewModel _viewModel;

    public DataAnalysisPage(DataAnalysisViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel ?? throw new ArgumentNullException(nameof(viewModel));
        BindingContext = _viewModel;
    }

    // 添加无参数构造函数用于Shell导航
    public DataAnalysisPage() : this(App.Services.GetRequiredService<DataAnalysisViewModel>())
    {
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _viewModel.InitializeAsync();
    }
}