using Android.App;
using Android.Runtime;

namespace Maui_L_M_System
{
    [Application]
    public class MainApplication : MauiApplication
    {
        public MainApplication(IntPtr handle, JniHandleOwnership ownership)
            : base(handle, ownership)
        {
        }

        protected override MauiApp CreateMauiApp()
        {
            MauiApp mauiApp = MauiProgram.CreateMauiApp();
            // 在应用创建后配置服务
            Maui_L_M_System.App.ConfigureServices(mauiApp.Services);
            return mauiApp;
        }
    }
}
