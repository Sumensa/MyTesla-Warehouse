using System;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using System.Text.Json;
using CommunicationLibrary.Enums;
using CommunicationLibrary.Results;
using CommunicationLibrary.Configuration;

namespace CommunicationLibrary.Protocols
{
    /// <summary>
    /// 全双工Socket通讯协议实现
    /// 替代旧的 DuplexSocketClient，提供统一的协议接口
    /// </summary>
    public class DuplexSocketProtocol : BaseCommunicationProtocol
    {
        #region 字段和属性

        private Socket _socket;
        private DuplexSocketConfig _config;
        private Task _receiveTask;
        private readonly SemaphoreSlim _sendLock = new SemaphoreSlim(1, 1);
        private readonly object _connectLock = new object();
        private bool _manualDisconnect = false;
        private int _currentReconnectAttempts = 0;

        /// <summary>
        /// 协议名称
        /// </summary>
        public override string ProtocolName => "DuplexSocket";

        /// <summary>
        /// 自动重连状态标志
        /// </summary>
        public bool IsReconnectState { get; private set; } = false;

        #endregion

        #region 构造函数

        /// <summary>
        /// 构造函数
        /// </summary>
        public DuplexSocketProtocol() : base()
        {
        }

        #endregion

        #region ICommunicationProtocol实现

        /// <summary>
        /// 初始化协议
        /// </summary>
        /// <param name="connectionConfig">连接配置JSON字符串</param>
        /// <returns>初始化结果</returns>
        public override async Task<bool> InitializeAsync(string connectionConfig)
        {
            ThrowIfDisposed();

            try
            {
                await _operationLock.WaitAsync(_cancellationTokenSource.Token);

                if (string.IsNullOrEmpty(connectionConfig))
                {
                    OnErrorOccurred("连接配置不能为空", null, "Initialize");
                    return false;
                }

                // 解析配置
                _config = JsonSerializer.Deserialize<DuplexSocketConfig>(connectionConfig);
                if (_config == null)
                {
                    OnErrorOccurred("连接配置解析失败", null, "Initialize");
                    return false;
                }

                // 验证配置
                if (!ValidateConfig(_config))
                {
                    return false;
                }

                // 设置基类的重连参数
                MaxReconnectAttempts = _config.MaxReconnectAttempts;
                ReconnectInterval = _config.ReconnectInterval;

                return true;
            }
            catch (Exception ex)
            {
                OnErrorOccurred("初始化DuplexSocket协议失败", ex, "Initialize");
                return false;
            }
            finally
            {
                _operationLock.Release();
            }
        }

        /// <summary>
        /// 连接设备
        /// </summary>
        /// <returns>连接结果</returns>
        public override async Task<bool> ConnectAsync()
        {
            ThrowIfDisposed();

            if (_config == null)
            {
                OnErrorOccurred("协议未初始化", null, "Connect_NotInitialized");
                return false;
            }

            try
            {
                await _operationLock.WaitAsync(_cancellationTokenSource.Token);

                _manualDisconnect = false;
                _currentReconnectAttempts = 0;

                OnConnectionStatusChanged(false, "正在连接...");
                
                // 先断开现有连接
                await InternalDisconnect();

                // 创建新的Socket连接
                lock (_connectLock)
                {
                    _socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
                    _socket.ReceiveTimeout = _config.ReceiveTimeout;
                    _socket.SendTimeout = _config.SendTimeout;
                }

                // 连接到服务器
                await _socket.ConnectAsync(_config.IpAddress, _config.Port);

                // 启动接收循环
                _receiveTask = Task.Run(() => ReceiveLoop(_cancellationTokenSource.Token));

                IsConnected = true;
                OnConnected();
                OnConnectionStatusChanged(true, "连接成功");

                return true;
            }
            catch (OperationCanceledException ex)
            {
                OnErrorOccurred("连接操作被取消", ex, "Connect_Cancelled");
                IsConnected = false;
                return false;
            }
            catch (SocketException ex)
            {
                string errorType = ClassifySocketError(ex);
                OnErrorOccurred($"网络连接异常: {ex.Message}", ex, $"Connect_{errorType}");
                IsConnected = false;
                
                // 如果启用自动重连且不是手动断开
                if (_config.AutoReconnect && !_manualDisconnect)
                {
                    _ = Task.Run(() => AutoReconnectLoop());
                }
                
                return false;
            }
            catch (Exception ex)
            {
                OnErrorOccurred($"DuplexSocket连接异常: {ex.Message}", ex, "Connect_UnknownError");
                IsConnected = false;
                return false;
            }
            finally
            {
                _operationLock.Release();
            }
        }

