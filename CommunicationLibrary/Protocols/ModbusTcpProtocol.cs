using Common.UtilitiesLibrary.Const;
using Common.UtilitiesLibrary.Extension;
using Common.UtilitiesLibrary.Model;

using CommunicationLibrary.Configuration;
using CommunicationLibrary.Enums;
using CommunicationLibrary.Helper;
using CommunicationLibrary.Model;
using CommunicationLibrary.Results;
using CommunicationLibrary.Utils;

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace CommunicationLibrary.Protocols
{
    /// <summary>
    /// ModbusTCP协议实现，支持依赖注入方式获取服务
    /// </summary>
    public class ModbusTcpProtocol : BaseCommunicationProtocol
    {
        #region 字段和属性

        private ClientModbusTCP _client;
        private ModbusTcpConfig _config;
        private readonly SemaphoreSlim _protocolLock = new SemaphoreSlim(1, 1);
        private bool _protocolDisposed = false;

        /// <summary>
        /// 协议名称
        /// </summary>
        public override string ProtocolName => "ModbusTCP";
        #endregion

        #region 构造函数

        /// <summary>
        /// 默认构造函数
        /// </summary>
        public ModbusTcpProtocol() : base()
        {
        }

        /// <summary>
        /// 支持依赖注入的构造函数
        /// </summary>
        /// <param name="client">可选的ClientModbusTCP实例（用于依赖注入）</param>
        public ModbusTcpProtocol(ClientModbusTCP client = null) : base()
        {
            _client = client;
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
                await _protocolLock.WaitAsync(_cancellationTokenSource.Token);

                if (string.IsNullOrEmpty(connectionConfig))
                {
                    OnErrorOccurred("连接配置不能为空", null, "Initialize");
                    return false;
                }

                // 解析配置
                _config = JsonSerializer.Deserialize<ModbusTcpConfig>(connectionConfig);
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

                // 初始化ClientModbusTCP（使用组合模式）
                // 只有在_client尚未通过构造函数注入时才创建新实例
                if (_client == null)
                {
                    _client = new ClientModbusTCP(_config.SlaveAddress, _config.ReceiveTimeout);
                }

                // 注册事件处理（保持现有的半双工通讯机制）
                _client.SocketStatusChangedEvent += OnSocketStatusChanged;
                _client.ReceivedEvent += OnMessageReceived;
                _client.SentEvent += OnMessageSent;

                return true;
            }
            catch (Exception ex)
            {
                OnErrorOccurred("初始化ModbusTCP协议失败", ex, "Initialize");
                return false;
            }
            finally
            {
                _protocolLock.Release();
            }
        }

        /// <summary>
        /// 连接设备
        /// </summary>
        /// <returns>连接结果</returns>
        public override async Task<bool> ConnectAsync()
        {
            System.Diagnostics.Debug.WriteLine("ModbusTcpProtocol.ConnectAsync 开始连接设备");
            
            ThrowIfDisposed();

            if (_client == null || _config == null)
            {
                System.Diagnostics.Debug.WriteLine("协议未初始化");
                OnErrorOccurred("协议未初始化", null, "Connect_NotInitialized");
                return false;
            }

            try
            {
                await _protocolLock.WaitAsync(_cancellationTokenSource.Token);
                
                System.Diagnostics.Debug.WriteLine($"连接配置 - IP: {_config.IpAddress}, 端口: {_config.Port}");

                // 测试网络连接
                var networkTest = await NetworkHelper.TestTcpConnectionAsync(_config.IpAddress, _config.Port, _config.ConnectTimeout);
                if (!networkTest)
                {
                    System.Diagnostics.Debug.WriteLine("网络连接测试失败");
                    OnErrorOccurred("网络连接测试失败", null, "Connect_NetworkTestFailed");
                    return false;
                }

                var connection = new Connection(_config.IpAddress, (ushort)_config.Port);
                // 使用超时控制连接操作
                using (var connectCts = new CancellationTokenSource(_config.ConnectTimeout))
                {
                    using (var combinedCts = CancellationTokenSource.CreateLinkedTokenSource(
                    connectCts.Token, _cancellationTokenSource.Token))
                    {


                        var connectTask = _client.Connect(connection);
                        var timeoutTask = Task.Delay(_config.ConnectTimeout, connectCts.Token);

                        var completedTask = await Task.WhenAny(connectTask, timeoutTask);

                        if (completedTask == timeoutTask)
                        {
                            System.Diagnostics.Debug.WriteLine($"连接超时 ({_config.ConnectTimeout}ms)");
                            OnErrorOccurred($"连接超时 ({_config.ConnectTimeout}ms)", null, "Connect_Timeout");
                            return false;
                        }

                        await connectTask; // 确保连接任务完成

                        // 检查连接状态（使用ClientModbusTCP的Connected属性）
                        bool connected = _client.Connected;
                        IsConnected = connected;

                        if (connected)
                        {
                            System.Diagnostics.Debug.WriteLine("ModbusTCP连接成功");
                            // 连接成功后设置事件订阅
                            OnConnected();
                            OnConnectionStatusChanged(true, "ModbusTCP连接成功");
                        }
                        else
                        {
                            System.Diagnostics.Debug.WriteLine("ModbusTCP连接失败，连接状态为false");
                            OnErrorOccurred("ModbusTCP连接失败，连接状态为false", null, "Connect_Failed");
                        }

                        return connected;
                    }
                }
            }
            catch (OperationCanceledException ex) when (ex.CancellationToken == _cancellationTokenSource?.Token)
            {
                System.Diagnostics.Debug.WriteLine("连接操作被取消（协议关闭）");
                OnErrorOccurred("连接操作被取消（协议关闭）", ex, "Connect_Cancelled_Protocol");
                IsConnected = false;
                return false;
            }
            catch (OperationCanceledException ex)
            {
                System.Diagnostics.Debug.WriteLine("连接操作被取消（超时）");
                OnErrorOccurred("连接操作被取消（超时）", ex, "Connect_Cancelled_Timeout");
                IsConnected = false;
                return false;
            }
            catch (System.Net.Sockets.SocketException ex)
            {
                string errorType = ClassifySocketError(ex);
                System.Diagnostics.Debug.WriteLine($"网络连接异常: {ex.Message}, 错误代码: {ex.ErrorCode}");
                OnErrorOccurred($"网络连接异常: {ex.Message}", ex, $"Connect_{errorType}");
                IsConnected = false;
                return false;
            }
            catch (ArgumentException ex)
            {
                System.Diagnostics.Debug.WriteLine($"连接参数无效: {ex.Message}");
                OnErrorOccurred($"连接参数无效: {ex.Message}", ex, "Connect_InvalidArgument");
                IsConnected = false;
                return false;
            }
            catch (ObjectDisposedException ex)
            {
                System.Diagnostics.Debug.WriteLine("连接对象已释放");
                OnErrorOccurred("连接对象已释放", ex, "Connect_ObjectDisposed");
                IsConnected = false;
                return false;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"ModbusTCP连接异常: {ex.Message}");
                OnErrorOccurred($"ModbusTCP连接异常: {ex.Message}", ex, "Connect_UnknownError");
                IsConnected = false;
                return false;
            }
            finally
            {
                _protocolLock.Release();
            }
        }

        /// <summary>
        /// 断开连接
        /// </summary>
        public override async Task DisconnectAsync()
        {
            if (_client == null)
            {
                IsConnected = false;
                OnConnectionStatusChanged(false, "客户端未初始化");
                return;
            }

            try
            {
                await _protocolLock.WaitAsync(_cancellationTokenSource.Token);

                // 调用基类的断开连接前处理
                OnDisconnecting();

                // 安全地取消事件注册
                UnsubscribeClientEvents();

                // 断开连接
                try
                {
                    await _client.Disconnect();
                }
                catch (ObjectDisposedException ex)
                {
                    OnErrorOccurred("断开连接时对象已释放", ex, "Disconnect_ObjectDisposed");
                }
                catch (System.Net.Sockets.SocketException ex)
                {
                    string errorType = ClassifySocketError(ex);
                    OnErrorOccurred($"断开连接网络异常: {ex.Message}", ex, $"Disconnect_{errorType}");
                }
                catch (Exception ex)
                {
                    OnErrorOccurred($"断开连接异常: {ex.Message}", ex, "Disconnect_UnknownError");
                }

                IsConnected = false;
                OnConnectionStatusChanged(false, "ModbusTCP连接已断开");
            }
            catch (OperationCanceledException ex)
            {
                OnErrorOccurred("断开连接操作被取消", ex, "Disconnect_Cancelled");
                IsConnected = false;
                OnConnectionStatusChanged(false, "断开连接操作被取消");
            }
            catch (Exception ex)
            {
                OnErrorOccurred("ModbusTCP断开连接异常", ex, "Disconnect_Exception");
                IsConnected = false;
                OnConnectionStatusChanged(false, "断开连接时发生异常");
            }
            finally
            {
                _protocolLock.Release();
            }
        }

        /// <summary>
        /// 读取数据
        /// </summary>
        /// <param name="address">地址</param>
        /// <param name="dataType">数据类型</param>
        /// <returns>读取结果</returns>
        public override async Task<ReadResult> ReadAsync(int address, DataType dataType)
        {
            System.Diagnostics.Debug.WriteLine($"ModbusTcpProtocol.ReadAsync 开始读取地址 {address}, 数据类型 {dataType}");
            
            ThrowIfDisposed();

            if (_client == null || _config == null)
            {
                System.Diagnostics.Debug.WriteLine("协议未初始化");
                return ReadResult.Failure("协议未初始化");
            }

            if (!IsConnected)
            {
                System.Diagnostics.Debug.WriteLine("设备未连接");
                return ReadResult.Failure("设备未连接");
            }

            try
            {
                await _protocolLock.WaitAsync(_cancellationTokenSource.Token);

                ushort registerAddress = (ushort)address;
                ushort registerCount = GetRegisterCount(dataType);
                
                System.Diagnostics.Debug.WriteLine($"准备读取寄存器地址 {registerAddress}, 数量 {registerCount}");

                byte[] responseData = null;

                // 根据数据类型选择合适的读取方法
                if (dataType == DataType.Boolean)
                {
                    System.Diagnostics.Debug.WriteLine("读取线圈数据");
                    // 布尔值使用读线圈功能
                    responseData = await _client.ReadCoils(registerAddress, 1);
                }
                else
                {
                    System.Diagnostics.Debug.WriteLine("读取保持寄存器数据");
                    // 其他数据类型使用读保持寄存器功能
                    responseData = await _client.ReadHoldingRegisters(registerAddress, registerCount);
                }

                if (responseData == null || responseData.Length == 0)
                {
                    System.Diagnostics.Debug.WriteLine("读取超时或无响应");
                    return ReadResult.Failure("读取超时或无响应");
                }

                System.Diagnostics.Debug.WriteLine($"收到响应数据，长度: {responseData.Length}");
                System.Diagnostics.Debug.WriteLine($"收到响应数据: {BitConverter.ToString(responseData)}");
                
                // 解析响应数据
                var receivedMessage = new ReceivedMessage(responseData, Common.UtilitiesLibrary.Const.ProtocolType.Tcp);
                // 检查是否有数据返回
                if (receivedMessage.Message == null)
                {
                    System.Diagnostics.Debug.WriteLine("响应数据解析失败");
                    return ReadResult.Failure("响应数据解析失败");
                }
                // 校验响应
                if (receivedMessage.Message.Length < 9 || receivedMessage.Message.Length == 0)
                {
                    System.Diagnostics.Debug.WriteLine("响应帧过短，数据无效");
                    return ReadResult.Failure("响应帧过短，数据无效");
                }
                int byteCount = receivedMessage.Message[8];
                if (receivedMessage.Message.Length < 9 + byteCount)
                {
                    System.Diagnostics.Debug.WriteLine("响应数据区长度不足");
                    return ReadResult.Failure("响应数据区长度不足");
                }
                object value = null;
                for (int i = 0; i < receivedMessage.Message[receivedMessage.Message.Length -1]; i++)
                {
                    int bytePos = 9 + (i / 8);
                    int bitPos = i % 8;
                    bool on = (receivedMessage.Message[bytePos] & (1 << bitPos)) != 0;
                    System.Diagnostics.Debug.WriteLine(on);
                    value = on;
                }
                // 转换数据类型
                value = ConvertRegisterDataToValue(receivedMessage.Message, dataType);
                //if (value == null)
                //{
                //    System.Diagnostics.Debug.WriteLine("数据转换失败");
                //    return ReadResult.Failure("数据转换失败");
                //}
                System.Diagnostics.Debug.WriteLine($"数据转换成功，值: {value}");
                OnDataReceived(address, value, responseData);
                return ReadResult.Success(value);
            }
            catch (System.Net.Sockets.SocketException socketEx)
            {
                System.Diagnostics.Debug.WriteLine($"Socket异常: {socketEx.Message}, 错误代码: {socketEx.ErrorCode}, HResult: {socketEx.HResult}");
                OnErrorOccurred($"网络通信异常: {socketEx.Message}", socketEx, "Read_SocketException");
                return ReadResult.Failure($"网络通信异常: {socketEx.Message}");
            }
            catch (TimeoutException timeoutEx)
            {
                System.Diagnostics.Debug.WriteLine($"读取超时: {timeoutEx.Message}");
                OnErrorOccurred($"读取超时: {timeoutEx.Message}", timeoutEx, "Read_Timeout");
                return ReadResult.Failure($"读取超时: {timeoutEx.Message}");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"读取数据失败: {ex.Message}");
                OnErrorOccurred($"读取数据失败: {address}", ex, "Read");
                return ReadResult.Failure($"读取异常: {ex.Message}");
            }
            finally
            {
                _protocolLock.Release();
            }
        }

        /// <summary>
        /// 读取保持寄存器
        /// </summary>
        /// <param name="address">起始地址</param>
        /// <param name="count">读取数量</param>
        /// <returns>读取结果</returns>
        public async Task<ReadResult> ReadHoldingRegistersAsync(int address, int count)
        {
            return await ReadRegistersAsync(address, count, FunctionType.ReadHoldingRegisters);
        }

        /// <summary>
        /// 读取输入寄存器
        /// </summary>
        /// <param name="address">起始地址</param>
        /// <param name="count">读取数量</param>
        /// <returns>读取结果</returns>
        public async Task<ReadResult> ReadInputRegistersAsync(int address, int count)
        {
            return await ReadRegistersAsync(address, count, FunctionType.ReadInputRegisters);
        }

        /// <summary>
        /// 读取线圈
        /// </summary>
        /// <param name="address">起始地址</param>
        /// <param name="count">读取数量</param>
        /// <returns>读取结果</returns>
        public async Task<ReadResult> ReadCoilsAsync(int address, int count)
        {
            ThrowIfDisposed();

            if (_client == null || _config == null)
            {
                return ReadResult.Failure("协议未初始化");
            }

            if (!IsConnected)
            {
                return ReadResult.Failure("设备未连接");
            }

            try
            {
                await _protocolLock.WaitAsync(_cancellationTokenSource.Token);

                ushort registerAddress = (ushort)address;
                ushort registerCount = (ushort)count;

                byte[] responseData = await _client.ReadCoils(registerAddress, registerCount);

                if (responseData == null || responseData.Length == 0)
                {
                    return ReadResult.Failure("读取超时或无响应");
                }

                // 解析线圈数据
                var receivedMessage = new ReceivedMessage(responseData, Common.UtilitiesLibrary.Const.ProtocolType.Tcp);

                OnDataReceived(address, receivedMessage.RegisterData, responseData);
                return ReadResult.Success(receivedMessage.RegisterData);
            }
            catch (Exception ex)
            {
                OnErrorOccurred($"读取线圈失败: {address}", ex, "ReadCoils");
                return ReadResult.Failure($"读取异常: {ex.Message}");
            }
            finally
            {
                _protocolLock.Release();
            }
        }

        /// <summary>
        /// 写入数据
        /// </summary>
        /// <param name="address">地址</param>
        /// <param name="value">数据值</param>
        /// <param name="dataType">数据类型</param>
        /// <returns>写入结果</returns>
        public override async Task<WriteResult> WriteAsync(int address, object value, DataType dataType)
        {
            ThrowIfDisposed();

            if (_client == null || _config == null)
            {
                return WriteResult.Failure("协议未初始化");
            }

            if (!IsConnected)
            {
                return WriteResult.Failure("设备未连接");
            }

            if (!ValidateDataTypeAndValue(value, dataType))
            {
                return WriteResult.Failure("数据类型不匹配");
            }

            try
            {
                await _protocolLock.WaitAsync(_cancellationTokenSource.Token);

                ushort registerAddress = (ushort)address;

                // 根据数据类型选择合适的写入方法
                switch (dataType)
                {
                    case DataType.Boolean:
                        bool boolValue = Convert.ToBoolean(value);
                        await _client.WriteSingleCoil(registerAddress, boolValue);
                        break;

                    case DataType.Int16:
                        ushort shortValue = (ushort)Convert.ToInt16(value);
                        await _client.WriteSingleRegister(registerAddress, shortValue);
                        break;

                    case DataType.Int32:
                    case DataType.Float:
                    case DataType.Double:
                    case DataType.String:
                        // 对于多寄存器数据，需要使用WriteMultipleRegisters方法
                        return await WriteMultipleRegistersAsync(address, value, dataType);

                    default:
                        return WriteResult.Failure($"不支持的数据类型: {dataType}");
                }

                return WriteResult.Success();
            }
            catch (Exception ex)
            {
                OnErrorOccurred($"写入数据失败: {address}", ex, "Write");
                return WriteResult.Failure($"写入异常: {ex.Message}");
            }
            finally
            {
                _protocolLock.Release();
            }
        }

        /// <summary>
        /// 写入单个寄存器
        /// </summary>
        /// <param name="address">寄存器地址</param>
        /// <param name="value">写入值</param>
        /// <returns>写入结果</returns>
        public async Task<WriteResult> WriteSingleRegisterAsync(int address, ushort value)
        {
            ThrowIfDisposed();

            if (_client == null || _config == null)
            {
                return WriteResult.Failure("协议未初始化");
            }

            if (!IsConnected)
            {
                return WriteResult.Failure("设备未连接");
            }

            try
            {
                await _protocolLock.WaitAsync(_cancellationTokenSource.Token);

                ushort registerAddress = (ushort)address;
                await _client.WriteSingleRegister(registerAddress, value);

                return WriteResult.Success();
            }
            catch (Exception ex)
            {
                OnErrorOccurred($"写入单个寄存器失败: {address}", ex, "WriteSingleRegister");
                return WriteResult.Failure($"写入异常: {ex.Message}");
            }
            finally
            {
                _protocolLock.Release();
            }
        }

        /// <summary>
        /// 写入单个线圈
        /// </summary>
        /// <param name="address">线圈地址</param>
        /// <param name="value">写入值</param>
        /// <returns>写入结果</returns>
        public async Task<WriteResult> WriteSingleCoilAsync(int address, bool value)
        {
            ThrowIfDisposed();

            if (_client == null || _config == null)
            {
                return WriteResult.Failure("协议未初始化");
            }

            if (!IsConnected)
            {
                return WriteResult.Failure("设备未连接");
            }

            try
            {
                await _protocolLock.WaitAsync(_cancellationTokenSource.Token);

                ushort registerAddress = (ushort)address;
                await _client.WriteSingleCoil(registerAddress, value);

                return WriteResult.Success();
            }
            catch (Exception ex)
            {
                OnErrorOccurred($"写入单个线圈失败: {address}", ex, "WriteSingleCoil");
                return WriteResult.Failure($"写入异常: {ex.Message}");
            }
            finally
            {
                _protocolLock.Release();
            }
        }

        /// <summary>
        /// 写入多个线圈
        /// </summary>
        /// <param name="address">起始地址</param>
        /// <param name="values">写入值数组</param>
        /// <returns>写入结果</returns>
        public async Task<WriteResult> WriteMultipleCoilsAsync(int address, bool[] values)
        {
            ThrowIfDisposed();

            if (_client == null || _config == null)
            {
                return WriteResult.Failure("协议未初始化");
            }

            if (!IsConnected)
            {
                return WriteResult.Failure("设备未连接");
            }

            try
            {
                await _protocolLock.WaitAsync(_cancellationTokenSource.Token);

                ushort registerAddress = (ushort)address;
                ushort registerCount = (ushort)values.Length;

                // 将布尔数组转换为字节数组
                byte[] coilData = ConvertBoolArrayToBytes(values);

                // 创建写入请求帧
                var requestFrame = CreateWriteRequestFrame(
                    FunctionType.WriteMultipleCoils,
                    registerAddress,
                    registerCount,
                    coilData
                );

                // 创建消息传输对象
                var messageTransmit = new MessageTransmit(
                    Common.UtilitiesLibrary.Const.ProtocolType.Tcp,
                    FunctionType.WriteMultipleCoils,
                    TransmitWay.Request,
                    registerAddress,
                    requestFrame
                );

                // 发送请求并等待响应
                var responseData = await SendRequestAndWaitResponse(messageTransmit);
                if (responseData == null)
                {
                    return WriteResult.Failure("写入超时或无响应");
                }

                // 验证写入响应
                if (IsWriteResponseValid(responseData, FunctionType.WriteMultipleCoils))
                {
                    return WriteResult.Success();
                }
                else
                {
                    return WriteResult.Failure("写入响应验证失败");
                }
            }
            catch (Exception ex)
            {
                OnErrorOccurred($"写入多个线圈失败: {address}", ex, "WriteMultipleCoils");
                return WriteResult.Failure($"写入异常: {ex.Message}");
            }
            finally
            {
                _protocolLock.Release();
            }
        }

        #endregion

        #region 私有方法

        /// <summary>
        /// 验证配置参数
        /// </summary>
        private bool ValidateConfig(ModbusTcpConfig config)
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
        /// 根据数据类型获取寄存器数量
        /// </summary>
        private static ushort GetRegisterCount(DataType dataType)
        {
            switch (dataType)
            {
                case DataType.Boolean:
                    return 1;
                case DataType.Int16:
                    return 1;
                case DataType.Int32:
                    return 2;
                case DataType.Float:
                    return 2;
                case DataType.Double:
                    return 4;
                case DataType.String:
                    return 1; // 假设字符串最大长度为20字节（10个寄存器）
                default:
                    return 1;
            }
        }

        /// <summary>
        /// 将寄存器数据转换为指定类型的值（ModbusTCP特定实现）
        /// </summary>
        private object ConvertRegisterDataToValue(System.Collections.Generic.List<byte[]> registerData, DataType dataType)
        {
            try
            {
                var byteOrder = _config?.ByteOrder ?? Enums.ModbusByteOrder.ABCD;

                switch (dataType)
                {
                    case DataType.Boolean:
                        return ConvertBytesToBoolean(registerData, byteOrder);

                    case DataType.Int16:
                        return ConvertBytesToInt16(registerData, byteOrder);

                    case DataType.Int32:
                        return ConvertBytesToInt32(registerData, byteOrder);

                    case DataType.Float:
                        return ConvertBytesToFloat(registerData, byteOrder);

                    case DataType.Double:
                        return ConvertBytesToDouble(registerData, byteOrder);

                    case DataType.String:
                        return ConvertBytesToString(registerData, byteOrder);

                    default:
                        return null;
                }
            }
            catch (Exception ex)
            {
                OnErrorOccurred("数据转换失败", ex, "DataConversion");
                return null;
            }
        }

        /// <summary>
        /// 读取寄存器的通用方法
        /// </summary>
        /// <param name="address">起始地址</param>
        /// <param name="count">读取数量</param>
        /// <param name="functionType">功能码</param>
        /// <returns>读取结果</returns>
        private async Task<ReadResult> ReadRegistersAsync(int address, int count, FunctionType functionType)
        {
            ThrowIfDisposed();

            if (_client == null || _config == null)
            {
                return ReadResult.Failure("协议未初始化");
            }

            if (!IsConnected)
            {
                return ReadResult.Failure("设备未连接");
            }

            try
            {
                await _protocolLock.WaitAsync(_cancellationTokenSource.Token);

                ushort registerAddress = (ushort)address;
                ushort registerCount = (ushort)count;

                byte[] responseData = null;

                // 根据功能码选择读取方法
                switch (functionType)
                {
                    case FunctionType.ReadHoldingRegisters:
                        responseData = await _client.ReadHoldingRegisters(registerAddress, registerCount);
                        break;

                    case FunctionType.ReadInputRegisters:
                        responseData = await _client.ReadInputRegisters(registerAddress, registerCount);
                        break;

                    default:
                        return ReadResult.Failure($"不支持的功能码: {functionType}");
                }

                if (responseData == null || responseData.Length == 0)
                {
                    return ReadResult.Failure("读取超时或无响应");
                }

                // 解析响应数据
                var receivedMessage = new ReceivedMessage(responseData, Common.UtilitiesLibrary.Const.ProtocolType.Tcp);
                if (receivedMessage.RegisterData == null || receivedMessage.RegisterData.Count == 0)
                {
                    return ReadResult.Failure("响应数据为空");
                }

                OnDataReceived(address, receivedMessage.RegisterData, responseData);
                return ReadResult.Success(receivedMessage.RegisterData);
            }
            catch (Exception ex)
            {
                OnErrorOccurred($"读取寄存器失败: {address}", ex, "ReadRegisters");
                return ReadResult.Failure($"读取异常: {ex.Message}");
            }
            finally
            {
                _protocolLock.Release();
            }
        }

        /// <summary>
        /// 写入多个寄存器
        /// </summary>
        private async Task<WriteResult> WriteMultipleRegistersAsync(int address, object value, DataType dataType)
        {
            try
            {
                ushort registerAddress = (ushort)address;

                // 转换值为字节数组
                byte[] registerData = ConvertValueToRegisterData(value, dataType);
                if (registerData == null)
                {
                    return WriteResult.Failure("数据转换失败");
                }

                ushort registerCount = (ushort)(registerData.Length / 2);

                // 创建写入请求帧
                var requestFrame = CreateWriteRequestFrame(
                    FunctionType.WriteMultipleRegisters,
                    registerAddress,
                    registerCount,
                    registerData
                );

                // 创建消息传输对象
                var messageTransmit = new MessageTransmit(
                    Common.UtilitiesLibrary.Const.ProtocolType.Tcp,
                    FunctionType.WriteMultipleRegisters,
                    TransmitWay.Request,
                    registerAddress,
                    requestFrame
                );

                // 发送请求并等待响应（保持现有的半双工通讯机制）
                var responseData = await SendRequestAndWaitResponse(messageTransmit);
                if (responseData == null)
                {
                    return WriteResult.Failure("写入超时或无响应");
                }

                // 验证写入响应
                if (IsWriteResponseValid(responseData, FunctionType.WriteMultipleRegisters))
                {
                    return WriteResult.Success();
                }
                else
                {
                    return WriteResult.Failure("写入响应验证失败");
                }
            }
            catch (Exception ex)
            {
                OnErrorOccurred($"写入多寄存器失败: {address}", ex, "WriteMultiple");
                return WriteResult.Failure($"写入异常: {ex.Message}");
            }
        }

        /// <summary>
        /// 发送请求并等待响应（保持现有的半双工通讯机制和_sendLock）
        /// </summary>
        private async Task<byte[]> SendRequestAndWaitResponse(MessageTransmit messageTransmit)
        {
            if (_client == null || _config == null)
            {
                OnErrorOccurred("客户端或配置未初始化", null, "SendRequest_NotInitialized");
                return null;
            }

            byte[] responseData = null;
            var responseReceived = new TaskCompletionSource<byte[]>();
            CancellationTokenSource timeoutCts = null;
            bool eventHandlerAttached = false;

            // 临时事件处理器
            void OnTempReceived(MessageTransmit response)
            {
                try
                {
                    if (response?.Address == messageTransmit.Address &&
                        response.TransmitWay == TransmitWay.Receive)
                    {
                        responseReceived.TrySetResult(response.Data);
                    }
                }
                catch (Exception ex)
                {
                    OnErrorOccurred("响应处理异常", ex, "ResponseHandler_Exception");
                    responseReceived.TrySetException(ex);
                }
            }

            try
            {
                // 验证连接状态
                if (!IsConnected)
                {
                    OnErrorOccurred("设备未连接", null, "SendRequest_NotConnected");
                    return null;
                }

                // 注册临时事件处理器
                _client.ReceivedEvent += OnTempReceived;
                eventHandlerAttached = true;

                // 发送请求（ClientModbusTCP内部使用_sendLock保证半双工通讯）
                responseData = await _client.Send(messageTransmit);
                 
                    // 成功接收响应
                    try
                    {
                        responseData = await responseReceived.Task;

                        // 验证响应数据
                        if (responseData == null || responseData.Length == 0)
                        {
                            OnErrorOccurred("接收到空响应数据", null, "Communication_EmptyResponse");
                            return null;
                        }

                        // 检查是否为Modbus错误响应
                        if (IsModbusErrorResponse(responseData))
                        {
                            var errorCode = GetModbusErrorCode(responseData);
                            OnErrorOccurred($"Modbus错误响应，错误码: 0x{errorCode:X2}", null, $"Modbus_Error_{errorCode:X2}");
                            return null;
                        }
                    }
                    catch (Exception ex)
                    {
                        OnErrorOccurred("处理响应数据异常", ex, "ResponseProcessing_Exception");
                        throw;
                    }
            }
            catch (OperationCanceledException ex) when (ex.CancellationToken == timeoutCts?.Token)
            {
                OnErrorOccurred("操作被取消（超时）", ex, "Communication_Cancelled_Timeout");
                return null;
            }
            catch (OperationCanceledException ex) when (ex.CancellationToken == _cancellationTokenSource?.Token)
            {
                OnErrorOccurred("操作被取消（协议关闭）", ex, "Communication_Cancelled_Protocol");
                return null;
            }
            catch (ObjectDisposedException ex)
            {
                OnErrorOccurred("对象已释放", ex, "Communication_ObjectDisposed");
                return null;
            }
            catch (System.Net.Sockets.SocketException ex)
            {
                string errorType = ClassifySocketError(ex);
                OnErrorOccurred($"网络通信异常: {ex.Message}", ex, errorType);
                return null;
            }
            catch (TimeoutException ex)
            {
                OnErrorOccurred($"通信超时: {ex.Message}", ex, "Communication_Timeout");
                return null;
            }
            catch (Exception ex)
            {
                OnErrorOccurred($"通信异常: {ex.Message}", ex, "Communication_UnknownError");
                return null;
            }
            finally
            {
                // 确保资源正确释放
                try
                {
                    if (eventHandlerAttached && _client != null)
                    {
                        _client.ReceivedEvent -= OnTempReceived;
                    }
                }
                catch (Exception ex)
                {
                    OnErrorOccurred("清理事件处理器异常", ex, "Cleanup_EventHandler");
                }

                try
                {
                    timeoutCts?.Dispose();
                }
                catch (Exception ex)
                {
                    OnErrorOccurred("释放超时令牌异常", ex, "Cleanup_TimeoutToken");
                }
            }

            return responseData;
        }

        /// <summary>
        /// 检查是否为Modbus错误响应
        /// </summary>
        private static bool IsModbusErrorResponse(byte[] responseData)
        {
            if (responseData == null || responseData.Length < 8)
                return false;

            // TCP协议中功能码在第7位，错误响应的功能码会加上0x80
            byte functionCode = responseData[7];
            return functionCode >= 0x80;
        }

        /// <summary>
        /// 获取Modbus错误码
        /// </summary>
        private static byte GetModbusErrorCode(byte[] responseData)
        {
            if (responseData == null || responseData.Length < 9)
                return 0;

            // TCP协议中错误码在第8位
            return responseData[8];
        }

        /// <summary>
        /// 分类Socket错误
        /// </summary>
        private static string ClassifySocketError(System.Net.Sockets.SocketException ex)
        {
            switch (ex.SocketErrorCode)
            {
                case System.Net.Sockets.SocketError.TimedOut:
                    return "Socket_Timeout";
                case System.Net.Sockets.SocketError.ConnectionRefused:
                    return "Socket_ConnectionRefused";
                case System.Net.Sockets.SocketError.ConnectionReset:
                    return "Socket_ConnectionReset";
                case System.Net.Sockets.SocketError.ConnectionAborted:
                    return "Socket_ConnectionAborted";
                case System.Net.Sockets.SocketError.NetworkUnreachable:
                    return "Socket_NetworkUnreachable";
                case System.Net.Sockets.SocketError.HostUnreachable:
                    return "Socket_HostUnreachable";
                case System.Net.Sockets.SocketError.NetworkDown:
                    return "Socket_NetworkDown";
                case System.Net.Sockets.SocketError.HostDown:
                    return "Socket_HostDown";
                case System.Net.Sockets.SocketError.AddressNotAvailable:
                    return "Socket_AddressNotAvailable";
                case System.Net.Sockets.SocketError.AddressAlreadyInUse:
                    return "Socket_AddressAlreadyInUse";
                case System.Net.Sockets.SocketError.NotConnected:
                    return "Socket_NotConnected";
                case System.Net.Sockets.SocketError.Shutdown:
                    return "Socket_Shutdown";
                case System.Net.Sockets.SocketError.AccessDenied:
                    return "Socket_AccessDenied";
                default:
                    return $"Socket_Error_{ex.SocketErrorCode}";
            }
        }

        #endregion

        #region 数据转换方法

        /// <summary>
        /// 转换寄存器数据为布尔值
        /// </summary>
        private static bool ConvertBytesToBoolean(System.Collections.Generic.List<byte[]> registerData, Enums.ModbusByteOrder byteOrder)
        {
            if (registerData.Count == 0) return false;
            return registerData[0].ToUshort() != 0;
        }

        /// <summary>
        /// 转换寄存器数据为16位整数
        /// </summary>
        private static short ConvertBytesToInt16(System.Collections.Generic.List<byte[]> registerData, Enums.ModbusByteOrder byteOrder)
        {
            if (registerData.Count == 0) return 0;

            var registerBytes = registerData[0];
            if (registerBytes.Length < 2) return 0;

            // 对于16位数据，字节序影响字节内的排列
            switch (byteOrder)
            {
                case Enums.ModbusByteOrder.ABCD:
                case Enums.ModbusByteOrder.CDAB:
                    // 高字节在前
                    return (short)((registerBytes[0] << 8) | registerBytes[1]);

                case Enums.ModbusByteOrder.BADC:
                case Enums.ModbusByteOrder.DCBA:
                    // 低字节在前
                    return (short)((registerBytes[1] << 8) | registerBytes[0]);

                default:
                    return (short)registerData[0].ToUshort();
            }
        }

        /// <summary>
        /// 转换寄存器数据为32位整数
        /// </summary>
        private static int ConvertBytesToInt32(System.Collections.Generic.List<byte[]> registerData, Enums.ModbusByteOrder byteOrder)
        {
            if (registerData.Count < 2) return 0;

            var bytes = new byte[4];

            switch (byteOrder)
            {
                case Enums.ModbusByteOrder.ABCD:
                    // 高字在前，高字节在前：[A][B][C][D]
                    registerData[0].CopyTo(bytes, 0);
                    registerData[1].CopyTo(bytes, 2);
                    break;

                case Enums.ModbusByteOrder.CDAB:
                    // 低字在前，高字节在前：[C][D][A][B]
                    registerData[1].CopyTo(bytes, 0);
                    registerData[0].CopyTo(bytes, 2);
                    break;

                case Enums.ModbusByteOrder.BADC:
                    // 高字在前，低字节在前：[B][A][D][C]
                    bytes[0] = registerData[0][1];
                    bytes[1] = registerData[0][0];
                    bytes[2] = registerData[1][1];
                    bytes[3] = registerData[1][0];
                    break;

                case Enums.ModbusByteOrder.DCBA:
                    // 低字在前，低字节在前：[D][C][B][A]
                    bytes[0] = registerData[1][1];
                    bytes[1] = registerData[1][0];
                    bytes[2] = registerData[0][1];
                    bytes[3] = registerData[0][0];
                    break;
            }

            return BitConverter.ToInt32(bytes, 0);
        }

        /// <summary>
        /// 转换寄存器数据为单精度浮点数
        /// </summary>
        private static float ConvertBytesToFloat(System.Collections.Generic.List<byte[]> registerData, Enums.ModbusByteOrder byteOrder)
        {
            if (registerData.Count < 2) return 0f;

            var bytes = new byte[4];

            switch (byteOrder)
            {
                case Enums.ModbusByteOrder.ABCD:
                    registerData[0].CopyTo(bytes, 0);
                    registerData[1].CopyTo(bytes, 2);
                    break;

                case Enums.ModbusByteOrder.CDAB:
                    registerData[1].CopyTo(bytes, 0);
                    registerData[0].CopyTo(bytes, 2);
                    break;

                case Enums.ModbusByteOrder.BADC:
                    bytes[0] = registerData[0][1];
                    bytes[1] = registerData[0][0];
                    bytes[2] = registerData[1][1];
                    bytes[3] = registerData[1][0];
                    break;

                case Enums.ModbusByteOrder.DCBA:
                    bytes[0] = registerData[1][1];
                    bytes[1] = registerData[1][0];
                    bytes[2] = registerData[0][1];
                    bytes[3] = registerData[0][0];
                    break;
            }

            return BitConverter.ToSingle(bytes, 0);
        }

        /// <summary>
        /// 转换寄存器数据为双精度浮点数
        /// </summary>
        private static double ConvertBytesToDouble(System.Collections.Generic.List<byte[]> registerData, Enums.ModbusByteOrder byteOrder)
        {
            if (registerData.Count < 4) return 0d;

            var bytes = new byte[8];

            switch (byteOrder)
            {
                case Enums.ModbusByteOrder.ABCD:
                    for (int i = 0; i < 4; i++)
                    {
                        registerData[i].CopyTo(bytes, i * 2);
                    }
                    break;

                case Enums.ModbusByteOrder.CDAB:
                    for (int i = 0; i < 4; i++)
                    {
                        registerData[3 - i].CopyTo(bytes, i * 2);
                    }
                    break;

                case Enums.ModbusByteOrder.BADC:
                    for (int i = 0; i < 4; i++)
                    {
                        bytes[i * 2] = registerData[i][1];
                        bytes[i * 2 + 1] = registerData[i][0];
                    }
                    break;

                case Enums.ModbusByteOrder.DCBA:
                    for (int i = 0; i < 4; i++)
                    {
                        bytes[i * 2] = registerData[3 - i][1];
                        bytes[i * 2 + 1] = registerData[3 - i][0];
                    }
                    break;
            }

            return BitConverter.ToDouble(bytes, 0);
        }

        /// <summary>
        /// 转换寄存器数据为字符串
        /// </summary>
        private static string ConvertBytesToString(System.Collections.Generic.List<byte[]> registerData, Enums.ModbusByteOrder byteOrder)
        {
            var bytes = new System.Collections.Generic.List<byte>();

            foreach (var register in registerData)
            {
                switch (byteOrder)
                {
                    case Enums.ModbusByteOrder.ABCD:
                    case Enums.ModbusByteOrder.CDAB:
                        // 高字节在前
                        bytes.AddRange(register);
                        break;

                    case Enums.ModbusByteOrder.BADC:
                    case Enums.ModbusByteOrder.DCBA:
                        // 低字节在前
                        if (register.Length >= 2)
                        {
                            bytes.Add(register[1]);
                            bytes.Add(register[0]);
                        }
                        else
                        {
                            bytes.AddRange(register);
                        }
                        break;
                }
            }

            // 移除尾部的0字节
            while (bytes.Count > 0 && bytes[bytes.Count - 1] == 0)
            {
                bytes.RemoveAt(bytes.Count - 1);
            }

            return System.Text.Encoding.UTF8.GetString(bytes.ToArray());
        }

        /// <summary>
        /// 将值转换为寄存器数据
        /// </summary>
        protected override byte[] ConvertValueToRegisterData(object value, DataType dataType)
        {
            try
            {
                var byteOrder = _config?.ByteOrder ?? Enums.ModbusByteOrder.ABCD;

                switch (dataType)
                {
                    case DataType.Boolean:
                        bool boolValue = Convert.ToBoolean(value);
                        return ConvertBooleanToBytes(boolValue, byteOrder);

                    case DataType.Int16:
                        short shortValue = Convert.ToInt16(value);
                        return ConvertInt16ToBytes(shortValue, byteOrder);

                    case DataType.Int32:
                        int intValue = Convert.ToInt32(value);
                        return ConvertInt32ToBytes(intValue, byteOrder);

                    case DataType.Float:
                        float floatValue = Convert.ToSingle(value);
                        return ConvertFloatToBytes(floatValue, byteOrder);

                    case DataType.Double:
                        double doubleValue = Convert.ToDouble(value);
                        return ConvertDoubleToBytes(doubleValue, byteOrder);

                    case DataType.String:
                        string stringValue = value.ToString();
                        return ConvertStringToBytes(stringValue, byteOrder);

                    default:
                        return null;
                }
            }
            catch (Exception ex)
            {
                OnErrorOccurred("值转换失败", ex, "ValueConversion");
                return null;
            }
        }

        /// <summary>
        /// 转换布尔值为寄存器数据
        /// </summary>
        private static byte[] ConvertBooleanToBytes(bool value, Enums.ModbusByteOrder byteOrder)
        {
            ushort registerValue = value ? (ushort)1 : (ushort)0;
            return BitConverter.GetBytes(registerValue);
        }

        /// <summary>
        /// 转换16位整数为寄存器数据
        /// </summary>
        private static byte[] ConvertInt16ToBytes(short value, Enums.ModbusByteOrder byteOrder)
        {
            var bytes = BitConverter.GetBytes((ushort)value);

            switch (byteOrder)
            {
                case Enums.ModbusByteOrder.ABCD:
                case Enums.ModbusByteOrder.CDAB:
                    // 高字节在前
                    return new byte[] { bytes[1], bytes[0] };

                case Enums.ModbusByteOrder.BADC:
                case Enums.ModbusByteOrder.DCBA:
                    // 低字节在前
                    return new byte[] { bytes[0], bytes[1] };

                default:
                    return bytes;
            }
        }

        /// <summary>
        /// 转换32位整数为寄存器数据
        /// </summary>
        private static byte[] ConvertInt32ToBytes(int value, Enums.ModbusByteOrder byteOrder)
        {
            var sourceBytes = BitConverter.GetBytes(value);
            var result = new byte[4];

            switch (byteOrder)
            {
                case Enums.ModbusByteOrder.ABCD:
                    // 高字在前，高字节在前：[A][B][C][D]
                    result[0] = sourceBytes[3]; // A
                    result[1] = sourceBytes[2]; // B
                    result[2] = sourceBytes[1]; // C
                    result[3] = sourceBytes[0]; // D
                    break;

                case Enums.ModbusByteOrder.CDAB:
                    // 低字在前，高字节在前：[C][D][A][B]
                    result[0] = sourceBytes[1]; // C
                    result[1] = sourceBytes[0]; // D
                    result[2] = sourceBytes[3]; // A
                    result[3] = sourceBytes[2]; // B
                    break;

                case Enums.ModbusByteOrder.BADC:
                    // 高字在前，低字节在前：[B][A][D][C]
                    result[0] = sourceBytes[2]; // B
                    result[1] = sourceBytes[3]; // A
                    result[2] = sourceBytes[0]; // D
                    result[3] = sourceBytes[1]; // C
                    break;

                case Enums.ModbusByteOrder.DCBA:
                    // 低字在前，低字节在前：[D][C][B][A]
                    result[0] = sourceBytes[0]; // D
                    result[1] = sourceBytes[1]; // C
                    result[2] = sourceBytes[2]; // B
                    result[3] = sourceBytes[3]; // A
                    break;
            }

            return result;
        }

        /// <summary>
        /// 转换单精度浮点数为寄存器数据
        /// </summary>
        private static byte[] ConvertFloatToBytes(float value, Enums.ModbusByteOrder byteOrder)
        {
            var sourceBytes = BitConverter.GetBytes(value);
            var result = new byte[4];

            switch (byteOrder)
            {
                case Enums.ModbusByteOrder.ABCD:
                    result[0] = sourceBytes[3];
                    result[1] = sourceBytes[2];
                    result[2] = sourceBytes[1];
                    result[3] = sourceBytes[0];
                    break;

                case Enums.ModbusByteOrder.CDAB:
                    result[0] = sourceBytes[1];
                    result[1] = sourceBytes[0];
                    result[2] = sourceBytes[3];
                    result[3] = sourceBytes[2];
                    break;

                case Enums.ModbusByteOrder.BADC:
                    result[0] = sourceBytes[2];
                    result[1] = sourceBytes[3];
                    result[2] = sourceBytes[0];
                    result[3] = sourceBytes[1];
                    break;

                case Enums.ModbusByteOrder.DCBA:
                    result[0] = sourceBytes[0];
                    result[1] = sourceBytes[1];
                    result[2] = sourceBytes[2];
                    result[3] = sourceBytes[3];
                    break;
            }

            return result;
        }

        /// <summary>
        /// 转换双精度浮点数为寄存器数据
        /// </summary>
        private static byte[] ConvertDoubleToBytes(double value, Enums.ModbusByteOrder byteOrder)
        {
            var sourceBytes = BitConverter.GetBytes(value);
            var result = new byte[8];

            switch (byteOrder)
            {
                case Enums.ModbusByteOrder.ABCD:
                    for (int i = 0; i < 8; i++)
                    {
                        result[i] = sourceBytes[7 - i];
                    }
                    break;

                case Enums.ModbusByteOrder.CDAB:
                    for (int i = 0; i < 4; i++)
                    {
                        result[i * 2] = sourceBytes[7 - i * 2 - 1];
                        result[i * 2 + 1] = sourceBytes[7 - i * 2];
                    }
                    break;

                case Enums.ModbusByteOrder.BADC:
                    for (int i = 0; i < 4; i++)
                    {
                        result[i * 2] = sourceBytes[6 - i * 2];
                        result[i * 2 + 1] = sourceBytes[7 - i * 2];
                    }
                    break;

                case Enums.ModbusByteOrder.DCBA:
                    Array.Copy(sourceBytes, result, 8);
                    break;
            }

            return result;
        }

        /// <summary>
        /// 转换字符串为寄存器数据
        /// </summary>
        private static byte[] ConvertStringToBytes(string value, Enums.ModbusByteOrder byteOrder)
        {
            var sourceBytes = System.Text.Encoding.UTF8.GetBytes(value);

            // 确保字节数为偶数（每个寄存器2字节）
            if (sourceBytes.Length % 2 != 0)
            {
                Array.Resize(ref sourceBytes, sourceBytes.Length + 1);
            }

            var result = new byte[sourceBytes.Length];

            switch (byteOrder)
            {
                case Enums.ModbusByteOrder.ABCD:
                case Enums.ModbusByteOrder.CDAB:
                    // 高字节在前
                    Array.Copy(sourceBytes, result, sourceBytes.Length);
                    break;

                case Enums.ModbusByteOrder.BADC:
                case Enums.ModbusByteOrder.DCBA:
                    // 低字节在前，交换每对字节
                    for (int i = 0; i < sourceBytes.Length; i += 2)
                    {
                        if (i + 1 < sourceBytes.Length)
                        {
                            result[i] = sourceBytes[i + 1];
                            result[i + 1] = sourceBytes[i];
                        }
                        else
                        {
                            result[i] = sourceBytes[i];
                        }
                    }
                    break;
            }

            return result;
        }

        /// <summary>
        /// 将布尔数组转换为字节数组（用于线圈写入）
        /// </summary>
        private static byte[] ConvertBoolArrayToBytes(bool[] values)
        {
            int byteCount = (values.Length + 7) / 8; // 向上取整
            byte[] result = new byte[byteCount];

            for (int i = 0; i < values.Length; i++)
            {
                if (values[i])
                {
                    int byteIndex = i / 8;
                    int bitIndex = i % 8;
                    result[byteIndex] |= (byte)(1 << bitIndex);
                }
            }

            return result;
        }

        /// <summary>
        /// 创建写入请求帧
        /// </summary>
        private byte[] CreateWriteRequestFrame(FunctionType functionType, ushort registerAddress, ushort registerCount, byte[] data)
        {
            if (_config == null) return Array.Empty<byte>();

            switch (functionType)
            {
                case FunctionType.WriteSingleRegister:
                case FunctionType.WriteSingleCoil:
                    // 单个寄存器/线圈写入
                    var singleFrame = new RequestFrame(
                        Common.UtilitiesLibrary.Const.ProtocolType.Tcp,
                        functionType,
                        _config.SlaveAddress,
                        registerAddress,
                        registerCount
                    );
                    return singleFrame.Message;

                case FunctionType.WriteMultipleRegisters:
                    // 多寄存器写入
                    var multiRegFrame = new RequestFrame(
                        Common.UtilitiesLibrary.Const.ProtocolType.Tcp,
                        functionType,
                        _config.SlaveAddress,
                        registerAddress,
                        registerCount
                    );

                    var regMessage = multiRegFrame.Message;
                    var extendedRegMessage = new byte[regMessage.Length + 1 + data.Length];

                    regMessage.CopyTo(extendedRegMessage, 0);
                    extendedRegMessage[regMessage.Length] = (byte)data.Length; // 数据字节数
                    data.CopyTo(extendedRegMessage, regMessage.Length + 1);

                    return extendedRegMessage;

                case FunctionType.WriteMultipleCoils:
                    // 多线圈写入
                    var multiCoilFrame = new RequestFrame(
                        Common.UtilitiesLibrary.Const.ProtocolType.Tcp,
                        functionType,
                        _config.SlaveAddress,
                        registerAddress,
                        registerCount
                    );

                    var coilMessage = multiCoilFrame.Message;
                    var extendedCoilMessage = new byte[coilMessage.Length + 1 + data.Length];

                    coilMessage.CopyTo(extendedCoilMessage, 0);
                    extendedCoilMessage[coilMessage.Length] = (byte)data.Length; // 数据字节数
                    data.CopyTo(extendedCoilMessage, coilMessage.Length + 1);

                    return extendedCoilMessage;

                default:
                    return Array.Empty<byte>();
            }
        }

        /// <summary>
        /// 验证写入响应是否有效
        /// </summary>
        private static bool IsWriteResponseValid(byte[] responseData, FunctionType functionType)
        {
            if (responseData == null || responseData.Length < 8)
                return false;

            // 检查功能码是否匹配
            byte responseFunctionCode = responseData[7]; // TCP协议中功能码在第7位

            // 检查是否为错误响应（功能码 + 0x80）
            if (responseFunctionCode >= 0x80)
            {
                // 这是一个错误响应
                return false;
            }

            // 验证功能码匹配
            bool isValidFunctionCode = responseFunctionCode == (byte)functionType;

            if (!isValidFunctionCode)
                return false;

            // 根据不同的功能码进行额外验证
            switch (functionType)
            {
                case FunctionType.WriteSingleRegister:
                case FunctionType.WriteSingleCoil:
                    // 单个写入操作，响应应该包含地址和值的回显
                    return responseData.Length >= 12; // MBAP头(6) + 功能码(1) + 地址(2) + 值(2) + 可能的额外字节

                case FunctionType.WriteMultipleRegisters:
                case FunctionType.WriteMultipleCoils:
                    // 多个写入操作，响应应该包含地址和数量的回显
                    return responseData.Length >= 12; // MBAP头(6) + 功能码(1) + 地址(2) + 数量(2) + 可能的额外字节

                default:
                    return true;
            }
        }

        #endregion

        #region 事件处理

        /// <summary>
        /// 套接字状态变化事件处理
        /// </summary>
        private void OnSocketStatusChanged(SocketStatus status)
        {
            // 使用安全的事件处理，防止异常影响主流程
            SafeExecute(() =>
            {
                if (!_disposed && !_protocolDisposed)
                {
                    bool connected = status == SocketStatus.Connected;
                    if (IsConnected != connected)
                    {
                        IsConnected = connected;
                        OnConnectionStatusChanged(connected, $"套接字状态: {status}");
                    }
                }
            }, "SocketStatusChanged");
        }

        /// <summary>
        /// 消息接收事件处理
        /// </summary>
        private void OnMessageReceived(MessageTransmit message)
        {
            // 使用安全的事件处理，防止异常影响主流程
            SafeExecute(() =>
            {
                if (!_disposed && !_protocolDisposed)
                {
                    // 这里可以添加额外的消息处理逻辑
                    // 基类已经通过SendRequestAndWaitResponse处理了响应
                    
                    // 可以在这里记录接收到的消息或进行其他处理
                    if (message != null)
                    {
                        // 例如：记录接收的数据量、消息类型等
                    }
                }
            }, "MessageReceived");
        }

        /// <summary>
        /// 消息发送事件处理
        /// </summary>
        private void OnMessageSent(MessageTransmit message)
        {
            // 使用安全的事件处理，防止异常影响主流程
            SafeExecute(() =>
            {
                if (!_disposed && !_protocolDisposed)
                {
                    // 这里可以添加发送日志或其他处理逻辑
                    
                    // 可以在这里记录发送的数据量、消息类型等
                    if (message != null)
                    {
                        // 例如：记录发送的数据量、发送时间等
                    }
                }
            }, "MessageSent");
        }

        #endregion

        #region 事件订阅管理

        /// <summary>
        /// 在断开连接时清理事件订阅
        /// </summary>
        protected override void OnDisconnecting()
        {
            // 安全地取消客户端事件订阅
            UnsubscribeClientEvents();
            
            // 调用基类处理
            base.OnDisconnecting();
        }

        /// <summary>
        /// 在连接建立后设置事件订阅
        /// </summary>
        protected override void OnConnected()
        {
            // 确保事件订阅正确设置
            SubscribeClientEvents();
            
            // 调用基类处理
            base.OnConnected();
        }

        /// <summary>
        /// 订阅客户端事件
        /// </summary>
        private void SubscribeClientEvents()
        {
            if (_client != null)
            {
                try
                {
                    // 先取消订阅，避免重复订阅
                    UnsubscribeClientEvents();
                    
                    // 重新订阅事件
                    _client.SocketStatusChangedEvent += OnSocketStatusChanged;
                    _client.ReceivedEvent += OnMessageReceived;
                    _client.SentEvent += OnMessageSent;
                }
                catch (Exception ex)
                {
                    OnErrorOccurred($"订阅客户端事件异常: {ex.Message}", ex, "SubscribeClientEvents");
                }
            }
        }

        #endregion

        #region 资源管理

        /// <summary>
        /// 释放托管资源的具体实现
        /// </summary>
        protected override void DisposeManagedResources()
        {
            if (!_protocolDisposed)
            {
                try
                {
                    // 1. 安全地取消事件订阅，防止内存泄漏
                    UnsubscribeClientEvents();
                    
                    // 2. 释放ClientModbusTCP资源
                    DisposeClient();
                    
                    // 3. 释放协议级别的同步原语
                    DisposeProtocolResources();
                }
                catch (Exception ex)
                {
                    OnErrorOccurred($"ModbusTcpProtocol托管资源释放异常: {ex.Message}", ex, "DisposeModbusTcp");
                }
                finally
                {
                    _protocolDisposed = true;
                }
            }

            // 调用基类的资源释放
            base.DisposeManagedResources();
        }

        /// <summary>
        /// 安全地取消客户端事件订阅
        /// </summary>
        private void UnsubscribeClientEvents()
        {
            if (_client != null)
            {
                try
                {
                    _client.SocketStatusChangedEvent -= OnSocketStatusChanged;
                }
                catch (Exception ex)
                {
                    OnErrorOccurred($"取消SocketStatusChanged事件订阅异常: {ex.Message}", ex, "UnsubscribeEvents");
                }

                try
                {
                    _client.ReceivedEvent -= OnMessageReceived;
                }
                catch (Exception ex)
                {
                    OnErrorOccurred($"取消ReceivedEvent事件订阅异常: {ex.Message}", ex, "UnsubscribeEvents");
                }

                try
                {
                    _client.SentEvent -= OnMessageSent;
                }
                catch (Exception ex)
                {
                    OnErrorOccurred($"取消SentEvent事件订阅异常: {ex.Message}", ex, "UnsubscribeEvents");
                }
            }
        }

        /// <summary>
        /// 安全地释放客户端资源
        /// </summary>
        private void DisposeClient()
        {
            if (_client != null)
            {
                try
                {
                    // 确保客户端正确释放
                    if (_client is IDisposable disposableClient)
                    {
                        disposableClient.Dispose();
                    }
                }
                catch (ObjectDisposedException)
                {
                    // 客户端已经被释放，忽略
                }
                catch (Exception ex)
                {
                    OnErrorOccurred($"释放ClientModbusTCP异常: {ex.Message}", ex, "DisposeClient");
                }
                finally
                {
                    _client = null;
                }
            }
        }

        /// <summary>
        /// 释放协议特定的资源
        /// </summary>
        private void DisposeProtocolResources()
        {
            // 释放协议级别的SemaphoreSlim
            if (_protocolLock != null)
            {
                try
                {
                    _protocolLock.Dispose();
                }
                catch (ObjectDisposedException)
                {
                    // 已经被释放，忽略
                }
                catch (Exception ex)
                {
                    OnErrorOccurred($"释放协议锁异常: {ex.Message}", ex, "DisposeProtocolLock");
                }
                finally
                {
                    // 将引用设为null，避免重复释放
                }
            }

            // 清理配置对象
            _config = null;
        }

        /// <summary>
        /// 检查对象是否已释放
        /// </summary>
        protected new void ThrowIfDisposed()
        {
            if (_protocolDisposed)
            {
                throw new ObjectDisposedException(nameof(ModbusTcpProtocol), "ModbusTCP协议对象已被释放");
            }
            base.ThrowIfDisposed();
        }

        /// <summary>
        /// 析构函数 - 确保资源释放
        /// </summary>
        ~ModbusTcpProtocol()
        {
            Dispose(false);
        }

        #endregion

        /// <summary>
        /// 根据数据类型获取默认值
        /// </summary>
        /// <param name="dataType">数据类型</param>
        /// <returns>默认值</returns>
        private object GetDefaultValueForDataType(DataType dataType)
        {
            switch (dataType)
            {
                case DataType.Boolean:
                    return false;
                case DataType.Int16:
                    return (short)0;
                case DataType.Int32:
                    return 0;
                case DataType.Float:
                    return 0.0f;
                case DataType.Double:
                   return 0.0;
                case DataType.String:
                   return "";
                default:
                   return null;
            }
        }
    }
}