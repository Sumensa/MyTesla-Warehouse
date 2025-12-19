using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Extensions.DependencyInjection;
using CommunicationLibrary.Interfaces;
using CommunicationLibrary.Protocols;

namespace CommunicationLibrary.Factories
{
    /// <summary>
    /// 通信协议工厂实现
    /// </summary>
    public class CommunicationProtocolFactory : ICommunicationProtocolFactory, IDisposable
    {
        #region 字段和属性

        private readonly IServiceProvider _serviceProvider;
        private readonly Dictionary<string, Type> _protocolTypes = new Dictionary<string, Type>(StringComparer.OrdinalIgnoreCase);

        #endregion

        #region 构造函数

        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="serviceProvider">服务提供者</param>
        public CommunicationProtocolFactory(IServiceProvider serviceProvider)
        {
            _serviceProvider = serviceProvider ?? throw new ArgumentNullException(nameof(serviceProvider));
            RegisterDefaultProtocols();
        }

        #endregion

        #region ICommunicationProtocolFactory 实现

        /// <summary>
        /// 创建通信协议实例
        /// </summary>
        /// <param name="protocolType">协议类型</param>
        /// <returns>通信协议实例</returns>
        public ICommunicationProtocol CreateProtocol(string protocolType)
        {
            ThrowIfDisposed();

            if (string.IsNullOrWhiteSpace(protocolType))
                throw new ArgumentException("协议类型不能为空", nameof(protocolType));

            if (!_protocolTypes.TryGetValue(protocolType, out Type type))
            {
                var supportedProtocols = string.Join(", ", GetSupportedProtocols());
                throw new NotSupportedException($"不支持的协议类型: {protocolType}。支持的协议: {supportedProtocols}");
            }

            try
            {
                // 尝试从依赖注入容器获取实例
                var protocol = _serviceProvider.GetService(type) as ICommunicationProtocol;
                
                if (protocol == null)
                {
                    // 如果依赖注入容器中没有注册，尝试直接创建实例
                    protocol = Activator.CreateInstance(type) as ICommunicationProtocol;
                }

                if (protocol == null)
                {
                    throw new InvalidOperationException($"无法创建协议实例: {protocolType}");
                }

                return protocol;
            }
            catch (Exception ex) when (!(ex is NotSupportedException))
            {
                throw new InvalidOperationException($"创建协议实例失败: {protocolType}. 错误: {ex.Message}", ex);
            }
        }

        /// <summary>
        /// 获取所有支持的协议类型
        /// </summary>
        /// <returns>协议类型列表</returns>
        public IEnumerable<string> GetSupportedProtocols()
        {
            ThrowIfDisposed();
            return _protocolTypes.Keys.ToList();
        }

        /// <summary>
        /// 检查是否支持指定协议
        /// </summary>
        /// <param name="protocolType">协议类型</param>
        /// <returns>是否支持</returns>
        public bool IsProtocolSupported(string protocolType)
        {
            if (_disposed)
                return false;

            if (string.IsNullOrWhiteSpace(protocolType))
                return false;

            return _protocolTypes.ContainsKey(protocolType);
        }

        /// <summary>
        /// 注册协议类型
        /// </summary>
        /// <typeparam name="T">协议实现类型</typeparam>
        /// <param name="protocolName">协议名称</param>
        public void RegisterProtocol<T>(string protocolName) where T : class, ICommunicationProtocol
        {
            ThrowIfDisposed();

            if (string.IsNullOrWhiteSpace(protocolName))
                throw new ArgumentException("协议名称不能为空", nameof(protocolName));

            var protocolType = typeof(T);
            
            // 验证类型是否实现了ICommunicationProtocol接口
            if (!typeof(ICommunicationProtocol).IsAssignableFrom(protocolType))
            {
                throw new ArgumentException($"类型 {protocolType.Name} 必须实现 ICommunicationProtocol 接口", nameof(T));
            }

            // 验证类型是否可以实例化
            if (protocolType.IsAbstract || protocolType.IsInterface)
            {
                throw new ArgumentException($"类型 {protocolType.Name} 不能是抽象类或接口", nameof(T));
            }

            // 检查是否有无参构造函数或可以通过依赖注入创建
            var hasParameterlessConstructor = protocolType.GetConstructor(Type.EmptyTypes) != null;
            var canBeCreatedByDI = _serviceProvider.GetService(protocolType) != null;

            if (!hasParameterlessConstructor && !canBeCreatedByDI)
            {
                throw new ArgumentException($"类型 {protocolType.Name} 必须有无参构造函数或在依赖注入容器中注册", nameof(T));
            }

            _protocolTypes[protocolName] = protocolType;
        }

