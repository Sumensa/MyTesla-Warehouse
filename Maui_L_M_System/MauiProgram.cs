using Maui_L_M_System.Extensions;
using Maui_L_M_System.Pages;
using Maui_L_M_System.Services;
using Maui_L_M_System.ViewModels;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

using System.Reflection;

namespace Maui_L_M_System
{
    public static class MauiProgram
    {
        public static MauiApp CreateMauiApp()
        {
            var builder = MauiApp.CreateBuilder();
            builder
                .UseMauiApp<App>()
                .ConfigureFonts(fonts =>
                {
                    fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                    fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
                });

#if DEBUG
    		builder.Logging.AddDebug();
#endif


            // 加载本地配置文件（仅数据库和日志配置）
            var configuration = LoadLocalConfiguration();
            builder.Services.AddSingleton<IConfiguration>(configuration);

            // 使用 ServiceCollectionExtensions 注册所有实验室服务
            builder.Services.AddLaboratoryServices(configuration);

            // 注册配置服务
            builder.Services.AddScoped<IConfigurationService, ConfigurationService>();

            // Register ViewModels
            RegisterViewModels(builder.Services);

            // Register Pages
            RegisterPages(builder.Services);
            return builder.Build();
        }


        /// <summary>
        /// 加载本地配置文件（仅数据库和日志配置）
        /// </summary>
        private static IConfiguration LoadLocalConfiguration()
        {
            var configBuilder = new ConfigurationBuilder();

            try
            {
                // 获取应用程序目录
                var appDirectory = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
                var configPath = Path.Combine(appDirectory, "appsettings.json");

                // 如果配置文件存在，加载它
                if (File.Exists(configPath))
                {
                    configBuilder.AddJsonFile(configPath, optional: false, reloadOnChange: true);
                }
                else
                {
                    // 如果配置文件不存在，创建默认配置
                    CreateDefaultConfigFile(configPath);
                    configBuilder.AddJsonFile(configPath, optional: false, reloadOnChange: true);
                }
            }
            catch (Exception ex)
            {
                // 如果加载配置文件失败，使用内存配置作为后备
                var fallbackSettings = new Dictionary<string, string>
                {
                    ["Database:ConnectionString"] = "LaboratoryManagement.db",
                    ["Database:Provider"] = "SQLite",
                    ["Database:CommandTimeout"] = "30",
                    ["Logging:LogLevel:Default"] = "Information",
                    ["Logging:LogLevel:Microsoft"] = "Warning",
                    ["Logging:LogLevel:System"] = "Warning"
                };
                configBuilder.AddInMemoryCollection(fallbackSettings);
            }

            return configBuilder.Build();
        }

        /// <summary>
        /// 创建默认配置文件
        /// </summary>
        private static void CreateDefaultConfigFile(string configPath)
        {
            var defaultConfig = new
            {
                Database = new
                {
                    ConnectionString = "LaboratoryManagement.db",
                    Provider = "SQLite",
                    CommandTimeout = 30
                },
                Logging = new
                {
                    LogLevel = new
                    {
                        Default = "Information",
                        Microsoft = "Warning",
                        System = "Warning"
                    },
                    LogDirectory = "Logs",
                    MaxLogFiles = 10,
                    MaxLogSizeInMB = 50
                }
            };

            var json = System.Text.Json.JsonSerializer.Serialize(defaultConfig, new System.Text.Json.JsonSerializerOptions
            {
                WriteIndented = true
            });

            Directory.CreateDirectory(Path.GetDirectoryName(configPath));
            File.WriteAllText(configPath, json);
        }



        private static void RegisterViewModels(IServiceCollection services)
        {
            // 修改DeviceManagementViewModel的注册方式
            services.AddSingleton<DeviceManagementViewModel>(provider =>
            {
                var deviceService = provider.GetRequiredService<DB_Core.Models.Interfaces.Services.IDeviceService>();
                var backgroundUpdateService = provider.GetRequiredService<Maui_L_M_System.Services.GlobalBackgroundUpdateService>();
                return new DeviceManagementViewModel(deviceService, backgroundUpdateService);
            });
            services.AddSingleton<DeviceEditViewModel>();
            services.AddSingleton<DataPointManagementViewModel>();
            services.AddSingleton<DataPointEditViewModel>();
            services.AddSingleton<ConfigurationViewModel>();
            // 修改MonitoringViewModel的注册方式，使其能够注入GlobalBackgroundUpdateService和IMonitoringService
            services.AddSingleton<MonitoringViewModel>(provider =>
            {
                var deviceService = provider.GetRequiredService<DB_Core.Models.Interfaces.Services.IDeviceService>();
                var backgroundUpdateService = provider.GetRequiredService<Maui_L_M_System.Services.GlobalBackgroundUpdateService>();
                var monitoringService = provider.GetRequiredService<DB_Core.Models.Interfaces.Services.IMonitoringService>();
                var protocolFactory = provider.GetRequiredService<CommunicationLibrary.Interfaces.ICommunicationProtocolFactory>();
                return new MonitoringViewModel(deviceService, backgroundUpdateService, monitoringService, protocolFactory);
            });
            services.AddSingleton<MonitoringConfigurationViewModel>();
            services.AddSingleton<DataAnalysisViewModel>();
            
            // 注册新的管理ViewModels
            services.AddSingleton<UserManagementViewModel>();
            services.AddSingleton<RoleManagementViewModel>();
            services.AddSingleton<PermissionManagementViewModel>();
        }

        private static void RegisterPages(IServiceCollection services)
        {
            services.AddSingleton<MainPage>();
            // 修改LoginPage的注册方式，使其能够注入所需的服务
            services.AddTransient<LoginPage>(provider =>
            {
                var authenticationService = provider.GetRequiredService<DB_Core.Models.Services.IAuthenticationService>();
                var permissionContextService = provider.GetRequiredService<DB_Core.Models.Services.IPermissionContextService>();
                return new LoginPage(authenticationService, permissionContextService);
            });
            services.AddSingleton<EquipmentPage>();
            services.AddSingleton<DeviceEditPage>();
            services.AddSingleton<DataPointManagementPage>();
            services.AddSingleton<DataPointEditPage>();
            services.AddSingleton<MonitoringPage>();
            services.AddSingleton<MonitoringConfigurationPage>();
            services.AddSingleton<DataAnalysisPage>();
            services.AddSingleton<DataManagementPage>();
            services.AddSingleton<TestPage>();
            services.AddSingleton<ConfigurationPage>();
            
            // 注册新的管理页面
            services.AddSingleton<UserManagementPage>();
            services.AddSingleton<RoleManagementPage>();
            services.AddSingleton<PermissionManagementPage>();

            // AppShell 应该是单例
            services.AddSingleton<AppShell>();
        }
    }
}
