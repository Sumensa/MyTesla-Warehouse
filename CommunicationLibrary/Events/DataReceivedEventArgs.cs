using System;

namespace CommunicationLibrary.Events
{
    /// <summary>
    /// 数据接收事件参数
    /// </summary>
    public class DataReceivedEventArgs : EventArgs
    {
        /// <summary>
        /// 设备地址
        /// </summary>
        public int Address { get; set; } 
        
        /// <summary>
        /// 接收的数据值
        /// </summary>
        public object Value { get; set; }
        
        /// <summary>
        /// 接收时间戳
        /// </summary>
        public DateTime Timestamp { get; set; } = DateTime.Now;
        
        /// <summary>
        /// 原始数据
        /// </summary>
        public byte[] RawData { get; set; }
        
        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="address">设备地址</param>
        /// <param name="value">数据值</param>
        /// <param name="rawData">原始数据</param>
        public DataReceivedEventArgs(int address, object value, byte[] rawData = null)
        {
            Address = address;
            Value = value;
            RawData = rawData;
            Timestamp = DateTime.Now;
        }
    }
}