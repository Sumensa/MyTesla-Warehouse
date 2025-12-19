using System;
using System.Threading.Tasks;
using CommunicationLibrary.Enums;
using CommunicationLibrary.Results;
using CommunicationLibrary.Events;

namespace CommunicationLibrary.Interfaces
{
    /// <summary>
    /// 统一通信接口
    /// </summary>
    public interface ICommunicationProtocol : IDisposable
    {
        /// <summary>
        /// 协议名称
        /// </summary>
        string ProtocolName { get; }
        
        /// <summary>
        /// 是否已连接
        /// </summary>
        bool IsConnected { get; }
        
        /// <summary>
        /// 初始化协议
        /// </summary>
        /// <param name="connectionConfig">连接配置</param>
        /// <returns>初始化结果</returns>
        Task<bool> InitializeAsync(string connectionConfig);
        
        /// <summary>
        /// 连接设备
        /// </summary>
        /// <returns>连接结果</returns>
        Task<bool> ConnectAsync();
        
        /// <summary>
        /// 断开连接
        /// </summary>
        /// <returns>断开结果</returns>
        Task DisconnectAsync();
        
        /// <summary>
        /// 重新连接
        /// </summary>
        /// <returns>重连结果</returns>
        Task<bool> ReconnectAsync();
        
        /// <summary>
        /// 读取数据
        /// </summary>
        /// <param name="address">地址</param>
        /// <param name="dataType">数据类型</param>
        /// <returns>读取结果</returns>
        Task<ReadResult> ReadAsync(int address, DataType dataType);
        
        /// <summary>
        /// 写入数据
        /// </summary>
        /// <param name="address">地址</param>
        /// <param name="value">数据值</param>
        /// <param name="dataType">数据类型</param>
        /// <returns>写入结果</returns>
        Task<WriteResult> WriteAsync(int address, object value, DataType dataType);
        
        /// <summary>
        /// 数据接收事件
        /// </summary>
        event EventHandler<DataReceivedEventArgs> DataReceived;
        
        /// <summary>
        /// 连接状态变化事件
        /// </summary>
        event EventHandler<ConnectionStatusChangedEventArgs> ConnectionStatusChanged;
        
        /// <summary>
        /// 通信错误事件
        /// </summary>
        event EventHandler<CommunicationErrorEventArgs> ErrorOccurred;
    }
}