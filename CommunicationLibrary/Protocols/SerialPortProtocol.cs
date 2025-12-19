using System;
using System.Collections.Generic;
using System.IO.Ports;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Linq;
using CommunicationLibrary.Configuration;
using CommunicationLibrary.Enums;
using CommunicationLibrary.Results;

namespace CommunicationLibrary.Protocols
{
    /// <summary>
    /// 串口协议实现
    /// </summary>
    public class SerialPortProtocol : BaseCommunicationProtocol
    {
        #region 字段和属性

        private SerialPort _serialPort;
        private SerialPortConfig _config;
        private readonly object _receiveLock = new object();
        private CancellationTokenSource _readCancellationTokenSource;
        
        /// <summary>
        /// 协议名称
        /// </summary>
        public override string ProtocolName => "SerialPort";
        
        /// <summary>
        /// 是否已连接
        /// </summary>
        public override bool IsConnected => _serialPort?.IsOpen ?? false;

        #endregion

        #region 初始化和连接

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
                if (string.IsNullOrEmpty(connectionConfig))
                {
                    OnErrorOccurred("连接配置不能为空", null, "Initialize");
                    return false;
                }
                
                _config = JsonSerializer.Deserialize<SerialPortConfig>(connectionConfig);
                if (_config == null)
                {
                    OnErrorOccurred("连接配置解析失败", null, "Initialize");
                    return false;
                }
                
                // 验证配置
                if (!ValidateSerialPortConfigDetailed(_config, out string validationError))
                {
                    OnErrorOccurred($"串口配置验证失败: {validationError}", null, "Initialize");
                    return false;
                }
                
                // 如果有兼容性警告，记录但不阻止初始化
                if (!string.IsNullOrEmpty(validationError))
                {
                    OnErrorOccurred($"串口配置警告: {validationError}", null, "ConfigWarning");
                }
                
                // 检查串口是否存在
                var availablePorts = GetAvailablePorts();
                if (!availablePorts.Contains(_config.PortName))
                {
                    OnErrorOccurred($"串口 {_config.PortName} 不存在。可用串口: {string.Join(", ", availablePorts)}", null, "Initialize");
                    return false;
                }
                
                // 创建串口实例
                _serialPort = new SerialPort
                {
                    PortName = _config.PortName,
                    BaudRate = _config.BaudRate,
                    DataBits = _config.DataBits,
                    StopBits = _config.StopBits,
                    Parity = _config.Parity,
                    Handshake = _config.Handshake,
                    ReadTimeout = _config.ReadTimeout,
                    WriteTimeout = _config.WriteTimeout,
                    ReadBufferSize = _config.ReadBufferSize,
                    WriteBufferSize = _config.WriteBufferSize
                };
                
                // 注册事件处理
                _serialPort.DataReceived += OnSerialDataReceived;
                _serialPort.ErrorReceived += OnSerialErrorReceived;
                
