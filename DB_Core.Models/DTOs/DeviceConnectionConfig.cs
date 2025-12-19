using System.Collections.Generic;

namespace DB_Core.Models.DTOs
{
    /// <summary>
    /// 设备连接配置
    /// </summary>
    public class DeviceConnectionConfig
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
}