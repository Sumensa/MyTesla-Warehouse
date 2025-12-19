using System;
using System.Threading.Tasks;
using System.Text.Json;
using CommunicationLibrary.Protocols;
using CommunicationLibrary.Configuration;
using CommunicationLibrary.Events;

namespace CommunicationLibrary.Legacy
{
    /// <summary>
    /// 全双工Socket客户端状态枚举（向后兼容）
    /// </summary>
    public enum DuplexClientStatus
    {
        Disconnected,
        Connecting,
        Connected,
        Reconnecting,
        Failed
    }

    /// <summary>
    /// DuplexSocketClient的包装器，提供向后兼容性
    /// 注意：这是一个过渡性的包装器，建议直接使用新的 DuplexSocketProtocol
    /// </summary>
    [Obsolete("此包装器仅用于过渡期间的向后兼容。请直接使用 ICommunicationProtocolFactory.CreateProtocol(\"DuplexSocket\") 创建新的协议实例。", false)]
    public class DuplexSocketClientWrapper
    {
        #region 单例实现

        private static readonly object Padlock = new object();
        private static DuplexSocketClientWrapper _instance;

        /// <summary>
        /// 单例实例
        /// </summary>
        public static DuplexSocketClientWrapper Instance
        {
            get
            {
                if (_instance == null)
                {
                    lock (Padlock)
                    {
                        if (_instance == null)
                        {
                            _instance = new DuplexSocketClientWrapper();
                        }
                    }
                }
                return _instance;
            }
        }

        #endregion

        #region 字段和属性

        private readonly DuplexSocketProtocol _protocol;
        private DuplexSocketConfig _config;

        /// <summary>
        /// 是否已连接
        /// </summary>
        public bool Connected => _protocol?.IsConnected ?? false;

        /// <summary>
        /// 自动重连状态标志
        /// </summary>
        public bool IsReconnectState => _protocol?.IsReconnectState ?? false;

        #endregion

        #region 事件

        /// <summary>
        /// 接收到数据事件
        /// </summary>
        public event Action<byte[]> ReceivedEvent;

        /// <summary>
        /// 连接状态变化事件
        /// </summary>
        public event Action<DuplexClientStatus> ConnectionStatusChangedEvent;

        /// <summary>
        /// 异常事件，包含详细异常信息
        /// </summary>
        public event Action<Exception> ExceptionEvent;

        #endregion

        #region 构造函数

        /// <summary>
        /// 私有构造函数（单例模式）
        /// </summary>
        private DuplexSocketClientWrapper()
        {
            _protocol = new DuplexSocketProtocol();
            
            // 订阅协议事件
            _protocol.DataReceived += OnProtocolDataReceived;
            _protocol.ConnectionStatusChanged += OnProtocolConnectionStatusChanged;
            _protocol.ErrorOccurred += OnProtocolErrorOccurred;
        }

        #endregion

        #region 公共方法

        /// <summary>
        /// 连接到服务器
        /// </summary>
        /// <param name="ip">IP地址</param>
        /// <param name="port">端口号</param>
        /// <returns>连接任务</returns>
        public async Task Connect(string ip, int port)
        {
            try
            {
                _config = new DuplexSocketConfig
                {
                    IpAddress = ip,
                    Port = port,
                    AutoReconnect = true,
                    MaxReconnectAttempts = 5,
                    ReconnectInterval = 3000,
                    ReceiveTimeout = 30000,
                    SendTimeout = 5000
                };

                await _protocol.InitializeAsync(JsonSerializer.Serialize(_config));
                await _protocol.ConnectAsync();
            }
            catch (Exception ex)
            {
                ExceptionEvent?.Invoke(ex);
                throw;
            }
        }

        /// <summary>
        /// 断开连接
        /// </summary>
        /// <returns>断开连接任务</returns>
        public async Task Disconnect()
        {
            try
            {
                if (_protocol != null)
                {
                    await _protocol.DisconnectAsync();
                }
            }
            catch (Exception ex)
            {
                ExceptionEvent?.Invoke(ex);
                throw;
            }
        }

        /// <summary>
        /// 发送数据
        /// </summary>
        /// <param name="data">要发送的数据</param>
        /// <returns>发送任务</returns>
        public async Task Send(byte[] data)
        {
            try
            {
                if (_protocol == null)
                {
                    throw new InvalidOperationException("协议未初始化");
                }

                await _protocol.SendAsync(data);
            }
            catch (Exception ex)
            {
                ExceptionEvent?.Invoke(ex);
                throw;
            }
        }