        /// <summary>
        /// 断开连接
        /// </summary>
        public override async Task DisconnectAsync()
        {
            _manualDisconnect = true;
            await InternalDisconnect();
        }

        /// <summary>
        /// 读取数据（对于全双工Socket，这个方法返回最近接收到的数据）
        /// </summary>
        /// <param name="address">地址（对于Socket通讯，这个参数可能不适用）</param>
        /// <param name="dataType">数据类型</param>
        /// <returns>读取结果</returns>
        public override async Task<ReadResult> ReadAsync(int address, DataType dataType)
        {
            ThrowIfDisposed();

            if (!IsConnected)
            {
                return ReadResult.Failure("设备未连接");
            }

            // 对于全双工Socket，读取操作通常通过DataReceived事件处理
            // 这里提供一个基本实现，实际使用中可能需要根据具体协议调整
            return ReadResult.Failure("全双工Socket协议请使用DataReceived事件接收数据");
        }

        /// <summary>
        /// 写入数据（发送数据）
        /// </summary>
        /// <param name="address">地址（对于Socket通讯，这个参数可能不适用）</param>
        /// <param name="value">数据值</param>
        /// <param name="dataType">数据类型</param>
        /// <returns>写入结果</returns>
        public override async Task<WriteResult> WriteAsync(int address, object value, DataType dataType)
        {
            ThrowIfDisposed();

            if (!IsConnected)
            {
                return WriteResult.Failure("设备未连接");
            }

            try
            {
                byte[] data = ConvertValueToBytes(value, dataType);
                await SendAsync(data);
                return WriteResult.Success();
            }
            catch (Exception ex)
            {
                OnErrorOccurred($"发送数据失败: {ex.Message}", ex, "Write");
                return WriteResult.Failure($"发送异常: {ex.Message}");
            }
        }

        #endregion

        #region 公共方法

        /// <summary>
        /// 发送数据
        /// </summary>
        /// <param name="data">要发送的数据</param>
        /// <returns>发送任务</returns>
        public async Task SendAsync(byte[] data)
        {
            ThrowIfDisposed();

            if (!IsConnected)
            {
                throw new InvalidOperationException("未连接到服务器");
            }

            if (data == null || data.Length == 0)
            {
                throw new ArgumentException("发送数据不能为空");
            }

            await _sendLock.WaitAsync(_cancellationTokenSource.Token);
            try
            {
                lock (_connectLock)
                {
                    if (!IsConnected)
                    {
                        throw new InvalidOperationException("连接已断开");
                    }
                }

                await _socket.SendAsync(new ArraySegment<byte>(data), SocketFlags.None);
                
                // 触发数据发送事件（如果需要的话）
                OnDataSent(data);
            }
            catch (Exception ex)
            {
                OnErrorOccurred($"发送数据失败: {ex.Message}", ex, "Send");
                
                if (_config.AutoReconnect && !_manualDisconnect)
                {
                    OnConnectionStatusChanged(false, "发送失败，准备重连");
                    _ = Task.Run(() => AutoReconnectLoop());
                }
                throw;
            }
            finally
            {
                _sendLock.Release();
            }
        }

        #endregion

        #region 私有方法

