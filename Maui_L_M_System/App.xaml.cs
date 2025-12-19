using Maui_L_M_System.Pages;
using Maui_L_M_System.Services;

namespace Maui_L_M_System
{
    public partial class App : Application
    {
        public App()
        {
            InitializeComponent();
            // 初始化数据库表
            InitializeDatabase();
        }

        protected override Window CreateWindow(IActivationState? activationState)
        {
            // 首先显示登录页面
            var loginPage = Services.GetService<LoginPage>();
            return new Window(loginPage);
        }

        #region 数据库和依赖注入服务配置

        public static IServiceProvider services;
        public static IServiceProvider Services { get => services; }

        public static void ConfigureServices(IServiceCollection _services)
        {
            services = _services.BuildServiceProvider();
        }

        public static void ConfigureServices(IServiceProvider _services)
        {
            services = _services;
        }

        private void InitializeDatabase()
        {
            try
            {
                var dbInitService = Services.GetService<DatabaseInitializationService>();
                if (dbInitService != null)
                {
                    dbInitService.InitializeDatabaseAsync().Wait();
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"数据库初始化失败: {ex.Message}");
            }
        }
        #endregion
    }
}