using Common.UtilitiesLibrary.Const;
using Common.UtilitiesLibrary.Extension;
using Common.UtilitiesLibrary.Model;
using CommunityToolkit.Mvvm.Messaging;
using System;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using ProtocolType = System.Net.Sockets.ProtocolType;

namespace CommunicationLibrary.Helper
{
    /// <summary>
    /// ModbusTCP客户端通讯类
    /// 注意：此类已被标记为过时，建议迁移到新的 CommunicationLibrary.Protocols.ModbusTcpProtocol
    /// 迁移指南：使用 ICommunicationProtocolFactory.CreateProtocol("ModbusTCP") 创建新的协议实例
    /// 
    /// 迁移示例：
    /// 旧方式：var client = new ClientModbusTCP(1, 5000);
    /// 新方式：var protocol = factory.CreateProtocol("ModbusTCP");
    ///        await protocol.InitializeAsync(JsonSerializer.Serialize(config));
    /// 
    /// 详细迁移指南请参考：CommunicationLibrary/LEGACY_MIGRATION_GUIDE.md
    /// </summary>
    [Obsolete("此类已过时，请使用 CommunicationLibrary.Protocols.ModbusTcpProtocol 和 ICommunicationProtocol 接口。" +
              "迁移方法：通过 ICommunicationProtocolFactory.CreateProtocol(\"ModbusTCP\") 创建新实例。" +
              "新API提供更好的错误处理、配置管理和扩展性。详见 LEGACY_MIGRATION_GUIDE.md", false)]
    public class ClientModbusTCP : IDisposable
    {
        #region 构造函数

        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="slaveAddress">从站地址，默认为1</param>
        /// <param name="receiveTimeout">接收超时时间（毫秒），默认为5000</param>
        public ClientModbusTCP(byte slaveAddress = 1, int receiveTimeout = 5000)
        {
            SlaveAddress = slaveAddress;
            ReceiveTimeout = receiveTimeout;
        }

        #endregion

        #region 属性字段

        /// <summary>
        /// 套接字
        /// </summary>
        private Socket _socket;

        /// <summary>
        /// 报文发送信号量
        /// </summary>
        private readonly SemaphoreSlim _sendLock = new SemaphoreSlim(1);

        /// <summary>
        /// 接收数据的任务完成源
        /// </summary>
        private TaskCompletionSource<byte[]> _receiveTcs;

        /// <summary>
        /// 释放标志
        /// </summary>
        private bool _disposed = false;

        /// <summary>
        /// 从站地址
        /// </summary>
        public byte SlaveAddress { get; set; }

        /// <summary>
        /// 接收超时时间（毫秒）
        /// </summary>
        public int ReceiveTimeout { get; set; }

        /// <summary>
        /// 套接字状态改变处理
        /// </summary>
        public delegate void SocketStatusChangedHandler(SocketStatus status);

        /// <summary>
        /// 套接字状态改变事件
        /// </summary>
        public event SocketStatusChangedHandler SocketStatusChangedEvent;

        /// <summary>
        /// 套接字接收到数据处理
        /// </summary>
        public delegate void ReceivedHandler(MessageTransmit transmit);

        /// <summary>
        /// 套接字接收到数据事件
        /// </summary>
        public event ReceivedHandler ReceivedEvent;

        /// <summary>
        /// 报文发送成功处理
        /// </summary>
        public delegate void SentHandler(MessageTransmit transmit);

        /// <summary>
        /// 报文发送成功事件
        /// </summary>
        public event SentHandler SentEvent;

        /// <summary>
        /// 判断套接字是否已连接
        /// </summary>
        public bool Connected
        {
            get
            {
                if (_socket == null || _disposed)
                {
                    return false;
                }

                try
                {
                    // 使用Poll进行连接状态检测
                    bool isAlive = !(_socket.Poll(1, SelectMode.SelectRead) && _socket.Available == 0);
                    return _socket.Connected && isAlive;
                }
                catch
                {
                    return false;
                }
            }
        }

        #endregion

        #region 业务方法