        /// <summary>
        /// 验证配置参数
        /// </summary>
        private bool ValidateConfig(DuplexSocketConfig config)
        {
            if (string.IsNullOrEmpty(config.IpAddress))
            {
                OnErrorOccurred("IP地址不能为空", null, "Initialize");
                return false;
            }

            if (config.Port <= 0 || config.Port > 65535)
            {
                OnErrorOccurred("端口号无效", null, "Initialize");
                return false;
            }

            if (config.ReceiveTimeout <= 0)
            {
                OnErrorOccurred("接收超时时间必须大于0", null, "Initialize");
                return false;
            }

            return true;
        }

        /// <summary>
        /// 内部断开连接方法
        /// </summary>
        private async Task InternalDisconnect()
        {
            try
            {
                // 取消接收任务
                if (_receiveTask != null && !_receiveTask.IsCompleted)
                {
                    try
                    {
                        await _receiveTask;
                    }
                    catch (OperationCanceledException)
                    {
                        // 预期的取消异常，忽略
                    }
                    catch (Exception ex)
                    {
                        OnErrorOccurred($"停止接收任务异常: {ex.Message}", ex, "Disconnect_ReceiveTask");
                    }
                }

                // 关闭Socket连接
                lock (_connectLock)
                {
                    if (_socket != null)
                    {
                        try
                        {
                            if (_socket.Connected)
                            {
                                _socket.Shutdown(SocketShutdown.Both);
                            }
                        }
                        catch (Exception ex)
                        {
                            OnErrorOccurred($"关闭Socket异常: {ex.Message}", ex, "Disconnect_Shutdown");
                        }
                        finally
                        {
                            _socket.Dispose();
                            _socket = null;
                        }
                    }
                }

                IsConnected = false;
                OnConnectionStatusChanged(false, "连接已断开");
            }
            catch (Exception ex)
            {
                OnErrorOccurred($"断开连接异常: {ex.Message}", ex, "Disconnect_Exception");
                IsConnected = false;
                OnConnectionStatusChanged(false, "断开连接时发生异常");
            }
        }

        /// <summary>
        /// 接收循环
        /// </summary>
        private async Task ReceiveLoop(CancellationToken token)
        {
            var buffer = new byte[ushort.MaxValue];
            
            while (!token.IsCancellationRequested && IsConnected)
            {
                try
                {
                    int len = await _socket.ReceiveAsync(new ArraySegment<byte>(buffer), SocketFlags.None);
                    
                    if (len > 0)
                    {
                        byte[] received = new byte[len];
                        Array.Copy(buffer, received, len);
                        
                        // 触发数据接收事件
                        OnDataReceived(0, received, received);
                    }
                    else
                    {
                        // 连接已关闭
                        OnConnectionStatusChanged(false, "远程主机关闭了连接");
                        
                        if (_config.AutoReconnect && !_manualDisconnect)
                        {
                            _ = Task.Run(() => AutoReconnectLoop());
                        }
                        break;
                    }
                }
                catch (OperationCanceledException)
                {
                    // 正常的取消操作
                    break;
                }
                catch (SocketException ex)
                {
                    string errorType = ClassifySocketError(ex);
                    OnErrorOccurred($"接收数据异常: {ex.Message}", ex, $"Receive_{errorType}");
                    
                    OnConnectionStatusChanged(false, "接收数据失败");
                    
                    if (_config.AutoReconnect && !_manualDisconnect)
                    {
                        _ = Task.Run(() => AutoReconnectLoop());
                    }
                    break;
                }
                catch (Exception ex)
                {
                    OnErrorOccurred($"接收循环异常: {ex.Message}", ex, "Receive_UnknownError");
                    break;
                }
            }
        }