                return await Task.FromResult(true);
            }
            catch (Exception ex)
            {
                OnErrorOccurred("初始化串口协议失败", ex, "Initialize");
                return false;
            }
        }
        
        /// <summary>
        /// 连接设备
        /// </summary>
        /// <returns>连接结果</returns>
        public override async Task<bool> ConnectAsync()
        {
            ThrowIfDisposed();
            
            if (_serialPort == null || _config == null)
            {
                OnErrorOccurred("协议未初始化", null, "Connect");
                return false;
            }
            
            try
            {
                await _operationLock.WaitAsync(_cancellationTokenSource.Token);
                
                if (_serialPort.IsOpen)
                {
                    OnConnectionStatusChanged(true, "串口已经打开");
                    return true;
                }
                
                _serialPort.Open();
                
                // 启动读取取消令牌
                _readCancellationTokenSource = new CancellationTokenSource();
                
                bool connected = _serialPort.IsOpen;
                if (connected)
                {
                    // 连接成功后设置事件订阅
                    OnConnected();
                    OnConnectionStatusChanged(true, "串口连接成功");
                }
                else
                {
                    OnErrorOccurred("串口连接失败", null, "Connect");
                }
                
                return connected;
            }
            catch (UnauthorizedAccessException ex)
            {
                var availablePorts = GetAvailablePorts();
                var errorMessage = $"串口 {_config.PortName} 访问被拒绝，可能被其他程序占用。";
                
                if (availablePorts.Length > 0)
                {
                    errorMessage += $" 可用串口: {string.Join(", ", availablePorts)}";
                }
                else
                {
                    errorMessage += " 系统中未检测到可用串口。";
                }
                
                errorMessage += " 建议：关闭占用该串口的程序，或选择其他可用串口。";
                
                OnErrorOccurred(errorMessage, ex, "UnauthorizedAccess");
                return false;
            }
            catch (ArgumentException ex)
            {
                OnErrorOccurred($"串口参数无效: {ex.Message}", ex, "Connect");
                return false;
            }
            catch (InvalidOperationException ex)
            {
                OnErrorOccurred($"串口操作无效: {ex.Message}", ex, "Connect");
                return false;
            }
            catch (Exception ex)
            {
                OnErrorOccurred("串口连接异常", ex, "Connect");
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
        /// <returns>断开结果</returns>
        public override async Task DisconnectAsync()
        {
            if (_serialPort == null)
            {
                return;
            }
            
            try
            {
                await _operationLock.WaitAsync(_cancellationTokenSource.Token);
                
                // 调用基类的断开连接前处理
                OnDisconnecting();
                
                // 取消读取操作
                if (_readCancellationTokenSource != null && !_readCancellationTokenSource.IsCancellationRequested)
                {
                    _readCancellationTokenSource.Cancel();
                }
                
                // 安全地取消事件注册
                UnsubscribeSerialPortEvents();
                
                // 关闭串口
                try
                {
                    if (_serialPort.IsOpen)
                    {
                        _serialPort.Close();
                    }
                }
                catch (Exception ex)
                {
                    OnErrorOccurred($"关闭串口异常: {ex.Message}", ex, "CloseSerialPort");
                }
                
                OnConnectionStatusChanged(false, "串口连接已断开");
            }
            catch (Exception ex)
            {
                OnErrorOccurred("串口断开连接异常", ex, "Disconnect");
            }
            finally
            {
                // 安全地释放读取取消令牌
                try
                {
                    _readCancellationTokenSource?.Dispose();
                }
                catch (Exception ex)
                {
                    OnErrorOccurred($"释放读取取消令牌异常: {ex.Message}", ex, "DisposeReadToken");
                }
                finally
                {
                    _readCancellationTokenSource = null;
                }
                
                _operationLock.Release();
            }
        }

        #endregion

        #region 数据读写

        /// <summary>
        /// 读取数据
        /// </summary>
        /// <param name="address">地址（对于串口可能是命令或标识符）</param>
        /// <param name="dataType">数据类型</param>
        /// <returns>读取结果</returns>
        public override async Task<ReadResult> ReadAsync(int address, DataType dataType)
        {
            ThrowIfDisposed();
            
            if (_serialPort == null || _config == null)
            {
                return ReadResult.Failure("协议未初始化");
            }
            
            if (!IsConnected)
            {
                return ReadResult.Failure("设备未连接");
            }
            
            try
            {
                await _operationLock.WaitAsync(_cancellationTokenSource.Token);
                
                // 构建读取命令（这里使用简单的文本协议作为示例）
                string readCommand = BuildReadCommand(address, dataType);
                
                // 发送读取命令
                await WriteToSerialPortAsync(readCommand);
                
                // 等待响应
                var responseData = await ReadFromSerialPortAsync();
                if (responseData == null)
                {
                    return ReadResult.Failure("读取超时或无响应");
                }
                
                // 解析响应数据
                object value = ParseResponseData(responseData, dataType);
                if (value == null)
                {
                    return ReadResult.Failure("数据解析失败");
                }
                
                OnDataReceived(address, value, Encoding.UTF8.GetBytes(responseData));
                return ReadResult.Success(value);
            }
            catch (OperationCanceledException)
            {
                return ReadResult.Failure("读取操作被取消");
            }
            catch (Exception ex)
            {
                OnErrorOccurred($"读取数据失败: {address}", ex, "Read");
                return ReadResult.Failure($"读取异常: {ex.Message}");
            }
            finally
            {
                _operationLock.Release();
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
            
            if (_serialPort == null || _config == null)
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
                await _operationLock.WaitAsync(_cancellationTokenSource.Token);
                
                // 构建写入命令
                string writeCommand = BuildWriteCommand(address, value, dataType);
                
                // 发送写入命令
                await WriteToSerialPortAsync(writeCommand);
                
                // 等待确认响应（可选）
                var responseData = await ReadFromSerialPortAsync();
                
                // 验证写入响应
                if (IsWriteResponseValid(responseData))
                {
                    return WriteResult.Success();
                }
                else
                {
                    return WriteResult.Failure("写入响应验证失败");
                }
            }
            catch (OperationCanceledException)
            {
                return WriteResult.Failure("写入操作被取消");
            }
            catch (Exception ex)
            {
                OnErrorOccurred($"写入数据失败: {address}", ex, "Write");
                return WriteResult.Failure($"写入异常: {ex.Message}");
            }
            finally
            {
                _operationLock.Release();
            }
        }

        #endregion     
   #region 协议特定方法

        /// <summary>
        /// 构建读取命令
        /// </summary>
        /// <param name="address">地址</param>
        /// <param name="dataType">数据类型</param>
        /// <returns>读取命令字符串</returns>
        protected virtual string BuildReadCommand(int address, DataType dataType)
        {
            // 默认使用简单的文本协议格式：READ:address:datatype\r\n
            // 子类可以重写此方法以支持自定义协议格式
            return FormatCommand("READ", address, dataType, null);
        }
        
        /// <summary>
        /// 构建写入命令
        /// </summary>
        /// <param name="address">地址</param>
        /// <param name="value">数据值</param>
        /// <param name="dataType">数据类型</param>
        /// <returns>写入命令字符串</returns>
        protected virtual string BuildWriteCommand(int address, object value, DataType dataType)
        {
            // 默认使用简单的文本协议格式：WRITE:address:datatype:value\r\n
            // 子类可以重写此方法以支持自定义协议格式
            return FormatCommand("WRITE", address, dataType, value);
        }
        
        /// <summary>
        /// 格式化命令字符串
        /// </summary>
        /// <param name="command">命令类型</param>
        /// <param name="address">地址</param>
        /// <param name="dataType">数据类型</param>
        /// <param name="value">数据值（可选）</param>
        /// <returns>格式化后的命令字符串</returns>
        protected virtual string FormatCommand(string command, int address, DataType dataType, object value)
        {
            var commandBuilder = new StringBuilder();
            commandBuilder.Append(command);
            commandBuilder.Append(':');
            commandBuilder.Append(address);
            commandBuilder.Append(':');
            commandBuilder.Append(dataType);
            
            if (value != null)
            {
                commandBuilder.Append(':');
                commandBuilder.Append(FormatValue(value, dataType));
            }
            
            commandBuilder.Append("\r\n");
            return commandBuilder.ToString();
        }
        
        /// <summary>
        /// 格式化数据值
        /// </summary>
        /// <param name="value">数据值</param>
        /// <param name="dataType">数据类型</param>
        /// <returns>格式化后的值字符串</returns>
        protected virtual string FormatValue(object value, DataType dataType)
        {
            if (value == null)
                return string.Empty;
            
            switch (dataType)
            {
                case DataType.Boolean:
                    return Convert.ToBoolean(value) ? "1" : "0";
                case DataType.Float:
                    return Convert.ToSingle(value).ToString("F6");
                case DataType.Double:
                    return Convert.ToDouble(value).ToString("F6");
                case DataType.String:
                    // 对字符串进行转义处理
                    return EscapeString(value.ToString());
                default:
                    return value.ToString();
            }
        }
        
        /// <summary>
        /// 转义字符串中的特殊字符
        /// </summary>
        /// <param name="input">输入字符串</param>
        /// <returns>转义后的字符串</returns>
        protected virtual string EscapeString(string input)
        {
            if (string.IsNullOrEmpty(input))
                return input;
            
            return input.Replace(":", "\\:")
                       .Replace("\r", "\\r")
                       .Replace("\n", "\\n")
                       .Replace("\\", "\\\\");
        }
        
        /// <summary>
        /// 反转义字符串
        /// </summary>
        /// <param name="input">转义后的字符串</param>
        /// <returns>原始字符串</returns>
        protected virtual string UnescapeString(string input)
        {
            if (string.IsNullOrEmpty(input))
                return input;
            
            return input.Replace("\\\\", "\\")
                       .Replace("\\:", ":")
                       .Replace("\\r", "\r")
                       .Replace("\\n", "\n");
        }
        
        /// <summary>
        /// 解析响应数据
        /// </summary>
        /// <param name="responseData">响应数据字符串</param>
        /// <param name="dataType">期望的数据类型</param>
        /// <returns>解析后的值</returns>
        protected virtual object ParseResponseData(string responseData, DataType dataType)
        {
            try
            {
                if (string.IsNullOrEmpty(responseData))
                {
                    OnErrorOccurred("响应数据为空", null, "Parse");
                    return null;
                }
                
                // 解析响应格式：RESPONSE:address:datatype:value
                var parts = SplitResponse(responseData);
                if (parts.Length < 3)
                {
                    OnErrorOccurred($"响应格式无效: {responseData}", null, "Parse");
                    return null;
                }
                
                // 验证响应类型
                if (parts[0] != "RESPONSE" && parts[0] != "DATA")
                {
                    OnErrorOccurred($"未知响应类型: {parts[0]}", null, "Parse");
                    return null;
                }
                
                // 获取值字符串
                string valueString = parts.Length > 3 ? parts[3] : parts[2];
                
                return ParseValue(valueString, dataType);
            }
            catch (Exception ex)
            {
                OnErrorOccurred("响应数据解析失败", ex, "Parse");
                return null;
            }
        }
        
        /// <summary>
        /// 分割响应字符串
        /// </summary>
        /// <param name="responseData">响应数据</param>
        /// <returns>分割后的部分</returns>
        protected virtual string[] SplitResponse(string responseData)
        {
            // 处理转义字符的分割
            var parts = new List<string>();
            var currentPart = new StringBuilder();
            bool escaped = false;
            
            for (int i = 0; i < responseData.Length; i++)
            {
                char c = responseData[i];
                
                if (escaped)
                {
                    currentPart.Append(c);
                    escaped = false;
                }
                else if (c == '\\')
                {
                    currentPart.Append(c);
                    escaped = true;
                }
                else if (c == ':')
                {
                    parts.Add(currentPart.ToString());
                    currentPart.Clear();
                }
                else
                {
                    currentPart.Append(c);
                }
            }
            
            if (currentPart.Length > 0)
            {
                parts.Add(currentPart.ToString());
            }
            
            return parts.ToArray();
        }
        
        /// <summary>
        /// 解析值字符串为指定类型
        /// </summary>
        /// <param name="valueString">值字符串</param>
        /// <param name="dataType">目标数据类型</param>
        /// <returns>解析后的值</returns>
        protected virtual object ParseValue(string valueString, DataType dataType)
        {
            if (string.IsNullOrEmpty(valueString))
                return null;
            
            try
            {
                switch (dataType)
                {
                    case DataType.Boolean:
                        return valueString == "1" || bool.Parse(valueString);
                    case DataType.Int16:
                        return short.Parse(valueString);
                    case DataType.Int32:
                        return int.Parse(valueString);
                    case DataType.Float:
                        return float.Parse(valueString);
                    case DataType.Double:
                        return double.Parse(valueString);
                    case DataType.String:
                        return UnescapeString(valueString);
                    default:
                        OnErrorOccurred($"不支持的数据类型: {dataType}", null, "Parse");
                        return null;
                }
            }
            catch (FormatException ex)
            {
                OnErrorOccurred($"值格式错误: {valueString} -> {dataType}", ex, "Parse");
                return null;
            }
            catch (OverflowException ex)
            {
                OnErrorOccurred($"值超出范围: {valueString} -> {dataType}", ex, "Parse");
                return null;
            }
        }
        
        /// <summary>
        /// 验证写入响应是否有效
        /// </summary>
        /// <param name="responseData">响应数据</param>
        /// <returns>验证结果</returns>
        protected virtual bool IsWriteResponseValid(string responseData)
        {
            if (string.IsNullOrEmpty(responseData))
                return false;
            
            // 检查是否收到确认响应
            return responseData.StartsWith("ACK") || responseData.StartsWith("OK");
        }

        #endregion

        #region 串口操作

        /// <summary>
        /// 向串口写入数据
        /// </summary>
        /// <param name="data">要写入的数据</param>
        private async Task WriteToSerialPortAsync(string data)
        {
            if (_serialPort == null || !_serialPort.IsOpen)
            {
                throw new InvalidOperationException("串口未打开");
            }
            
            byte[] buffer = Encoding.UTF8.GetBytes(data);
            await Task.Run(() => _serialPort.Write(buffer, 0, buffer.Length));
        }
        
        /// <summary>
        /// 从串口读取数据
        /// </summary>
        /// <returns>读取到的数据字符串</returns>
        private async Task<string> ReadFromSerialPortAsync()
        {
            if (_serialPort == null || !_serialPort.IsOpen || _config == null)
            {
                return null;
            }
            
            try
            {
                var cts = new CancellationTokenSource(_config.ReadTimeout);
                var buffer = new StringBuilder();
                var readBuffer = new byte[1024];
                
                while (!cts.Token.IsCancellationRequested)
                {
                    if (_serialPort.BytesToRead > 0)
                    {
                        int bytesRead = await Task.Run(() => _serialPort.Read(readBuffer, 0, Math.Min(readBuffer.Length, _serialPort.BytesToRead)));
                        if (bytesRead > 0)
                        {
                            string receivedData = Encoding.UTF8.GetString(readBuffer, 0, bytesRead);
                            buffer.Append(receivedData);
                            
                            // 检查是否接收到完整的响应（以\r\n结尾）
                            string currentData = buffer.ToString();
                            if (currentData.Contains("\r\n"))
                            {
                                return currentData.Trim();
                            }
                        }
                    }
                    
                    await Task.Delay(10, cts.Token);
                }
                
                return buffer.Length > 0 ? buffer.ToString().Trim() : null;
            }
            catch (OperationCanceledException)
            {
                OnErrorOccurred("串口读取超时", null, "Read");
                return null;
            }
            catch (Exception ex)
            {
                OnErrorOccurred("串口读取异常", ex, "Read");
                return null;
            }
        }

        #endregion

        #region 事件处理

        /// <summary>
        /// 串口数据接收事件处理
        /// </summary>
        private void OnSerialDataReceived(object sender, SerialDataReceivedEventArgs e)
        {
            // 使用安全的事件处理，防止异常影响主流程
            SafeExecute(() =>
            {
                if (_serialPort == null || !_serialPort.IsOpen || _disposed)
                    return;
                
                lock (_receiveLock)
                {
                    // 这里可以处理异步接收到的数据
                    // 对于主动读取的场景，数据会在ReadFromSerialPortAsync中处理
                    // 这里主要处理设备主动发送的数据
                    
                    if (_serialPort.BytesToRead > 0)
                    {
                        var buffer = new byte[_serialPort.BytesToRead];
                        int bytesRead = _serialPort.Read(buffer, 0, buffer.Length);
                        
                        if (bytesRead > 0)
                        {
                            string receivedData = Encoding.UTF8.GetString(buffer, 0, bytesRead);
                            
                            // 触发数据接收事件
                            OnDataReceived(-1, receivedData, buffer);
                        }
                    }
                }
            }, "SerialDataReceived");
        }
        
        /// <summary>
        /// 串口错误事件处理
        /// </summary>
        private void OnSerialErrorReceived(object sender, SerialErrorReceivedEventArgs e)
        {
            // 使用安全的事件处理，防止异常影响主流程
            SafeExecute(() =>
            {
                if (_disposed)
                    return;

                string errorMessage;
                string errorType = "SerialError";
                string suggestion = "";
                
                switch (e.EventType)
                {
                    case SerialError.RXOver:
                        errorMessage = "输入缓冲区溢出 (RXOver) - 接收数据速度超过处理速度";
                        errorType = "RXOver";
                        suggestion = "建议：增加接收缓冲区大小或优化数据处理速度";
                        break;
                    case SerialError.Overrun:
                        errorMessage = "字符缓冲区溢出 (Overrun) - 硬件缓冲区溢出";
                        errorType = "Overrun";
                        suggestion = "建议：检查波特率设置，降低数据传输速度或启用流控制";
                        break;
                    case SerialError.RXParity:
                        errorMessage = "奇偶校验错误 (RXParity) - 数据传输中出现校验错误";
                        errorType = "RXParity";
                        suggestion = "建议：检查奇偶校验设置，确认设备端配置一致，检查线路质量";
                        break;
                    case SerialError.Frame:
                        errorMessage = "帧错误 (Frame) - 数据帧格式错误";
                        errorType = "Frame";
                        suggestion = "建议：检查波特率、数据位、停止位设置，确认与设备端一致";
                        break;
                    case SerialError.TXFull:
                        errorMessage = "输出缓冲区已满 (TXFull) - 发送缓冲区溢出";
                        errorType = "TXFull";
                        suggestion = "建议：增加发送缓冲区大小，检查设备响应速度，启用流控制";
                        break;
                    default:
                        errorMessage = $"未知串口错误: {e.EventType}";
                        errorType = "Unknown";
                        suggestion = "建议：检查串口连接和设备状态";
                        break;
                }
                
                // 记录详细的错误信息
                string detailedMessage = $"{errorMessage}。{suggestion}";
                if (_config != null)
                {
                    detailedMessage += $" 当前配置：{_config.PortName}, {_config.BaudRate}bps, {_config.DataBits}N{(int)_config.StopBits}";
                }
                
                OnErrorOccurred(detailedMessage, null, errorType);
                
                // 对于严重错误，考虑自动重连
                if (e.EventType == SerialError.Frame || e.EventType == SerialError.RXParity)
                {
                    _ = SafeExecuteAsync(async () =>
                    {
                        await Task.Delay(1000); // 等待1秒后尝试重连
                        if (!IsConnected && !_disposed)
                        {
                            OnErrorOccurred("检测到严重串口错误，尝试自动重连", null, "AutoReconnect");
                            await ReconnectAsync();
                        }
                    }, "AutoReconnectAfterError");
                }
            }, "SerialErrorReceived");
        }

        #endregion

        #region 静态方法

        /// <summary>
        /// 获取可用串口列表
        /// </summary>
        /// <returns>可用串口名称数组</returns>
        public static string[] GetAvailablePorts()
        {
            try
            {
                return SerialPort.GetPortNames();
            }
            catch (Exception)
            {
                return new string[0];
            }
        }
        
        /// <summary>
        /// 获取串口详细信息和诊断
        /// </summary>
        /// <param name="portName">串口名称</param>
        /// <returns>串口诊断信息</returns>
        public static string GetPortDiagnostics(string portName)
        {
            var diagnostics = new StringBuilder();
            diagnostics.AppendLine($"串口诊断信息 - {portName}:");
            
            try
            {
                var availablePorts = GetAvailablePorts();
                
                if (availablePorts.Contains(portName))
                {
                    diagnostics.AppendLine("✓ 串口存在于系统中");
                    
                    // 尝试打开串口检查可用性
                    try
                    {
                        using (var testPort = new SerialPort(portName))
                        {
                            testPort.Open();
                            diagnostics.AppendLine("✓ 串口可以正常打开");
                            testPort.Close();
                        }
                    }
                    catch (UnauthorizedAccessException)
                    {
                        diagnostics.AppendLine("✗ 串口被其他程序占用");
                    }
                    catch (Exception ex)
                    {
                        diagnostics.AppendLine($"✗ 串口打开失败: {ex.Message}");
                    }
                }
                else
                {
                    diagnostics.AppendLine("✗ 串口不存在于系统中");
                }
                
                diagnostics.AppendLine($"系统可用串口: {string.Join(", ", availablePorts)}");
            }
            catch (Exception ex)
            {
                diagnostics.AppendLine($"诊断过程中发生错误: {ex.Message}");
            }
            
            return diagnostics.ToString();
        }
        
        /// <summary>
        /// 检查串口配置兼容性
        /// </summary>
        /// <param name="config">串口配置</param>
        /// <returns>兼容性检查结果</returns>
        public static string ValidateConfigCompatibility(SerialPortConfig config)
        {
            var issues = new List<string>();
            
            if (config == null)
            {
                return "配置对象为空";
            }
            
            // 检查波特率
            var standardBaudRates = new[] { 300, 600, 1200, 2400, 4800, 9600, 14400, 19200, 28800, 38400, 57600, 115200, 230400, 460800, 921600 };
            if (!standardBaudRates.Contains(config.BaudRate))
            {
                issues.Add($"非标准波特率: {config.BaudRate}，可能不被所有设备支持");
            }
            
            // 检查数据位
            if (config.DataBits < 5 || config.DataBits > 8)
            {
                issues.Add($"数据位设置异常: {config.DataBits}，标准范围为5-8位");
            }
            
            // 检查超时设置
            if (config.ReadTimeout < 100)
            {
                issues.Add($"读取超时过短: {config.ReadTimeout}ms，可能导致频繁超时");
            }
            
            if (config.WriteTimeout < 100)
            {
                issues.Add($"写入超时过短: {config.WriteTimeout}ms，可能导致写入失败");
            }
            
            // 检查缓冲区大小
            if (config.ReadBufferSize < 1024)
            {
                issues.Add($"接收缓冲区过小: {config.ReadBufferSize}字节，建议至少1024字节");
            }
            
            if (config.WriteBufferSize < 512)
            {
                issues.Add($"发送缓冲区过小: {config.WriteBufferSize}字节，建议至少512字节");
            }
            
            return issues.Count > 0 ? string.Join("\n", issues) : "配置检查通过";
        }
        
        /// <summary>
        /// 验证串口配置
        /// </summary>
        /// <param name="config">串口配置</param>
        /// <returns>验证结果</returns>
        public static bool ValidateSerialPortConfig(SerialPortConfig config)
        {
            if (config == null)
                return false;
            
            if (string.IsNullOrEmpty(config.PortName))
                return false;
            
            if (config.BaudRate <= 0)
                return false;
            
            if (config.DataBits < 5 || config.DataBits > 8)
                return false;
            
            if (config.ReadTimeout < 0 || config.WriteTimeout < 0)
                return false;
            
            if (config.ReadBufferSize <= 0 || config.WriteBufferSize <= 0)
                return false;
            
            return true;
        }
        
        /// <summary>
        /// 验证串口配置并提供详细信息
        /// </summary>
        /// <param name="config">串口配置</param>
        /// <param name="errorMessage">错误信息</param>
        /// <returns>验证结果</returns>
        public static bool ValidateSerialPortConfigDetailed(SerialPortConfig config, out string errorMessage)
        {
            errorMessage = string.Empty;
            
            if (!ValidateSerialPortConfig(config))
            {
                errorMessage = "基本配置验证失败";
                return false;
            }
            
            // 检查端口可用性
            var availablePorts = GetAvailablePorts();
            if (!availablePorts.Contains(config.PortName))
            {
                errorMessage = $"串口 {config.PortName} 不存在。{GetPortDiagnostics(config.PortName)}";
                return false;
            }
            
            // 检查配置兼容性
            var compatibilityIssues = ValidateConfigCompatibility(config);
            if (compatibilityIssues != "配置检查通过")
            {
                errorMessage = $"配置兼容性问题：\n{compatibilityIssues}";
                // 兼容性问题不阻止连接，只是警告
            }
            
            return true;
        }

        #endregion

        #region 事件订阅管理

        /// <summary>
        /// 在断开连接时清理事件订阅
        /// </summary>
        protected override void OnDisconnecting()
        {
            // 安全地取消串口事件订阅
            UnsubscribeSerialPortEvents();
            
            // 调用基类处理
            base.OnDisconnecting();
        }

        /// <summary>
        /// 在连接建立后设置事件订阅
        /// </summary>
        protected override void OnConnected()
        {
            // 确保事件订阅正确设置
            SubscribeSerialPortEvents();
            
            // 调用基类处理
            base.OnConnected();
        }

        /// <summary>
        /// 订阅串口事件
        /// </summary>
        private void SubscribeSerialPortEvents()
        {
            if (_serialPort != null)
            {
                try
                {
                    // 先取消订阅，避免重复订阅
                    UnsubscribeSerialPortEvents();
                    
                    // 重新订阅事件
                    _serialPort.DataReceived += OnSerialDataReceived;
                    _serialPort.ErrorReceived += OnSerialErrorReceived;
                }
                catch (Exception ex)
                {
                    OnErrorOccurred($"订阅串口事件异常: {ex.Message}", ex, "SubscribeSerialPortEvents");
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
            try
            {
                // 1. 取消读取操作和相关的CancellationTokenSource
                DisposeReadCancellationToken();
                
                // 2. 安全地取消串口事件订阅
                UnsubscribeSerialPortEvents();
                
                // 3. 释放串口资源
                DisposeSerialPort();
                
                // 4. 清理其他资源
                CleanupSerialPortResources();
            }
            catch (Exception ex)
            {
                OnErrorOccurred($"SerialPortProtocol托管资源释放异常: {ex.Message}", ex, "DisposeSerialPort");
            }

            // 调用基类的资源释放
            base.DisposeManagedResources();
        }

        /// <summary>
        /// 释放读取取消令牌
        /// </summary>
        private void DisposeReadCancellationToken()
        {
            if (_readCancellationTokenSource != null)
            {
                try
                {
                    if (!_readCancellationTokenSource.IsCancellationRequested)
                    {
                        _readCancellationTokenSource.Cancel();
                    }
                }
                catch (ObjectDisposedException)
                {
                    // 已经被释放，忽略
                }
                catch (Exception ex)
                {
                    OnErrorOccurred($"取消读取操作异常: {ex.Message}", ex, "CancelRead");
                }

                try
                {
                    _readCancellationTokenSource.Dispose();
                }
                catch (ObjectDisposedException)
                {
                    // 已经被释放，忽略
                }
                catch (Exception ex)
                {
                    OnErrorOccurred($"释放读取取消令牌异常: {ex.Message}", ex, "DisposeReadToken");
                }
                finally
                {
                    _readCancellationTokenSource = null;
                }
            }
        }

        /// <summary>
        /// 安全地取消串口事件订阅
        /// </summary>
        private void UnsubscribeSerialPortEvents()
        {
            if (_serialPort != null)
            {
                try
                {
                    _serialPort.DataReceived -= OnSerialDataReceived;
                }
                catch (Exception ex)
                {
                    OnErrorOccurred($"取消DataReceived事件订阅异常: {ex.Message}", ex, "UnsubscribeEvents");
                }

                try
                {
                    _serialPort.ErrorReceived -= OnSerialErrorReceived;
                }
                catch (Exception ex)
                {
                    OnErrorOccurred($"取消ErrorReceived事件订阅异常: {ex.Message}", ex, "UnsubscribeEvents");
                }
            }
        }

        /// <summary>
        /// 安全地释放串口资源
        /// </summary>
        private void DisposeSerialPort()
        {
            if (_serialPort != null)
            {
                try
                {
                    // 先关闭串口
                    if (_serialPort.IsOpen)
                    {
                        _serialPort.Close();
                    }
                }
                catch (InvalidOperationException ex)
                {
                    OnErrorOccurred($"关闭串口异常: {ex.Message}", ex, "CloseSerialPort");
                }
                catch (UnauthorizedAccessException ex)
                {
                    OnErrorOccurred($"串口访问权限异常: {ex.Message}", ex, "CloseSerialPort");
                }
                catch (Exception ex)
                {
                    OnErrorOccurred($"关闭串口时发生未知异常: {ex.Message}", ex, "CloseSerialPort");
                }

                try
                {
                    // 释放串口对象
                    _serialPort.Dispose();
                }
                catch (ObjectDisposedException)
                {
                    // 已经被释放，忽略
                }
                catch (Exception ex)
                {
                    OnErrorOccurred($"释放串口对象异常: {ex.Message}", ex, "DisposeSerialPortObject");
                }
                finally
                {
                    _serialPort = null;
                }
            }
        }

        /// <summary>
        /// 清理串口协议特定的资源
        /// </summary>
        private void CleanupSerialPortResources()
        {
            // 清理配置对象
            _config = null;
            
            // 注意：_receiveLock 是 object 类型，不需要显式释放
            // 它会被垃圾回收器自动处理
        }

        /// <summary>
        /// 析构函数 - 确保资源释放
        /// </summary>
        ~SerialPortProtocol()
        {
            Dispose(false);
        }

        #endregion
    }
}