using System;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;

namespace CommunicationLibrary.Helper
{
    public enum DuplexClientStatus
    {
        Disconnected,
        Connecting,
        Connected,
        Reconnecting,
        Failed
    }

    /// <summary>
    /// 全双工Socket通讯单例客户端（带自动重连、最大重试次数、日志、异常事件、线程安全）
    /// 注意：此类已被标记为过时，建议迁移到新的统一通讯协议接口
    /// 迁移指南：使用 ICommunicationProtocol 接口的实现类，提供更好的抽象和扩展性
    /// 
    /// 迁移示例：
    /// 旧方式：var client = DuplexSocketClient.Instance;
    /// 新方式：var protocol = factory.CreateProtocol("DuplexSocket");
    ///        await protocol.InitializeAsync(JsonSerializer.Serialize(config));
    /// 
    /// 详细迁移指南请参考：CommunicationLibrary/LEGACY_MIGRATION_GUIDE.md
    /// </summary>
    [Obsolete("此类已过时，建议使用 ICommunicationProtocol 接口的实现。" +
              "新的协议接口提供统一的连接管理、错误处理和事件机制。" +
              "如需全双工通讯，请使用 DuplexSocketProtocol。详见 LEGACY_MIGRATION_GUIDE.md", false)]
    public class DuplexSocketClient
    {
        private static readonly object Padlock = new object();
        private static DuplexSocketClient _instance;
        private Socket _socket;
        private CancellationTokenSource _cts;
        private Task _receiveTask;
        private readonly SemaphoreSlim _sendLock = new SemaphoreSlim(1);
        private readonly object _connectLock = new object();
        private string _ip;
        private int _port;
        private bool _autoReconnect = true;
        private int _reconnectIntervalMs = 3000;
        private bool _manualDisconnect = false;
        private int _maxReconnectAttempts = 5;
        private int _currentReconnectAttempts = 0;

        /// <summary>
        /// 自动重连状态标志（外部可读，用于UI显示）
        /// </summary>
        public bool IsReconnectState = false;
        /// <summary>
        /// 单例实例
        /// </summary>
        public static DuplexSocketClient Instance
        {
            get
            {
                if (_instance == null)
                {
                    lock (Padlock)
                    {
                        if (_instance == null)
                        {
                            _instance = new DuplexSocketClient();
                        }
                    }
                }
                return _instance;
            }
        }

        private DuplexSocketClient() { }

        /// <summary>
        /// 是否已连接
        /// </summary>
        public bool Connected
        {
            get
            {
                lock (_connectLock)
                {
                    if (_socket == null) return false;
                    try
                    {
                        bool isAlive = !(_socket.Poll(1, SelectMode.SelectRead) && _socket.Available == 0);
                        return _socket.Connected && isAlive;
                    }
                    catch
                    {
                        return false;
                    }
                }
            }
        }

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


        /// <summary>
        /// 连接到服务器
        /// </summary>
        public async Task Connect(string ip, int port)
        {
            _ip = ip;
            _port = port;
            _manualDisconnect = false;
            _currentReconnectAttempts = 0;
            await InternalConnect();
        }

        private async Task InternalConnect()
        {
            ConnectionStatusChangedEvent?.Invoke(DuplexClientStatus.Connecting);
            Log($"[INFO] Connecting to {_ip}:{_port}");
            await Disconnect();
            try
            {
                lock (_connectLock)
                {
                    _socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
                }
                await _socket.ConnectAsync(_ip, _port);
                _cts = new CancellationTokenSource();
                _receiveTask = Task.Run(() => ReceiveLoop(_cts.Token));
                ConnectionStatusChangedEvent?.Invoke(DuplexClientStatus.Connected);
                Log($"[INFO] Connected to {_ip}:{_port}");
                _currentReconnectAttempts = 0;
            }
            catch (Exception ex)
            {
                Log($"[ERROR] Connect failed: {ex.Message}");
                ExceptionEvent?.Invoke(ex);
                ConnectionStatusChangedEvent?.Invoke(DuplexClientStatus.Failed);
                if (_autoReconnect && !_manualDisconnect)
                {
                    _ = Task.Run(() => ReconnectLoop());
                }
            }
        }

