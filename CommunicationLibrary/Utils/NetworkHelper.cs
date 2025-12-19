using System;
using System.Net.Sockets;
using System.Threading.Tasks;

namespace CommunicationLibrary.Utils
{
    /// <summary>
    /// 网络助手类
    /// </summary>
    public static class NetworkHelper
    {
        /// <summary>
        /// 测试TCP连接
        /// </summary>
        /// <param name="host">主机地址</param>
        /// <param name="port">端口号</param>
        /// <param name="timeout">超时时间（毫秒）</param>
        /// <returns>连接是否成功</returns>
        public static async Task<bool> TestTcpConnectionAsync(string host, int port, int timeout = 5000)
        {
            try
            {
                System.Diagnostics.Debug.WriteLine($"开始测试TCP连接到 {host}:{port}");
                
                using (var client = new TcpClient())
                {
                    var connectTask = client.ConnectAsync(host, port);
                    var timeoutTask = Task.Delay(timeout);
                    
                    var completedTask = await Task.WhenAny(connectTask, timeoutTask);
                    
                    if (completedTask == timeoutTask)
                    {
                        System.Diagnostics.Debug.WriteLine($"连接超时 ({timeout}ms)");
                        return false;
                    }
                    
                    // 确保连接任务完成以捕获任何异常
                    await connectTask;
                    
                    var isConnected = client.Connected;
                    System.Diagnostics.Debug.WriteLine($"连接结果: {isConnected}");
                    return isConnected;
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"连接测试失败: {ex.Message}");
                return false;
            }
        }
        
        /// <summary>
        /// 解析主机地址
        /// </summary>
        /// <param name="host">主机地址</param>
        /// <returns>解析后的IP地址</returns>
        public static async Task<System.Net.IPAddress[]> ResolveHostAsync(string host)
        {
            try
            {
                System.Diagnostics.Debug.WriteLine($"解析主机地址: {host}");
                var addresses = await System.Net.Dns.GetHostAddressesAsync(host);
                //System.Diagnostics.Debug.WriteLine($"解析结果: {string.Join(", ", addresses)}");
                return addresses;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"主机地址解析失败: {ex.Message}");
                return new System.Net.IPAddress[0];
            }
        }
    }
}