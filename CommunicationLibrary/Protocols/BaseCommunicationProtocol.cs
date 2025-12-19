using System;
using System.Threading;
using System.Threading.Tasks;
using System.Text;
using System.Text.Json;
using CommunicationLibrary.Enums;
using CommunicationLibrary.Interfaces;
using CommunicationLibrary.Results;
using CommunicationLibrary.Events;
using System.Collections.Generic;

namespace CommunicationLibrary.Protocols
{
    /// <summary>
    /// 通信协议基类，提供通用的重连逻辑、事件处理和资源管理
    /// </summary>
    public abstract class BaseCommunicationProtocol : ICommunicationProtocol
    {
        #region 字段和属性

        protected bool _disposed = false;
        protected readonly SemaphoreSlim _operationLock = new SemaphoreSlim(1, 1);
        protected CancellationTokenSource _cancellationTokenSource;
        
        /// <summary>
        /// 最大重连尝试次数
        /// </summary>
        protected int MaxReconnectAttempts { get; set; } = 3;
        
        /// <summary>
        /// 重连间隔（毫秒）
        /// </summary>
        protected int ReconnectInterval { get; set; } = 3000;

        /// <summary>
        /// 协议名称
        /// </summary>
        public abstract string ProtocolName { get; }
        
        /// <summary>
        /// 是否已连接
        /// </summary>
        public virtual bool IsConnected { get; protected set; }

        #endregion

        #region 事件

        /// <summary>
        /// 数据接收事件
        /// </summary>
        public event EventHandler<DataReceivedEventArgs> DataReceived;
        
        /// <summary>
        /// 连接状态变化事件
        /// </summary>
        public event EventHandler<ConnectionStatusChangedEventArgs> ConnectionStatusChanged;
        
        /// <summary>
        /// 通信错误事件
        /// </summary>
        public event EventHandler<CommunicationErrorEventArgs> ErrorOccurred;

        #endregion

        #region 构造函数

        /// <summary>
        /// 构造函数
        /// </summary>
        protected BaseCommunicationProtocol()
        {
            _cancellationTokenSource = new CancellationTokenSource();
        }

        #endregion

        #region 抽象方法

        /// <summary>
        /// 初始化协议
        /// </summary>
        /// <param name="connectionConfig">连接配置</param>
        /// <returns>初始化结果</returns>
        public abstract Task<bool> InitializeAsync(string connectionConfig);
        
        /// <summary>
        /// 连接设备
        /// </summary>
        /// <returns>连接结果</returns>
        public abstract Task<bool> ConnectAsync();
        
        /// <summary>
        /// 断开连接
        /// </summary>
        /// <returns>断开结果</returns>
        public abstract Task DisconnectAsync();
        
        /// <summary>
        /// 读取数据
        /// </summary>
        /// <param name="address">地址</param>
        /// <param name="dataType">数据类型</param>
        /// <returns>读取结果</returns>
        public abstract Task<ReadResult> ReadAsync(int address, DataType dataType);
        
        /// <summary>
        /// 写入数据
        /// </summary>
        /// <param name="address">地址</param>
        /// <param name="value">数据值</param>
        /// <param name="dataType">数据类型</param>
        /// <returns>写入结果</returns>
        public abstract Task<WriteResult> WriteAsync(int address, object value, DataType dataType);

        #endregion

        #region 通用重连实现

        /// <summary>
        /// 重新连接
        /// </summary>
        /// <returns>重连结果</returns>
        public virtual async Task<bool> ReconnectAsync()
        {
            if (_disposed)
            {
                OnErrorOccurred("协议已释放，无法重连", null, "ObjectDisposed");
                return false;
            }

            await _operationLock.WaitAsync(_cancellationTokenSource.Token);
            try
            {
                // 先断开现有连接（包括清理事件订阅）
                if (IsConnected)
                {
                    await DisconnectAsync();
                }

                // 尝试重连
                for (int attempt = 1; attempt <= MaxReconnectAttempts; attempt++)
                {
                    try
                    {
                        OnConnectionStatusChanged(false, $"重连尝试 {attempt}/{MaxReconnectAttempts}");
                        
                        bool connected = await ConnectAsync();
                        if (connected)
                        {
                            OnConnectionStatusChanged(true, $"重连成功，尝试次数: {attempt}");
                            return true;
                        }
                    }
                    catch (Exception ex)
                    {
                        OnErrorOccurred($"重连尝试 {attempt} 失败: {ex.Message}", ex, "ReconnectFailed");
                    }

                    // 如果不是最后一次尝试，等待重连间隔
                    if (attempt < MaxReconnectAttempts)
                    {
                        await Task.Delay(ReconnectInterval, _cancellationTokenSource.Token);
                    }
                }

                OnErrorOccurred($"重连失败，已尝试 {MaxReconnectAttempts} 次", null, "ReconnectExhausted");
                return false;
            }
            catch (OperationCanceledException)
            {
                OnErrorOccurred("重连操作被取消", null, "OperationCancelled");
                return false;
            }
            finally
            {
                _operationLock.Release();
            }
        }