        #endregion

        #region 事件处理

        /// <summary>
        /// 处理协议数据接收事件
        /// </summary>
        private void OnProtocolDataReceived(object sender, DataReceivedEventArgs e)
        {
            try
            {
                if (e.RawData != null)
                {
                    ReceivedEvent?.Invoke(e.RawData);
                }
            }
            catch (Exception ex)
            {
                ExceptionEvent?.Invoke(ex);
            }
        }

        /// <summary>
        /// 处理协议连接状态变化事件
        /// </summary>
        private void OnProtocolConnectionStatusChanged(object sender, ConnectionStatusChangedEventArgs e)
        {
            try
            {
                DuplexClientStatus status;
                
                if (e.IsConnected)
                {
                    status = DuplexClientStatus.Connected;
                }
                else
                {
                    // 根据原因判断状态
                    if (e.Reason.Contains("连接"))
                    {
                        status = DuplexClientStatus.Connecting;
                    }
                    else if (e.Reason.Contains("重连"))
                    {
                        status = DuplexClientStatus.Reconnecting;
                    }
                    else if (e.Reason.Contains("失败"))
                    {
                        status = DuplexClientStatus.Failed;
                    }
                    else
                    {
                        status = DuplexClientStatus.Disconnected;
                    }
                }

                ConnectionStatusChangedEvent?.Invoke(status);
            }
            catch (Exception ex)
            {
                ExceptionEvent?.Invoke(ex);
            }
        }

        /// <summary>
        /// 处理协议错误事件
        /// </summary>
        private void OnProtocolErrorOccurred(object sender, CommunicationErrorEventArgs e)
        {
            try
            {
                var exception = e.Exception ?? new Exception(e.ErrorMessage);
                ExceptionEvent?.Invoke(exception);
            }
            catch (Exception ex)
            {
                // 避免无限递归
                try
                {
                    ExceptionEvent?.Invoke(ex);
                }
                catch
                {
                    // 忽略
                }
            }
        }

        #endregion

        #region 配置方法

        /// <summary>
        /// 设置自动重连参数
        /// </summary>
        /// <param name="autoReconnect">是否启用自动重连</param>
        /// <param name="maxAttempts">最大重连次数</param>
        /// <param name="intervalMs">重连间隔（毫秒）</param>
        public void SetReconnectSettings(bool autoReconnect, int maxAttempts = 5, int intervalMs = 3000)
        {
            if (_config != null)
            {
                _config.AutoReconnect = autoReconnect;
                _config.MaxReconnectAttempts = maxAttempts;
                _config.ReconnectInterval = intervalMs;
                
                // 重新初始化协议配置
                try
                {
                    var configJson = JsonSerializer.Serialize(_config);
                    _protocol.InitializeAsync(configJson).Wait();
                }
                catch (Exception ex)
                {
                    ExceptionEvent?.Invoke(ex);
                }
            }
        }

        /// <summary>
        /// 设置超时参数
        /// </summary>
        /// <param name="receiveTimeoutMs">接收超时（毫秒）</param>
        /// <param name="sendTimeoutMs">发送超时（毫秒）</param>
        public void SetTimeoutSettings(int receiveTimeoutMs = 30000, int sendTimeoutMs = 5000)
        {
            if (_config != null)
            {
                _config.ReceiveTimeout = receiveTimeoutMs;
                _config.SendTimeout = sendTimeoutMs;
                
                // 重新初始化协议配置
                try
                {
                    var configJson = JsonSerializer.Serialize(_config);
                    _protocol.InitializeAsync(configJson).Wait();
                }
                catch (Exception ex)
                {
                    ExceptionEvent?.Invoke(ex);
                }
            }
        }

        #endregion

        #region 诊断方法

        /// <summary>
        /// 获取连接信息
        /// </summary>
        /// <returns>连接信息字符串</returns>
        public string GetConnectionInfo()
        {
            if (_config == null)
                return "未配置";

            return $"地址: {_config.IpAddress}:{_config.Port}, " +
                   $"状态: {(Connected ? "已连接" : "未连接")}, " +
                   $"自动重连: {(_config.AutoReconnect ? "启用" : "禁用")}";
        }

        /// <summary>
        /// 获取协议实例（用于高级操作）
        /// </summary>
        /// <returns>底层协议实例</returns>
        [Obsolete("此方法仅用于过渡期间。建议直接使用新的协议接口。")]
        public DuplexSocketProtocol GetProtocol()
        {
            return _protocol;
        }

        #endregion
    }
}