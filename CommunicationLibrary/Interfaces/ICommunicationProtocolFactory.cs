using System;
using System.Collections.Generic;

namespace CommunicationLibrary.Interfaces
{
    /// <summary>
    /// 通信协议工厂接口
    /// </summary>
    public interface ICommunicationProtocolFactory : IDisposable
    {
        /// <summary>
        /// 创建通信协议实例
        /// </summary>
        /// <param name="protocolType">协议类型</param>
        /// <returns>通信协议实例</returns>
        ICommunicationProtocol CreateProtocol(string protocolType);
        
        /// <summary>
        /// 获取所有支持的协议类型
        /// </summary>
        /// <returns>协议类型列表</returns>
        IEnumerable<string> GetSupportedProtocols();
        
        /// <summary>
        /// 检查是否支持指定协议
        /// </summary>
        /// <param name="protocolType">协议类型</param>
        /// <returns>是否支持</returns>
        bool IsProtocolSupported(string protocolType);
        
        /// <summary>
        /// 注册协议类型
        /// </summary>
        /// <typeparam name="T">协议实现类型</typeparam>
        /// <param name="protocolName">协议名称</param>
        void RegisterProtocol<T>(string protocolName) where T : class, ICommunicationProtocol;
    }
}