        /// <summary>
        /// 在断开连接时清理事件订阅（子类可重写以添加特定的清理逻辑）
        /// </summary>
        protected virtual void OnDisconnecting()
        {
            // 子类可以重写此方法来清理特定的事件订阅
            // 例如：取消对底层通信组件的事件订阅
        }

        /// <summary>
        /// 在连接建立后设置事件订阅（子类可重写以添加特定的订阅逻辑）
        /// </summary>
        protected virtual void OnConnected()
        {
            // 子类可以重写此方法来设置特定的事件订阅
            // 例如：订阅底层通信组件的事件
        }

        #endregion

        #region 事件触发方法

        /// <summary>
        /// 触发数据接收事件
        /// </summary>
        /// <param name="address">地址</param>
        /// <param name="value">数据值</param>
        /// <param name="rawData">原始数据</param>
        protected virtual void OnDataReceived(int address, object value, byte[] rawData = null)
        {
            SafeInvokeEvent(() =>
            {
                DataReceived?.Invoke(this, new DataReceivedEventArgs(address, value, rawData));
            }, "DataReceived", $"地址: {address}, 值: {value}");
        }
        
        /// <summary>
        /// 触发连接状态变化事件
        /// </summary>
        /// <param name="isConnected">是否已连接</param>
        /// <param name="reason">状态变化原因</param>
        protected virtual void OnConnectionStatusChanged(bool isConnected, string reason = "")
        {
            IsConnected = isConnected;
            SafeInvokeEvent(() =>
            {
                ConnectionStatusChanged?.Invoke(this, new ConnectionStatusChangedEventArgs(isConnected, reason));
            }, "ConnectionStatusChanged", $"连接状态: {isConnected}, 原因: {reason}");
        }
        
        /// <summary>
        /// 触发错误事件
        /// </summary>
        /// <param name="errorMessage">错误消息</param>
        /// <param name="exception">异常对象</param>
        /// <param name="errorType">错误类型</param>
        protected virtual void OnErrorOccurred(string errorMessage, Exception exception = null, string errorType = "")
        {
            SafeInvokeEvent(() =>
            {
                ErrorOccurred?.Invoke(this, new CommunicationErrorEventArgs(errorMessage, exception, errorType));
            }, "ErrorOccurred", errorMessage, suppressErrorReporting: true);
        }

        /// <summary>
        /// 安全地调用事件，防止事件处理异常影响主流程
        /// </summary>
        /// <param name="eventInvocation">事件调用委托</param>
        /// <param name="eventName">事件名称</param>
        /// <param name="eventDetails">事件详情</param>
        /// <param name="suppressErrorReporting">是否抑制错误报告（避免递归）</param>
        protected virtual void SafeInvokeEvent(Action eventInvocation, string eventName, string eventDetails = "", bool suppressErrorReporting = false)
        {
            if (_disposed)
                return;

            try
            {
                eventInvocation?.Invoke();
            }
            catch (Exception ex)
            {
                // 记录事件处理异常，但不影响主流程
                var errorMessage = $"事件 {eventName} 处理异常: {ex.Message}";
                if (!string.IsNullOrEmpty(eventDetails))
                {
                    errorMessage += $" (事件详情: {eventDetails})";
                }

                if (!suppressErrorReporting)
                {
                    // 避免在错误事件处理中再次触发错误事件（递归）
                    try
                    {
                        ErrorOccurred?.Invoke(this, new CommunicationErrorEventArgs(errorMessage, ex, "EventHandlerException"));
                    }
                    catch
                    {
                        // 如果错误事件处理也失败，就完全忽略，避免无限递归
                    }
                }
            }
        }

