using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using DB_Core.Models.Enums;
using DB_Core.Models.DTOs;

namespace Maui_L_M_System.Services
{
    /// <summary>
    /// 通信服务接口
    /// </summary>
    public interface ICommunicationService
    {
        /// <summary>
        /// 连接设备
        /// </summary>
        /// <param name="connectionConfig">连接配置</param>
        /// <param name="protocolType">协议类型</param>
        /// <returns>连接是否成功</returns>
        Task<bool> ConnectAsync(string connectionConfig, string protocolType);

        /// <summary>
        /// 断开连接
        /// </summary>
        /// <returns>断开是否成功</returns>
        Task<bool> DisconnectAsync();

        /// <summary>
        /// 检查连接状态
        /// </summary>
        /// <returns>是否已连接</returns>
        bool IsConnected();

        /// <summary>
        /// 读取数据点值
        /// </summary>
        /// <param name="address">数据点地址</param>
        /// <param name="dataType">数据类型</param>
        /// <returns>读取的值</returns>
        Task<object> ReadValueAsync(string address, DataType dataType);

        /// <summary>
        /// 写入数据点值
        /// </summary>
        /// <param name="address">数据点地址</param>
        /// <param name="value">要写入的值</param>
        /// <param name="dataType">数据类型</param>
        /// <returns>写入是否成功</returns>
        Task<bool> WriteValueAsync(string address, object value, DataType dataType);

        /// <summary>
        /// 批量读取数据点值
        /// </summary>
        /// <param name="addresses">数据点地址列表</param>
        /// <param name="dataTypes">数据类型列表</param>
        /// <returns>读取的值字典</returns>
        Task<Dictionary<string, object>> ReadMultipleValuesAsync(List<string> addresses, List<DataType> dataTypes);

        /// <summary>
        /// 验证地址格式
        /// </summary>
        /// <param name="address">地址</param>
        /// <param name="dataType">数据类型</param>
        /// <returns>验证结果</returns>
        ValidationResult ValidateAddress(string address, DataType dataType);

        /// <summary>
        /// 获取支持的数据类型
        /// </summary>
        /// <returns>支持的数据类型列表</returns>
        IEnumerable<DataType> GetSupportedDataTypes();
    }
}