        /// <summary>
        /// 断开连接
        /// </summary>
        public async Task Disconnect()
        {
            _manualDisconnect = true;
            try
            {
                _cts?.Cancel();
                if (_receiveTask != null)
                {
                    await _receiveTask;
                }
            }
            catch (Exception ex)
            {
                Log($"[WARN] Exception on disconnect: {ex.Message}");
                ExceptionEvent?.Invoke(ex);
            }
            finally
            {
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
                            Log($"[WARN] Exception on shutdown: {ex.Message}");
                            ExceptionEvent?.Invoke(ex);
                        }
                        _socket.Dispose();
                        _socket = null;
                    }
                }
                _cts = null;
                _receiveTask = null;
                ConnectionStatusChangedEvent?.Invoke(DuplexClientStatus.Disconnected);
                Log($"[INFO] Disconnected");
            }
        }

        /// <summary>
        /// 发送数据
        /// </summary>
        public async Task Send(byte[] data)
        {
            if (!Connected) throw new InvalidOperationException("未连接到服务器");
            await _sendLock.WaitAsync();
            try
            {
                lock (_connectLock)
                {
                    if (!Connected) throw new InvalidOperationException("未连接到服务器");
                }
                await _socket.SendAsync(new ArraySegment<byte>(data), SocketFlags.None);
                Log($"[SEND] {BitConverter.ToString(data)}");
            }
            catch (Exception ex)
            {
                Log($"[ERROR] Send failed: {ex.Message}");
                ExceptionEvent?.Invoke(ex);
                if (_autoReconnect && !_manualDisconnect)
                {
                    ConnectionStatusChangedEvent?.Invoke(DuplexClientStatus.Failed);
                    _ = Task.Run(() => ReconnectLoop());
                }
                throw;
            }
            finally
            {
                _sendLock.Release();
            }
        }

        /// <summary>
        /// 接收循环（全双工）
        /// </summary>
        private async Task ReceiveLoop(CancellationToken token)
        {
            var buffer = new byte[ushort.MaxValue];
            while (!token.IsCancellationRequested && Connected)
            {
                try
                {
                    int len = await _socket.ReceiveAsync(new ArraySegment<byte>(buffer), SocketFlags.None);
                    if (len > 0)
                    {
                        byte[] received = new byte[len];
                        Array.Copy(buffer, received, len);
                        Log($"[RECV] {BitConverter.ToString(received)}");
                        var handler = ReceivedEvent;
                        handler?.Invoke(received);
                    }
                    else
                    {
                        // 连接已关闭
                        Log("[WARN] Connection closed by remote host");
                        ConnectionStatusChangedEvent?.Invoke(DuplexClientStatus.Disconnected);
                        if (_autoReconnect && !_manualDisconnect)
                        {
                            _ = Task.Run(() => ReconnectLoop());
                        }
                        break;
                    }
                }
                catch (OperationCanceledException)
                {
                    break;
                }
                catch (Exception ex)
                {
                    Log($"[ERROR] Receive failed: {ex.Message}");
                    ExceptionEvent?.Invoke(ex);
                    ConnectionStatusChangedEvent?.Invoke(DuplexClientStatus.Failed);
                    if (_autoReconnect && !_manualDisconnect)
                    {
                        _ = Task.Run(() => ReconnectLoop());
                    }
                    break;
                }
            }
        }

        /// <summary>
        /// 自动重连循环
        /// </summary>
        private async Task ReconnectLoop()
        {
            IsReconnectState = true;
            ConnectionStatusChangedEvent?.Invoke(DuplexClientStatus.Reconnecting);
            Log($"[INFO] Start reconnect loop, max attempts: {(_maxReconnectAttempts <= 0 ? "无限" : _maxReconnectAttempts.ToString())}");
            while (_autoReconnect && !_manualDisconnect)
            {
                if (_maxReconnectAttempts > 0 && _currentReconnectAttempts >= _maxReconnectAttempts)
                {
                    Log($"[ERROR] 达到最大重连次数，停止重连");
                    ConnectionStatusChangedEvent?.Invoke(DuplexClientStatus.Failed);
                    break;
                }
                _currentReconnectAttempts++;
                Log($"[INFO] Reconnect attempt {_currentReconnectAttempts}");
                await Task.Delay(_reconnectIntervalMs);
                try
                {
                    await InternalConnect();
                    if (Connected)
                    {
                        Log("[INFO] Reconnect success");
                        IsReconnectState = false;
                        break;
                    }
                }
                catch (Exception ex)
                {
                    Log($"[ERROR] Reconnect failed: {ex.Message}");
                    ExceptionEvent?.Invoke(ex);
                }
            }
        }

        private void Log(string msg)
        {
            Console.WriteLine($"[{DateTime.Now:HH:mm:ss.fff}] {msg}");
        }
    }
} 