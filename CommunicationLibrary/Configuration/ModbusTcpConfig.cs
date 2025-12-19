namespace CommunicationLibrary.Configuration
{
    /// <summary>
    /// ModbusTCP连接配置
    /// </summary>
    public class ModbusTcpConfig
    {
        /// <summary>
        /// IP地址
        /// </summary>
        public string IpAddress { get; set; } = "127.0.0.1";
        
        /// <summary>
        /// 端口号
        /// </summary>
        public int Port { get; set; } = 502;
        
        /// <summary>
        /// 连接超时时间（毫秒）
        /// </summary>
        public int ConnectTimeout { get; set; } = 5000;
        
        /// <summary>
        /// 接收超时时间（毫秒）
        /// </summary>
        public int ReceiveTimeout { get; set; } = 5000;
        
        /// <summary>
        /// 发送超时时间（毫秒）
        /// </summary>
        public int SendTimeout { get; set; } = 5000;
        
        /// <summary>
        /// 从站地址
        /// </summary>
        public byte SlaveAddress { get; set; } = 1;
        
        /// <summary>
        /// 是否保持连接
        /// </summary>
        public bool KeepAlive { get; set; } = true;
        
        /// <summary>
        /// 最大重连次数
        /// </summary>
        public int MaxReconnectAttempts { get; set; } = 3;
        
        /// <summary>
        /// 重连间隔时间（毫秒）
        /// </summary>
        public int ReconnectInterval { get; set; } = 3000;
        
        /// <summary>
        /// 字节序配置
        /// </summary>
        public Enums.ModbusByteOrder ByteOrder { get; set; } = Enums.ModbusByteOrder.ABCD;
    }
}