        #endregion

        #region 私有方法

        /// <summary>
        /// 注册默认协议
        /// </summary>
        private void RegisterDefaultProtocols()
        {
            try
            {
                // 注册ModbusTCP协议
                RegisterProtocol<Protocols.ModbusTcpProtocol>("ModbusTCP");
                
                // 注册串口协议
                RegisterProtocol<Protocols.SerialPortProtocol>("SerialPort");
                
                // 注册全双工Socket协议
                RegisterProtocol<Protocols.DuplexSocketProtocol>("DuplexSocket");
            }
            catch (Exception)
            {
                // 如果注册失败，继续执行，但不抛出异常
                // 这样可以确保工厂仍然可以工作，即使某些协议不可用
            }
        }

        #endregion

        #region 扩展方法

        /// <summary>
        /// 批量注册协议
        /// </summary>
        /// <param name="protocolMappings">协议名称和类型的映射</param>
        public void RegisterProtocols(Dictionary<string, Type> protocolMappings)
        {
            if (protocolMappings == null)
                throw new ArgumentNullException(nameof(protocolMappings));

            foreach (var mapping in protocolMappings)
            {
                if (string.IsNullOrWhiteSpace(mapping.Key))
                    continue;

                if (mapping.Value == null)
                    continue;

                if (!typeof(ICommunicationProtocol).IsAssignableFrom(mapping.Value))
                    continue;

                _protocolTypes[mapping.Key] = mapping.Value;
            }
        }

        /// <summary>
        /// 取消注册协议
        /// </summary>
        /// <param name="protocolName">协议名称</param>
        /// <returns>是否成功取消注册</returns>
        public bool UnregisterProtocol(string protocolName)
        {
            if (string.IsNullOrWhiteSpace(protocolName))
                return false;

            return _protocolTypes.Remove(protocolName);
        }

        /// <summary>
        /// 获取协议类型信息
        /// </summary>
        /// <param name="protocolName">协议名称</param>
        /// <returns>协议类型，如果不存在返回null</returns>
        public Type GetProtocolType(string protocolName)
        {
            if (string.IsNullOrWhiteSpace(protocolName))
                return null;

            _protocolTypes.TryGetValue(protocolName, out Type type);
            return type;
        }

        /// <summary>
        /// 清除所有注册的协议
        /// </summary>
        public void ClearProtocols()
        {
            _protocolTypes.Clear();
        }

        /// <summary>
        /// 获取协议注册信息
        /// </summary>
        /// <returns>协议名称和类型的字典</returns>
        public Dictionary<string, Type> GetProtocolRegistrations()
        {
            return new Dictionary<string, Type>(_protocolTypes);
        }

        #endregion

        #region IDisposable 实现

        private bool _disposed = false;

        /// <summary>
        /// 释放资源
        /// </summary>
        public void Dispose()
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
            if (!_disposed && disposing)
            {
                try
                {
                    // 清理协议类型注册表
                    _protocolTypes?.Clear();
                }
                catch (Exception)
                {
                    // 忽略清理过程中的异常
                }
                finally
                {
                    _disposed = true;
                }
            }
        }

        /// <summary>
        /// 析构函数
        /// </summary>
        ~CommunicationProtocolFactory()
        {
            Dispose(false);
        }

        /// <summary>
        /// 检查对象是否已释放
        /// </summary>
        private void ThrowIfDisposed()
        {
            if (_disposed)
            {
                throw new ObjectDisposedException(nameof(CommunicationProtocolFactory), "通信协议工厂已被释放");
            }
        }

        #endregion
    }
}