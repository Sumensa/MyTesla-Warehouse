using Maui_L_M_System.ViewModels;
using Microsoft.Maui.Controls;

namespace Maui_L_M_System.Pages
{
    public partial class MonitoringConfigurationPage : ContentPage
    {
        public MonitoringConfigurationPage(MonitoringConfigurationViewModel viewModel)
        {
            InitializeComponent();
            BindingContext = viewModel;
        }
    }
}