        /// <summary>
        /// 套接字连接
        /// </summary>
        /// <param name="connection">网络连接参数</param>
        public async Task Connect(Connection connection)
        {
            if (_disposed)
                throw new ObjectDisposedException(nameof(ClientModbusTCP));

            try
            {
                // 当套接字不为空，则需要先将其回收
                await Disconnect();
                // 初始化套接字：1、支持IPV4 2、支持可靠的、双向的、基于连接的字节流，不重复数据，也不保留边界 3、TCP传输控制协议
                _socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
                _socket.ReceiveTimeout = ReceiveTimeout;
                Task connectAsync = _socket.ConnectAsync(connection.Ip, connection.Port);
                SocketStatusChangedEvent?.Invoke(SocketStatus.Connecting);
                await connectAsync;
            }
            catch (Exception e)
            {
                WeakReferenceMessenger.Default.Send(
                    new ErrorNotificationMessage($"客户端连接异常\n{e.Message}"));
            }
            finally
            {
                bool isConnected = _socket != null && _socket.Connected && Connected;
                SocketStatusChangedEvent?.Invoke(isConnected ? SocketStatus.Connected : SocketStatus.Normal);
            }
        }
        #region 屏蔽旧方法

        /*
         
        /// <summary>
        /// 断开连接
        /// </summary>
        public async Task Disconnect()
        {
            try
            {
                if (_socket == null)
                {
                    return;
                }

                await _socket.DisconnectAsync();
                _socket.Shutdown(SocketShutdown.Both);
                _socket.Dispose();
                _socket = null;
            }
            catch (Exception e)
            {
                // 新方式（MVVM Toolkit消息通知）：
                WeakReferenceMessenger.Default.Send(
                    new ErrorNotificationMessage($"客户端连接异常\n{e.Message}"));
            }
            finally
            {
                bool isConnected = _socket != null && _socket.Connected && Connected;
                if (SocketStatusChangedEvent != null)
                {
                    SocketStatusChangedEvent(isConnected ? SocketStatus.Connected : SocketStatus.Normal);
                }
            }
        }



        /// <summary>
/// 断开连接
/// </summary>
public async Task Disconnect()
{
    try
    {
        if (_socket == null)
        {
            return;
        }

        // 创建 SocketAsyncEventArgs 并设置重用标志
        var eventArgs = new SocketAsyncEventArgs
        {
            DisconnectReuseSocket = false // 不重用套接字
        };
        
        // 注册完成回调（虽然异步方法可忽略回调，但需确保事件处理）
        eventArgs.Completed += (sender, e) => 
        {
            if (e.SocketError != SocketError.Success)
            {
                throw new SocketException((int)e.SocketError);
            }
        };
        
        // 调用带 SocketAsyncEventArgs 的重载
        await _socket.DisconnectAsync(eventArgs);
        _socket.Shutdown(SocketShutdown.Both);
    }
    catch (Exception e)
    {
        WeakReferenceMessenger.Default.Send(
            new ErrorNotificationMessage($"客户端连接异常\n{e.Message}"));
    }
    finally
    {
        _socket.Dispose();
        _socket = null;
        bool isConnected = _socket != null && _socket.Connected && Connected;
        if (SocketStatusChangedEvent != null)
        {
            SocketStatusChangedEvent(isConnected ? SocketStatus.Connected : SocketStatus.Normal);
        }
    }
}
         */
        #endregion


        /// <summary>
        /// 断开连接
        /// </summary>
        public async Task Disconnect()
        {
            try
            {
                if (_socket != null)
                {
                    await Task.Run(() =>
                    {
                        if (_socket.Connected)
                        {
                            _socket.Disconnect(false);
                            _socket.Shutdown(SocketShutdown.Both);
                        }
                    });
                }
            }
            catch (SocketException)
            {
                // 记录日志或忽略断开连接时的异常
            }
            finally
            {
                _socket?.Dispose();
                _socket = null;
                SocketStatusChangedEvent?.Invoke(SocketStatus.Normal);
            }
        }



        /// <summary>
        /// 发送数据
        /// </summary>
        /// <param name="transmit">报文传输</param>
        public async Task<byte[]> Send(MessageTransmit transmit)
        {
            if (_disposed)
                throw new ObjectDisposedException(nameof(ClientModbusTCP));

            try
            {
                if (!Connected)
                {
                    return null;
                }

                // 使用信号量限制一次只能发送一条
                await _sendLock.WaitAsync();
                
                // 初始化任务完成源
                _receiveTcs = new TaskCompletionSource<byte[]>();
                
                SentEvent?.Invoke(transmit);
                await _socket.SendAsync(new ArraySegment<byte>(transmit.Data), SocketFlags.None);
                await Receive(transmit);
                
                // 等待接收数据或超时
                using (var cts = new CancellationTokenSource(ReceiveTimeout))
                {
                    var completedTask = await Task.WhenAny(_receiveTcs.Task, Task.Delay(ReceiveTimeout, cts.Token));
                    
                    if (completedTask == _receiveTcs.Task)
                    {
                        // 成功接收到数据
                        return await _receiveTcs.Task;
                    }
                    else
                    {
                        // 超时
                        cts.Cancel();
                        throw new TimeoutException("等待设备响应超时");
                    }
                }
            }
            catch (Exception e)
            {
                WeakReferenceMessenger.Default.Send(
                    new ErrorNotificationMessage($"客户端发送数据异常\n{e.Message}"));
                throw; // 重新抛出异常，让调用方知道发生了错误
            }
            finally
            {
                _sendLock.Release();
                bool isConnected = _socket != null && _socket.Connected && Connected;
                SocketStatusChangedEvent?.Invoke(isConnected ? SocketStatus.Connected : SocketStatus.Normal);
            }
        }

