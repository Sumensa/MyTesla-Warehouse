using System;
using System.Collections.Generic;
using System.Text.Json;

namespace CommunicationLibrary.Utils
{

    /// <summary>
    /// 设备连接配置
    /// </summary>
    class DeviceConnectionConfig
    {
        /// <summary>
        /// IP地址
        /// </summary>
        public string IpAddress { get; set; } = string.Empty;

        /// <summary>
        /// 端口号
        /// </summary>
        public int Port { get; set; }

        /// <summary>
        /// 超时时间（毫秒）
        /// </summary>
        public int Timeout { get; set; } = 5000;

        /// <summary>
        /// 附加参数
        /// </summary>
        public Dictionary<string, object> AdditionalParameters { get; set; } = new Dictionary<string, object>();
    }
    /// <summary>
    /// 设备配置助手类
    /// </summary>
    public static class DeviceConfigHelper
    {
        /// <summary>
        /// 解析并打印设备连接配置
        /// </summary>
        /// <param name="connectionConfig">连接配置JSON字符串</param>
        public static void PrintConnectionConfig(string connectionConfig)
        {
            try
            {
                System.Diagnostics.Debug.WriteLine($"原始连接配置: {connectionConfig}");
                
                if (string.IsNullOrWhiteSpace(connectionConfig))
                {
                    System.Diagnostics.Debug.WriteLine("连接配置为空");
                    return;
                }

                // 尝试解析为标准DeviceConnectionConfig格式
                try
                {
                    var config = JsonSerializer.Deserialize<DeviceConnectionConfig>(connectionConfig);
                    if (config != null)
                    {
                        System.Diagnostics.Debug.WriteLine($"解析为标准格式:");
                        System.Diagnostics.Debug.WriteLine($"  IP地址: {config.IpAddress}");
                        System.Diagnostics.Debug.WriteLine($"  端口: {config.Port}");
                        System.Diagnostics.Debug.WriteLine($"  超时: {config.Timeout}");
                        System.Diagnostics.Debug.WriteLine($"  附加参数数量: {config.AdditionalParameters?.Count ?? 0}");
                        
                        if (config.AdditionalParameters != null)
                        {
                            foreach (var param in config.AdditionalParameters)
                            {
                                System.Diagnostics.Debug.WriteLine($"    {param.Key}: {param.Value}");
                            }
                        }
                        return;
                    }
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"解析为标准格式失败: {ex.Message}");
                }

                // 尝试解析为字典格式
                try
                {
                    var dict = JsonSerializer.Deserialize<Dictionary<string, object>>(connectionConfig);
                    if (dict != null)
                    {
                        System.Diagnostics.Debug.WriteLine("解析为字典格式:");
                        foreach (var kvp in dict)
                        {
                            System.Diagnostics.Debug.WriteLine($"  {kvp.Key}: {kvp.Value}");
                        }
                        return;
                    }
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"解析为字典格式失败: {ex.Message}");
                }

                System.Diagnostics.Debug.WriteLine("无法解析连接配置");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"解析连接配置时发生异常: {ex.Message}");
            }
        }
    }
}