        /// <summary>
        /// 自动重连循环
        /// </summary>
        private async Task AutoReconnectLoop()
        {
            IsReconnectState = true;
            OnConnectionStatusChanged(false, "开始自动重连");

            while (_config.AutoReconnect && !_manualDisconnect)
            {
                if (MaxReconnectAttempts > 0 && _currentReconnectAttempts >= MaxReconnectAttempts)
                {
                    OnErrorOccurred($"达到最大重连次数 ({MaxReconnectAttempts})，停止重连", null, "Reconnect_MaxAttemptsReached");
                    OnConnectionStatusChanged(false, "重连失败");
                    break;
                }

                _currentReconnectAttempts++;
                OnConnectionStatusChanged(false, $"重连尝试 {_currentReconnectAttempts}");

                await Task.Delay(ReconnectInterval, _cancellationTokenSource.Token);

                try
                {
                    bool connected = await ConnectAsync();
                    if (connected)
                    {
                        OnConnectionStatusChanged(true, "重连成功");
                        IsReconnectState = false;
                        break;
                    }
                }
                catch (Exception ex)
                {
                    OnErrorOccurred($"重连尝试 {_currentReconnectAttempts} 失败: {ex.Message}", ex, "Reconnect_Attempt");
                }
            }

            IsReconnectState = false;
        }

        /// <summary>
        /// 分类Socket错误
        /// </summary>
        private string ClassifySocketError(SocketException ex)
        {
            switch (ex.SocketErrorCode)
            {
                case SocketError.TimedOut:
                    return "Timeout";
                case SocketError.ConnectionRefused:
                    return "ConnectionRefused";
                case SocketError.NetworkUnreachable:
                    return "NetworkUnreachable";
                case SocketError.HostUnreachable:
                    return "HostUnreachable";
                case SocketError.ConnectionReset:
                    return "ConnectionReset";
                case SocketError.ConnectionAborted:
                    return "ConnectionAborted";
                default:
                    return "SocketError";
            }
        }

        /// <summary>
        /// 将值转换为字节数组
        /// </summary>
        private byte[] ConvertValueToBytes(object value, DataType dataType)
        {
            if (value == null)
                throw new ArgumentNullException(nameof(value));

            switch (dataType)
            {
                case DataType.Boolean:
                    bool boolValue = Convert.ToBoolean(value);
                    return new byte[] { (byte)(boolValue ? 1 : 0) };

                case DataType.Int16:
                    short shortValue = Convert.ToInt16(value);
                    return BitConverter.GetBytes(shortValue);

                case DataType.Int32:
                    int intValue = Convert.ToInt32(value);
                    return BitConverter.GetBytes(intValue);

                case DataType.Float:
                    float floatValue = Convert.ToSingle(value);
                    return BitConverter.GetBytes(floatValue);

                case DataType.Double:
                    double doubleValue = Convert.ToDouble(value);
                    return BitConverter.GetBytes(doubleValue);

                case DataType.String:
                    string stringValue = value.ToString();
                    return System.Text.Encoding.UTF8.GetBytes(stringValue);

                default:
                    if (value is byte[] byteArray)
                        return byteArray;
                    
                    throw new NotSupportedException($"不支持的数据类型: {dataType}");
            }
        }

        /// <summary>
        /// 触发数据发送事件
        /// </summary>
        private void OnDataSent(byte[] data)
        {
            // 可以添加数据发送事件，如果需要的话
            // DataSent?.Invoke(this, new DataSentEventArgs(data));
        }

        #endregion

        #region 资源管理

        /// <summary>
        /// 释放托管资源
        /// </summary>
        protected override void DisposeManagedResources()
        {
            try
            {
                // 停止自动重连
                _manualDisconnect = true;
                
                // 断开连接
                InternalDisconnect().Wait(TimeSpan.FromSeconds(5));
                
                // 释放发送锁
                _sendLock?.Dispose();
            }
            catch (Exception ex)
            {
                OnErrorOccurred($"释放DuplexSocket资源异常: {ex.Message}", ex, "Dispose");
            }
            finally
            {
                base.DisposeManagedResources();
            }
        }

        #endregion
    }
}