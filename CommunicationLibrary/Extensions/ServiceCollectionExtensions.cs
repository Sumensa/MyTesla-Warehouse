using System;
using System.Collections.Generic;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using CommunicationLibrary.Interfaces;
using CommunicationLibrary.Factories;
using CommunicationLibrary.Protocols;
using CommunicationLibrary.Configuration;
using CommunicationLibrary.Helper;

namespace CommunicationLibrary.Extensions
{
    /// <summary>
    /// 服务集合扩展方法
    /// </summary>
    public static class ServiceCollectionExtensions
    {
        /// <summary>
        /// 添加通信服务
        /// </summary>
        /// <param name="services">服务集合</param>
        /// <returns>服务集合</returns>
        public static IServiceCollection AddCommunicationServices(this IServiceCollection services)
        {
            // 注册工厂为单例
            services.AddSingleton<ICommunicationProtocolFactory, CommunicationProtocolFactory>();
            
            // 注册协议实现为瞬态服务
            services.AddTransient<ModbusTcpProtocol>();
            services.AddTransient<SerialPortProtocol>();
            
            // 注册ClientModbusTCP为瞬态服务，支持依赖注入
            services.AddTransient<ClientModbusTCP>();
            
            return services;
        }

        /// <summary>
        /// 添加通信服务并配置协议
        /// </summary>
        /// <param name="services">服务集合</param>
        /// <param name="configureProtocols">协议配置委托</param>
        /// <returns>服务集合</returns>
        public static IServiceCollection AddCommunicationServices(
            this IServiceCollection services, 
            Action<ICommunicationProtocolFactory> configureProtocols)
        {
            services.AddCommunicationServices();
            
            // 如果提供了配置委托，在服务构建后执行配置
            if (configureProtocols != null)
            {
                services.AddSingleton(configureProtocols);
            }
            
            return services;
        }

        /// <summary>
        /// 添加通信服务并支持配置参数注入
        /// </summary>
        /// <param name="services">服务集合</param>
        /// <param name="configuration">配置对象</param>
        /// <returns>服务集合</returns>
        public static IServiceCollection AddCommunicationServices(
            this IServiceCollection services,
            IConfiguration configuration)
        {
            // 添加基础通信服务
            services.AddCommunicationServices();
            
            // 配置ModbusTCP默认参数
            services.Configure<ModbusTcpConfig>(configuration.GetSection("Communication:ModbusTcp"));
            
            // 配置串口默认参数
            services.Configure<SerialPortConfig>(configuration.GetSection("Communication:SerialPort"));
            
            return services;
        }

        /// <summary>
        /// 添加通信服务并支持完整配置
        /// </summary>
        /// <param name="services">服务集合</param>
        /// <param name="configuration">配置对象</param>
        /// <param name="configureProtocols">协议配置委托</param>
        /// <returns>服务集合</returns>
        public static IServiceCollection AddCommunicationServices(
            this IServiceCollection services,
            IConfiguration configuration,
            Action<ICommunicationProtocolFactory> configureProtocols)
        {
            // 添加带配置的通信服务
            services.AddCommunicationServices(configuration);
            
            // 应用协议配置
            if (configureProtocols != null)
            {
                services.AddSingleton(configureProtocols);
            }
            
            return services;
        }

        /// <summary>
        /// 注册自定义协议
        /// </summary>
        /// <typeparam name="T">协议实现类型</typeparam>
        /// <param name="services">服务集合</param>
        /// <param name="protocolName">协议名称</param>
        /// <param name="serviceLifetime">服务生命周期</param>
        /// <returns>服务集合</returns>
        public static IServiceCollection AddCommunicationProtocol<T>(
            this IServiceCollection services,
            string protocolName,
            ServiceLifetime serviceLifetime = ServiceLifetime.Transient)
            where T : class, ICommunicationProtocol
        {
            if (string.IsNullOrWhiteSpace(protocolName))
                throw new ArgumentException("协议名称不能为空", nameof(protocolName));

            // 根据生命周期注册协议实现
            switch (serviceLifetime)
            {
                case ServiceLifetime.Singleton:
                    services.AddSingleton<T>();
                    break;
                case ServiceLifetime.Scoped:
                    services.AddScoped<T>();
                    break;
                case ServiceLifetime.Transient:
                default:
                    services.AddTransient<T>();
                    break;
            }

            // 注册协议映射信息
            services.AddSingleton(new ProtocolRegistration(protocolName, typeof(T)));

            return services;
        }