        /// <summary>
        /// 读取保持寄存器
        /// </summary>
        /// <param name="startAddress">起始地址</param>
        /// <param name="quantity">读取数量</param>
        /// <returns>读取的数据</returns>
        public async Task<byte[]> ReadHoldingRegisters(ushort startAddress, ushort quantity)
        {
            if (_disposed)
                throw new ObjectDisposedException(nameof(ClientModbusTCP));

            var requestFrame = RequestFrameBuilder.BuildRequestFrame(
                Common.UtilitiesLibrary.Const.ProtocolType.Tcp,
                FunctionType.ReadHoldingRegisters,
                SlaveAddress,
                startAddress,
                quantity);

            var transmit = new MessageTransmit(
                Common.UtilitiesLibrary.Const.ProtocolType.Tcp,
                FunctionType.ReadHoldingRegisters,
                TransmitWay.Request,
                startAddress,
                requestFrame);

            return await Send(transmit);
        }

        /// <summary>
        /// 读取输入寄存器
        /// </summary>
        /// <param name="startAddress">起始地址</param>
        /// <param name="quantity">读取数量</param>
        /// <returns>读取的数据</returns>
        public async Task<byte[]> ReadInputRegisters(ushort startAddress, ushort quantity)
        {
            if (_disposed)
                throw new ObjectDisposedException(nameof(ClientModbusTCP));

            var requestFrame = RequestFrameBuilder.BuildRequestFrame(
                Common.UtilitiesLibrary.Const.ProtocolType.Tcp,
                FunctionType.ReadInputRegisters,
                SlaveAddress,
                startAddress,
                quantity);

            var transmit = new MessageTransmit(
                Common.UtilitiesLibrary.Const.ProtocolType.Tcp,
                FunctionType.ReadInputRegisters,
                TransmitWay.Request,
                startAddress,
                requestFrame);

            return await Send(transmit);
        }

        /// <summary>
        /// 读取线圈
        /// </summary>
        /// <param name="startAddress">起始地址</param>
        /// <param name="quantity">读取数量</param>
        /// <returns>读取的数据</returns>
        public async Task<byte[]> ReadCoils(ushort startAddress, ushort quantity)
        {
            if (_disposed)
                throw new ObjectDisposedException(nameof(ClientModbusTCP));

            var requestFrame = RequestFrameBuilder.BuildRequestFrame(
                Common.UtilitiesLibrary.Const.ProtocolType.Tcp,
                FunctionType.ReadCoils,
                SlaveAddress,
                startAddress,
                quantity);

            var transmit = new MessageTransmit(
                Common.UtilitiesLibrary.Const.ProtocolType.Tcp,
                FunctionType.ReadCoils,
                TransmitWay.Request,
                startAddress,
                requestFrame);

            return await Send(transmit);
        }

        /// <summary>
        /// 写入单个寄存器
        /// </summary>
        /// <param name="address">寄存器地址</param>
        /// <param name="value">写入值</param>
        public async Task WriteSingleRegister(ushort address, ushort value)
        {
            if (_disposed)
                throw new ObjectDisposedException(nameof(ClientModbusTCP));

            var requestFrame = RequestFrameBuilder.BuildRequestFrame(
                Common.UtilitiesLibrary.Const.ProtocolType.Tcp,
                FunctionType.WriteSingleRegister,
                SlaveAddress,
                address,
                value);

            var transmit = new MessageTransmit(
                Common.UtilitiesLibrary.Const.ProtocolType.Tcp,
                FunctionType.WriteSingleRegister,
                TransmitWay.Request,
                address,
                requestFrame);

            await Send(transmit);
        }