        /// <summary>
        /// 安全地调用异步事件
        /// </summary>
        /// <param name="asyncEventInvocation">异步事件调用委托</param>
        /// <param name="eventName">事件名称</param>
        /// <param name="eventDetails">事件详情</param>
        /// <returns>事件调用任务</returns>
        protected virtual async Task SafeInvokeEventAsync(Func<Task> asyncEventInvocation, string eventName, string eventDetails = "")
        {
            if (_disposed)
                return;

            try
            {
                if (asyncEventInvocation != null)
                {
                    await asyncEventInvocation();
                }
            }
            catch (Exception ex)
            {
                var errorMessage = $"异步事件 {eventName} 处理异常: {ex.Message}";
                if (!string.IsNullOrEmpty(eventDetails))
                {
                    errorMessage += $" (事件详情: {eventDetails})";
                }

                // 异步触发错误事件，避免阻塞
                _ = Task.Run(() =>
                {
                    try
                    {
                        OnErrorOccurred(errorMessage, ex, "AsyncEventHandlerException");
                    }
                    catch
                    {
                        // 忽略
                    }
                });
            }
        }

        #endregion

        #region 数据类型验证和转换

        /// <summary>
        /// 验证数据类型和值的匹配性
        /// </summary>
        /// <param name="value">数据值</param>
        /// <param name="dataType">数据类型</param>
        /// <returns>验证结果</returns>
        protected virtual bool ValidateDataTypeAndValue(object value, DataType dataType)
        {
            if (value == null)
                return false;

            try
            {
                switch (dataType)
                {
                    case DataType.Boolean:
                        return value is bool || bool.TryParse(value.ToString(), out _);
                    
                    case DataType.Int16:
                        return value is short || short.TryParse(value.ToString(), out _);
                    
                    case DataType.Int32:
                        return value is int || int.TryParse(value.ToString(), out _);
                    
                    case DataType.Float:
                        return value is float || float.TryParse(value.ToString(), out _);
                    
                    case DataType.Double:
                        return value is double || double.TryParse(value.ToString(), out _);
                    
                    case DataType.String:
                        return true; // 任何对象都可以转换为字符串
                    
                    default:
                        return false;
                }
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// 转换寄存器数据到指定类型的值
        /// </summary>
        /// <param name="registerData">寄存器数据</param>
        /// <param name="dataType">目标数据类型</param>
        /// <returns>转换后的值</returns>
        protected virtual object ConvertRegisterDataToValue(byte[] registerData, DataType dataType)
        {
            if (registerData == null || registerData.Length == 0)
                throw new ArgumentException("寄存器数据不能为空");

            try
            {
                switch (dataType)
                {
                    case DataType.Boolean:
                        return registerData[registerData.Length - 1] != 0;
                    
                    case DataType.Int16:
                        if (registerData.Length < 2)
                            throw new ArgumentException("Int16类型需要至少2字节数据");
                        return BitConverter.ToInt16(registerData, 0);
                    
                    case DataType.Int32:
                        if (registerData.Length < 4)
                            throw new ArgumentException("Int32类型需要至少4字节数据");
                        return BitConverter.ToInt32(registerData, 0);
                    
                    case DataType.Float:
                        if (registerData.Length < 4)
                            throw new ArgumentException("Float类型需要至少4字节数据");
                        return BitConverter.ToSingle(registerData, 0);
                    
                    case DataType.Double:
                        if (registerData.Length < 8)
                            throw new ArgumentException("Double类型需要至少8字节数据");
                        return BitConverter.ToDouble(registerData, 0);
                    
                    case DataType.String:
                        return Encoding.UTF8.GetString(registerData).TrimEnd('\0');
                    
                    default:
                        throw new NotSupportedException($"不支持的数据类型: {dataType}");
                }
            }
            catch (Exception ex)
            {
                OnErrorOccurred($"数据转换失败: {ex.Message}", ex, "DataConversionError");
                throw;
            }
        }

        /// <summary>
        /// 转换值到寄存器数据
        /// </summary>
        /// <param name="value">数据值</param>
        /// <param name="dataType">数据类型</param>
        /// <returns>寄存器数据</returns>
        protected virtual byte[] ConvertValueToRegisterData(object value, DataType dataType)
        {
            if (value == null)
                throw new ArgumentNullException(nameof(value));

            if (!ValidateDataTypeAndValue(value, dataType))
                throw new ArgumentException($"值 {value} 与数据类型 {dataType} 不匹配");

            try
            {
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
                        return Encoding.UTF8.GetBytes(stringValue);
                    
                    default:
                        throw new NotSupportedException($"不支持的数据类型: {dataType}");
                }
            }
            catch (Exception ex)
            {
                OnErrorOccurred($"值转换失败: {ex.Message}", ex, "ValueConversionError");
                throw;
            }
        }

        #endregion

        #region 资源管理

        /// <summary>
        /// 释放资源
        /// </summary>
        public virtual void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        /// <summary>
        /// 释放资源的具体实现
        /// </summary>
        /// <param name="disposing">是否正在释放托管资源</param>
        protected virtual void Dispose(bool disposing)
        {
            if (_disposed)
                return;

            if (disposing)
            {
                try
                {
                    // 1. 取消所有正在进行的操作
                    if (_cancellationTokenSource != null && !_cancellationTokenSource.IsCancellationRequested)
                    {
                        _cancellationTokenSource.Cancel();
                    }
                    
                    // 2. 断开连接（使用超时避免无限等待）
                    if (IsConnected)
                    {
                        try
                        {
                            var disconnectTask = DisconnectAsync();
                            if (!disconnectTask.Wait(TimeSpan.FromSeconds(5)))
                            {
                                // 超时后强制标记为未连接
                                IsConnected = false;
                            }
                        }
                        catch (AggregateException ex)
                        {
                            // 记录断开连接时的异常，但不阻止释放过程
                            foreach (var innerEx in ex.InnerExceptions)
                            {
                                OnErrorOccurred($"断开连接异常: {innerEx.Message}", innerEx, "DisposeDisconnect");
                            }
                        }
                        catch (Exception ex)
                        {
                            OnErrorOccurred($"断开连接异常: {ex.Message}", ex, "DisposeDisconnect");
                        }
                    }
                    
                    // 3. 清理事件订阅（防止内存泄漏）
                    ClearEventSubscriptions();
                    
                    // 4. 释放同步原语和其他托管资源
                    DisposeManagedResources();
                }
                catch (Exception ex)
                {
                    // 在释放过程中发生异常，记录但不抛出
                    try
                    {
                        OnErrorOccurred($"资源释放异常: {ex.Message}", ex, "DisposeException");
                    }
                    catch
                    {
                        // 如果连错误报告都失败了，就忽略，避免在Dispose中抛出异常
                    }
                }
                finally
                {
                    _disposed = true;
                }
            }
            
            // 释放非托管资源（如果有的话）
            DisposeUnmanagedResources();
        }

        /// <summary>
        /// 清理事件订阅
        /// </summary>
        protected virtual void ClearEventSubscriptions()
        {
            try
            {
                // 安全地清理每个事件订阅
                ClearEventSubscription(ref DataReceived, "DataReceived");
                ClearEventSubscription(ref ConnectionStatusChanged, "ConnectionStatusChanged");
                ClearEventSubscription(ref ErrorOccurred, "ErrorOccurred");
            }
            catch (Exception ex)
            {
                // 记录异常但不抛出
                try
                {
                    OnErrorOccurred($"清理事件订阅异常: {ex.Message}", ex, "ClearEvents");
                }
                catch
                {
                    // 忽略
                }
            }
        }

        /// <summary>
        /// 安全地清理单个事件订阅
        /// </summary>
        /// <typeparam name="T">事件参数类型</typeparam>
        /// <param name="eventHandler">事件处理器引用</param>
        /// <param name="eventName">事件名称</param>
        protected virtual void ClearEventSubscription<T>(ref EventHandler<T> eventHandler, string eventName) where T : EventArgs
        {
            try
            {
                if (eventHandler != null)
                {
                    // 获取所有订阅者
                    var invocationList = eventHandler.GetInvocationList();
                    
                    // 逐个移除订阅者
                    foreach (var handler in invocationList)
                    {
                        try
                        {
                            eventHandler -= (EventHandler<T>)handler;
                        }
                        catch (Exception ex)
                        {
                            // 记录移除特定订阅者时的异常
                            OnErrorOccurred($"移除事件 {eventName} 的订阅者异常: {ex.Message}", ex, "RemoveEventSubscriber");
                        }
                    }
                    
                    // 最后确保事件为null
                    eventHandler = null;
                }
            }
            catch (Exception ex)
            {
                // 记录清理特定事件时的异常
                OnErrorOccurred($"清理事件 {eventName} 订阅异常: {ex.Message}", ex, "ClearEventSubscription");
                
                // 强制设为null
                try
                {
                    eventHandler = null;
                }
                catch
                {
                    // 忽略
                }
            }
        }

        /// <summary>
        /// 获取事件订阅者数量（用于诊断）
        /// </summary>
        /// <returns>事件订阅信息</returns>
        protected virtual Dictionary<string, int> GetEventSubscriberCounts()
        {
            var counts = new Dictionary<string, int>();
            
            try
            {
                counts["DataReceived"] = DataReceived?.GetInvocationList()?.Length ?? 0;
                counts["ConnectionStatusChanged"] = ConnectionStatusChanged?.GetInvocationList()?.Length ?? 0;
                counts["ErrorOccurred"] = ErrorOccurred?.GetInvocationList()?.Length ?? 0;
            }
            catch (Exception ex)
            {
                OnErrorOccurred($"获取事件订阅者数量异常: {ex.Message}", ex, "GetEventSubscriberCounts");
            }
            
            return counts;
        }

        /// <summary>
        /// 检查是否有事件订阅者（用于内存泄漏检测）
        /// </summary>
        /// <returns>是否有订阅者</returns>
        protected virtual bool HasEventSubscribers()
        {
            try
            {
                return (DataReceived?.GetInvocationList()?.Length ?? 0) > 0 ||
                       (ConnectionStatusChanged?.GetInvocationList()?.Length ?? 0) > 0 ||
                       (ErrorOccurred?.GetInvocationList()?.Length ?? 0) > 0;
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// 释放托管资源
        /// </summary>
        protected virtual void DisposeManagedResources()
        {
            try
            {
                // 释放SemaphoreSlim
                if (_operationLock != null)
                {
                    try
                    {
                        _operationLock.Dispose();
                    }
                    catch (ObjectDisposedException)
                    {
                        // 已经被释放，忽略
                    }
                }
                
                // 释放CancellationTokenSource
                if (_cancellationTokenSource != null)
                {
                    try
                    {
                        _cancellationTokenSource.Dispose();
                    }
                    catch (ObjectDisposedException)
                    {
                        // 已经被释放，忽略
                    }
                }
            }
            catch (Exception ex)
            {
                try
                {
                    OnErrorOccurred($"释放托管资源异常: {ex.Message}", ex, "DisposeManagedResources");
                }
                catch
                {
                    // 忽略
                }
            }
        }

        /// <summary>
        /// 释放非托管资源（子类可重写）
        /// </summary>
        protected virtual void DisposeUnmanagedResources()
        {
            // 基类没有非托管资源，子类可以重写此方法
        }

        /// <summary>
        /// 析构函数 - 确保资源释放
        /// </summary>
        ~BaseCommunicationProtocol()
        {
            Dispose(false);
        }

        /// <summary>
        /// 检查对象是否已释放
        /// </summary>
        protected void ThrowIfDisposed()
        {
            if (_disposed)
            {
                throw new ObjectDisposedException(GetType().Name, "通信协议对象已被释放");
            }
        }

        /// <summary>
        /// 安全地执行可能抛出ObjectDisposedException的操作
        /// </summary>
        /// <param name="action">要执行的操作</param>
        /// <param name="operationName">操作名称（用于错误报告）</param>
        /// <returns>操作是否成功执行</returns>
        protected bool SafeExecute(Action action, string operationName = "")
        {
            if (_disposed)
                return false;

            try
            {
                action?.Invoke();
                return true;
            }
            catch (ObjectDisposedException)
            {
                // 对象已释放，返回false
                return false;
            }
            catch (Exception ex)
            {
                OnErrorOccurred($"执行操作失败 {operationName}: {ex.Message}", ex, "SafeExecute");
                return false;
            }
        }

        /// <summary>
        /// 安全地执行异步操作
        /// </summary>
        /// <param name="asyncAction">要执行的异步操作</param>
        /// <param name="operationName">操作名称（用于错误报告）</param>
        /// <returns>操作是否成功执行</returns>
        protected async Task<bool> SafeExecuteAsync(Func<Task> asyncAction, string operationName = "")
        {
            if (_disposed)
                return false;

            try
            {
                if (asyncAction != null)
                {
                    await asyncAction();
                }
                return true;
            }
            catch (ObjectDisposedException)
            {
                // 对象已释放，返回false
                return false;
            }
            catch (Exception ex)
            {
                OnErrorOccurred($"执行异步操作失败 {operationName}: {ex.Message}", ex, "SafeExecuteAsync");
                return false;
            }
        }

        #endregion
    }
}