        /// <summary>
        /// 批量注册协议
        /// </summary>
        /// <param name="services">服务集合</param>
        /// <param name="protocolMappings">协议映射字典</param>
        /// <param name="serviceLifetime">服务生命周期</param>
        /// <returns>服务集合</returns>
        public static IServiceCollection AddCommunicationProtocols(
            this IServiceCollection services,
            Dictionary<string, Type> protocolMappings,
            ServiceLifetime serviceLifetime = ServiceLifetime.Transient)
        {
            if (protocolMappings == null)
                throw new ArgumentNullException(nameof(protocolMappings));

            foreach (var mapping in protocolMappings)
            {
                if (string.IsNullOrWhiteSpace(mapping.Key) || mapping.Value == null)
                    continue;

                if (!typeof(ICommunicationProtocol).IsAssignableFrom(mapping.Value))
                    continue;

                // 根据生命周期注册服务
                switch (serviceLifetime)
                {
                    case ServiceLifetime.Singleton:
                        services.AddSingleton(mapping.Value);
                        break;
                    case ServiceLifetime.Scoped:
                        services.AddScoped(mapping.Value);
                        break;
                    case ServiceLifetime.Transient:
                    default:
                        services.AddTransient(mapping.Value);
                        break;
                }

                // 注册协议映射信息
                services.AddSingleton(new ProtocolRegistration(mapping.Key, mapping.Value));
            }

            return services;
        }

        /// <summary>
        /// 配置通信服务选项
        /// </summary>
        /// <param name="services">服务集合</param>
        /// <param name="configureOptions">选项配置委托</param>
        /// <returns>服务集合</returns>
        public static IServiceCollection ConfigureCommunicationOptions(
            this IServiceCollection services,
            Action<CommunicationOptions> configureOptions)
        {
            if (configureOptions == null)
                throw new ArgumentNullException(nameof(configureOptions));

            services.Configure(configureOptions);
            return services;
        }

        /// <summary>
        /// 添加通信服务的健康检查
        /// </summary>
        /// <param name="services">服务集合</param>
        /// <returns>服务集合</returns>
        public static IServiceCollection AddCommunicationHealthChecks(this IServiceCollection services)
        {
            // 这里可以添加健康检查相关的服务注册
            // 例如检查协议连接状态、工厂可用性等
            return services;
        }
    }

    /// <summary>
    /// 协议注册信息
    /// </summary>
    public class ProtocolRegistration
    {
        public string Name { get; }
        public Type Type { get; }

        public ProtocolRegistration(string name, Type type)
        {
            Name = name ?? throw new ArgumentNullException(nameof(name));
            Type = type ?? throw new ArgumentNullException(nameof(type));
        }
    }

    /// <summary>
    /// 通信服务选项
    /// </summary>
    public class CommunicationOptions
    {
        /// <summary>
        /// 默认协议类型
        /// </summary>
        public string DefaultProtocol { get; set; } = "ModbusTCP";

        /// <summary>
        /// 默认超时时间（毫秒）
        /// </summary>
        public int DefaultTimeout { get; set; } = 5000;

        /// <summary>
        /// 最大重连尝试次数
        /// </summary>
        public int MaxReconnectAttempts { get; set; } = 3;

        /// <summary>
        /// 重连间隔时间（毫秒）
        /// </summary>
        public int ReconnectInterval { get; set; } = 3000;

        /// <summary>
        /// 是否启用自动重连
        /// </summary>
        public bool EnableAutoReconnect { get; set; } = true;

        /// <summary>
        /// 是否启用详细日志
        /// </summary>
        public bool EnableVerboseLogging { get; set; } = false;
    }
}