        /// <summary>
        /// 写入单个寄存器
        /// </summary>
        /// <param name="address">寄存器地址</param>
        /// <param name="value">写入值</param>
        public async Task WriteSingleCoil(ushort address, bool value)
        {
            if (_disposed)
                throw new ObjectDisposedException(nameof(ClientModbusTCP));
            ushort value1 = value? (ushort)0x01 : (ushort)0x0000;
            var requestFrame = RequestFrameBuilder.BuildRequestFrame(
                Common.UtilitiesLibrary.Const.ProtocolType.Tcp,
                FunctionType.WriteSingleCoil,
                SlaveAddress,
                address,
                value1);

            var transmit = new MessageTransmit(
                Common.UtilitiesLibrary.Const.ProtocolType.Tcp,
                FunctionType.WriteSingleCoil,
                TransmitWay.Request,
                address,
                requestFrame);

            await Send(transmit);
        }

        /// <summary>
        /// 接收数据
        /// </summary>
        /// <param name="transmit">报文传输</param>
        private async Task Receive(MessageTransmit transmit)
        {
            // 创建取消令牌源用于超时控制
            using (var cts = new CancellationTokenSource(ReceiveTimeout))
            {
                try
                {
                    if (_socket == null || !Connected)
                    {
                        _receiveTcs?.TrySetResult(null);
                        return;
                    }

                    byte[] buffer = new byte[ushort.MaxValue];
                    int seek = 0;
                    
                    // 使用带有超时的接收操作
                    var receiveTask = _socket.ReceiveAsync(new ArraySegment<byte>(buffer), SocketFlags.None);
                    var completedTask = await Task.WhenAny(receiveTask, Task.Delay(ReceiveTimeout, cts.Token));
                    
                    if (completedTask == receiveTask)
                    {
                        // 成功接收到数据
                        seek = await receiveTask;
                    }
                    else
                    {
                        // 超时
                        cts.Cancel();
                        throw new TimeoutException("等待设备响应超时");
                    }
                    
                    if (seek == 0)
                    {
                        _receiveTcs?.TrySetResult(null);
                        return;
                    }

                    byte[] received = new byte[seek];
                    Array.Copy(buffer, received, seek);
                    MessageTransmit message = new MessageTransmit(transmit.Protocol, transmit.Function, TransmitWay.Receive, transmit.Address, received);
                    ReceivedEvent?.Invoke(message);
                    
                    // 将接收到的数据传递给Send方法
                    _receiveTcs?.TrySetResult(received);
                }
                catch (OperationCanceledException) when (cts.Token.IsCancellationRequested)
                {
                    // 超时异常处理
                    WeakReferenceMessenger.Default.Send(
                        new ErrorNotificationMessage("等待回复超时\n请检查协议或寄存器配置"));
                    _receiveTcs?.TrySetException(new TimeoutException("等待回复超时"));
                }
                catch (SocketException e) when (e.SocketErrorCode == SocketError.TimedOut)
                {
                    // Socket超时异常处理
                    WeakReferenceMessenger.Default.Send(
                        new ErrorNotificationMessage("等待回复超时\n请检查协议或寄存器配置"));
                    _receiveTcs?.TrySetException(new TimeoutException("等待回复超时"));
                }
                catch (SocketException e)
                {
                    // 其他Socket异常处理
                    string errorMsg = e.Message;
                    WeakReferenceMessenger.Default.Send(
                        new ErrorNotificationMessage(errorMsg));
                    _receiveTcs?.TrySetException(e);
                }
                catch (Exception e)
                {
                    // 其他异常处理
                    WeakReferenceMessenger.Default.Send(
                        new ErrorNotificationMessage(e.Message + "\n请检查各项配置是否正确。"));
                    _receiveTcs?.TrySetException(e);
                }
                finally
                {
                    bool isConnected = _socket != null && _socket.Connected && Connected;
                    SocketStatusChangedEvent?.Invoke(isConnected ? SocketStatus.Connected : SocketStatus.Normal);
                }
            }
        }

        #endregion

        #region IDisposable实现

        /// <summary>
        /// 释放资源
        /// </summary>
        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        /// <summary>
        /// 释放资源
        /// </summary>
        /// <param name="disposing">是否释放托管资源</param>
        protected virtual void Dispose(bool disposing)
        {
            if (!_disposed)
            {
                if (disposing)
                {
                    // 释放托管资源
                    _sendLock?.Dispose();
                    _socket?.Dispose();
                }

                _disposed = true;
            }
        }

        /// <summary>
        /// 析构函数
        /// </summary>
        ~ClientModbusTCP()
        {
            Dispose(false);
        }

        #endregion
    }
}