using CommunicationLibrary.Factories;
using CommunicationLibrary.Interfaces;
using System;

namespace Maui_L_M_System.Services
{
    /// <summary>
    /// 通信服务工厂类
    /// </summary>
    public interface ICommunicationServiceFactory
    {
        /// <summary>
        /// 创建通信服务
        /// </summary>
        /// <param name="protocolType">协议类型</param>
        /// <returns>通信服务实例</returns>
        ICommunicationService CreateCommunicationService(string protocolType);

        /// <summary>
        /// 获取支持的协议类型
        /// </summary>
        /// <returns>支持的协议类型数组</returns>
        string[] GetSupportedProtocolTypes();
    }

    /// <summary>
    /// 通信服务工厂实现类
    /// </summary>
    public class CommunicationServiceFactory : ICommunicationServiceFactory
    {
        private readonly ICommunicationProtocolFactory _protocolFactory;

        public CommunicationServiceFactory(ICommunicationProtocolFactory protocolFactory)
        {
            _protocolFactory = protocolFactory;
        }

        /// <summary>
        /// 创建通信服务
        /// </summary>
        /// <param name="protocolType">协议类型</param>
        /// <returns>通信服务实例</returns>
        public ICommunicationService CreateCommunicationService(string protocolType)
        {
            return protocolType?.ToUpper() switch
            {
                "MODBUSTCP" => new ModbusTcpCommunicationService(_protocolFactory),
                "MODBUSRTU" => new ModbusRtuCommunicationService(),
                "SERIALPORT" => new SerialPortCommunicationService(),
                "CUSTOM" => new CustomCommunicationService(),
                _ => throw new NotSupportedException($"不支持的协议类型: {protocolType}")
            };
        }

        /// <summary>
        /// 获取支持的协议类型
        /// </summary>
        /// <returns>支持的协议类型数组</returns>
        public string[] GetSupportedProtocolTypes()
        {
            return new[] { "ModbusTCP", "ModbusRTU", "SerialPort", "Custom" };
        }
    }
}