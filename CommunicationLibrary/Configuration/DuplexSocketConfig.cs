namespace CommunicationLibrary.Configuration
{
    /// <summary>
    /// 全双工Socket连接配置
    /// </summary>
    public class DuplexSocketConfig
    {
        /// <summary>
        /// IP地址
        /// </summary>
        public string IpAddress { get; set; } = "127.0.0.1";
        
        /// <summary>
        /// 端口号
        /// </summary>
        public int Port { get; set; } = 8080;
        
        /// <summary>
        /// 连接超时时间（毫秒）
        /// </summary>
        public int ConnectTimeout { get; set; } = 5000;
        
        /// <summary>
        /// 接收超时时间（毫秒）
        /// </summary>
        public int ReceiveTimeout { get; set; } = 30000;
        
        /// <summary>
        /// 发送超时时间（毫秒）
        /// </summary>
        public int SendTimeout { get; set; } = 5000;
        
        /// <summary>
        /// 是否启用自动重连
        /// </summary>
        public bool AutoReconnect { get; set; } = true;
        
        /// <summary>
        /// 最大重连次数（0表示无限重连）
        /// </summary>
        public int MaxReconnectAttempts { get; set; } = 5;
        
        /// <summary>
        /// 重连间隔时间（毫秒）
        /// </summary>
        public int ReconnectInterval { get; set; } = 3000;
        
        /// <summary>
        /// 是否保持连接活跃
        /// </summary>
        public bool KeepAlive { get; set; } = true;
        
        /// <summary>
        /// 接收缓冲区大小
        /// </summary>
        public int ReceiveBufferSize { get; set; } = 65536;
        
        /// <summary>
        /// 发送缓冲区大小
        /// </summary>
        public int SendBufferSize { get; set; } = 65536;
    }
}