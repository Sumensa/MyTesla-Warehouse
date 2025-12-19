using Microsoft.Extensions.Configuration;

namespace Maui_L_M_System.Services.Configuration
{
    public interface IConfigurationManager
    {
        /// <summary>
        /// 获取配置值
        /// </summary>
        T GetValue<T>(string key, T defaultValue = default);
        
        /// <summary>
        /// 获取配置节
        /// </summary>
        IConfigurationSection GetSection(string key);
        
        /// <summary>
        /// 绑定配置到对象
        /// </summary>
        void Bind<T>(string key, T instance) where T : class;
        
        /// <summary>
        /// 获取连接字符串
        /// </summary>
        string GetConnectionString(string name);
        
        /// <summary>
        /// 重新加载配置
        /// </summary>
        void Reload();
    }
}