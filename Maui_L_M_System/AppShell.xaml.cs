using Maui_L_M_System.Pages;

namespace Maui_L_M_System
{
    public partial class AppShell : Shell
    {
        public AppShell()
        {
            InitializeComponent();
            RegisterRoutes();
        }

        private void RegisterRoutes()
        {
            Routing.RegisterRoute("DeviceEdit", typeof(DeviceEditPage));
            Routing.RegisterRoute("DataPointManagement", typeof(DataPointManagementPage));
            Routing.RegisterRoute("DataPointEdit", typeof(DataPointEditPage));
            Routing.RegisterRoute("Monitoring", typeof(MonitoringPage));
            Routing.RegisterRoute("MonitoringConfiguration", typeof(MonitoringConfigurationPage));
            Routing.RegisterRoute("TestPage", typeof(TestPage));
        }
    }
}
