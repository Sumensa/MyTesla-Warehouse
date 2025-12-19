using System;
using System.Threading.Tasks;
using Maui_L_M_System.Services;
using Maui_L_M_System.ViewModels;

namespace Maui_L_M_System.Examples
{
    /// <summary>
    /// 自动刷新使用示例
    /// </summary>
    public class AutoRefreshExample
    {
        /// <summary>
        /// 演示如何使用GlobalBackgroundUpdateService
        /// </summary>
        public async Task GlobalBackgroundUpdateServiceExample()
        {
            // 创建服务实例
            using var backgroundUpdateService = new GlobalBackgroundUpdateService();
            
            // 注册一个更新任务
            backgroundUpdateService.RegisterUpdateTask(
                "example_task", 
                async () => 
                {
                    Console.WriteLine($"任务执行时间: {DateTime.Now}");
                    // 模拟一些异步工作
                    await Task.Delay(100);
                }, 
                5, // 每5秒执行一次
                true // 立即启用
            );
            
            // 运行一段时间观察效果
            await Task.Delay(TimeSpan.FromSeconds(20));
            
            // 禁用任务
            backgroundUpdateService.SetTaskEnabled("example_task", false);
            
            // 更新间隔
            backgroundUpdateService.UpdateTaskInterval("example_task", 10); // 改为每10秒执行一次
            
            // 重新启用
            backgroundUpdateService.SetTaskEnabled("example_task", true);
            
            // 再运行一段时间
            await Task.Delay(TimeSpan.FromSeconds(20));
        }
        
        /// <summary>
        /// 演示如何创建自定义的可刷新ViewModel
        /// </summary>
        public class CustomRefreshableViewModel : BaseRefreshableViewModel
        {
            private string _status = "未初始化";
            private int _updateCount = 0;
            
            public CustomRefreshableViewModel(GlobalBackgroundUpdateService backgroundUpdateService) 
                : base(backgroundUpdateService)
            {
                // 注册后台更新任务，每3秒执行一次，初始启用
                RegisterBackgroundUpdate(3, true);
            }
            
            public string Status
            {
                get => _status;
                set => SetProperty(ref _status, value);
            }
            
            public int UpdateCount
            {
                get => _updateCount;
                set => SetProperty(ref _updateCount, value);
            }
            
            /// <summary>
            /// 实现后台更新逻辑
            /// </summary>
            protected override async Task OnBackgroundUpdateAsync()
            {
                // 在后台线程执行
                UpdateCount++;
                var newStatus = $"更新 #{UpdateCount} at {DateTime.Now:HH:mm:ss}";
                
                // 更新UI需要切换到主线程
                await UpdateUICollectionAsync(() =>
                {
                    Status = newStatus;
                });
                
                // 模拟一些异步工作
                await Task.Delay(50);
            }
        }
    }
}