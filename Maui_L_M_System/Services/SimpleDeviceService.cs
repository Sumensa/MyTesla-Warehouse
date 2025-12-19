using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using DB_Core.Models.Interfaces.Services;
using DB_Core.Models.Interfaces.Repositories;
using DB_Core.Models.Models;
using DB_Core.Models.Enums;
using DB_Core.Models.DTOs;
using System.Text.Json;

namespace Maui_L_M_System.Services
{
    /// <summary>
    /// 简化的设备管理服务实现（不包含权限检查）
    /// </summary>
    public class SimpleDeviceService : IDeviceService
    {
        private readonly IDeviceRepository _deviceRepository;
        private readonly IDataPointRepository _dataPointRepository;

        public SimpleDeviceService(
            IDeviceRepository deviceRepository,
            IDataPointRepository dataPointRepository)
        {
            _deviceRepository = deviceRepository ?? throw new ArgumentNullException(nameof(deviceRepository));
            _dataPointRepository = dataPointRepository ?? throw new ArgumentNullException(nameof(dataPointRepository));
        }

        /// <summary>
        /// 获取所有设备
        /// </summary>
        public async Task<IEnumerable<DeviceModels>> GetAllDevicesAsync()
        {
            return await _deviceRepository.GetAllAsync();
        }

        /// <summary>
        /// 根据ID获取设备
        /// </summary>
        public async Task<DeviceModels> GetDeviceByIdAsync(int id)
        {
            if (id <= 0)
                throw new ArgumentException("设备ID必须大于0", nameof(id));

            return await _deviceRepository.GetByIdAsync(id);
        }

        /// <summary>
        /// 创建设备
        /// </summary>
        public async Task<int> CreateDeviceAsync(DeviceModels device)
        {
            // 验证设备信息
            await ValidateDeviceAsync(device, isUpdate: false);

            // 设置默认状态
            device.Status = DeviceStatus.Offline;
            device.CreatedAt = DateTime.UtcNow;
            device.UpdatedAt = DateTime.UtcNow;
            device.IsDeleted = false;

            return await _deviceRepository.AddAsync(device);
        }

        /// <summary>
        /// 更新设备
        /// </summary>
        public async Task<bool> UpdateDeviceAsync(DeviceModels device)
        {
            if (device.Id <= 0)
                throw new ArgumentException("设备ID必须大于0", nameof(device.Id));

            // 检查设备是否存在
            var existingDevice = await _deviceRepository.GetByIdAsync(device.Id);
            if (existingDevice == null)
                throw new InvalidOperationException($"设备ID {device.Id} 不存在");

            // 验证设备信息
            await ValidateDeviceAsync(device, isUpdate: true);

            // 保留创建时间，更新修改时间
            device.CreatedAt = existingDevice.CreatedAt;
            device.UpdatedAt = DateTime.UtcNow;

            return await _deviceRepository.UpdateAsync(device);
        }

        /// <summary>
        /// 删除设备
        /// </summary>
        public async Task<bool> DeleteDeviceAsync(int id)
        {
            if (id <= 0)
                throw new ArgumentException("设备ID必须大于0", nameof(id));

            // 检查设备是否存在
            var device = await _deviceRepository.GetByIdAsync(id);
            if (device == null)
                throw new InvalidOperationException($"设备ID {id} 不存在");

            // 检查设备状态
            if (device.Status == DeviceStatus.Online)
            {
                throw new InvalidOperationException($"设备 '{device.Name}' 当前在线，无法删除。请先断开连接。");
            }

            // 删除相关的数据点
            await _dataPointRepository.DeleteByDeviceIdAsync(id);

            // 删除设备
            return await _deviceRepository.DeleteAsync(id);
        }

        /// <summary>
        /// 获取设备的数据点
        /// </summary>
        public async Task<IEnumerable<DataPoint>> GetDeviceDataPointsAsync(int deviceId)
        {
            if (deviceId <= 0)
                throw new ArgumentException("设备ID必须大于0", nameof(deviceId));

            // 检查设备是否存在
            var device = await _deviceRepository.GetByIdAsync(deviceId);
            if (device == null)
                throw new InvalidOperationException($"设备ID {deviceId} 不存在");

            return await _dataPointRepository.GetDataPointsByDeviceIdAsync(deviceId);
        }

        /// <summary>
        /// 根据ID获取数据点
        /// </summary>
        public async Task<DataPoint> GetDataPointByIdAsync(int id)
        {
            if (id <= 0)
                throw new ArgumentException("数据点ID必须大于0", nameof(id));

            return await _dataPointRepository.GetByIdAsync(id);
        }

        /// <summary>
        /// 创建数据点
        /// </summary>
        public async Task<int> CreateDataPointAsync(DataPoint dataPoint)
        {
            // 验证数据点信息
            await ValidateDataPointAsync(dataPoint, isUpdate: false);

            // 设置创建和更新时间
            dataPoint.CreatedAt = DateTime.UtcNow;
            dataPoint.UpdatedAt = DateTime.UtcNow;

            return await _dataPointRepository.AddAsync(dataPoint);
        }

        /// <summary>
        /// 更新数据点
        /// </summary>
        public async Task<bool> UpdateDataPointAsync(DataPoint dataPoint)
        {
            if (dataPoint.Id <= 0)
                throw new ArgumentException("数据点ID必须大于0", nameof(dataPoint.Id));

            // 检查数据点是否存在
            var existingDataPoint = await _dataPointRepository.GetByIdAsync(dataPoint.Id);
            if (existingDataPoint == null)
                throw new InvalidOperationException($"数据点ID {dataPoint.Id} 不存在");

            // 验证数据点信息
            await ValidateDataPointAsync(dataPoint, isUpdate: true);

            // 保留创建时间，更新修改时间
            dataPoint.CreatedAt = existingDataPoint.CreatedAt;
            dataPoint.UpdatedAt = DateTime.UtcNow;

            return await _dataPointRepository.UpdateAsync(dataPoint);
        }

        /// <summary>
        /// 删除数据点
        /// </summary>
        public async Task<bool> DeleteDataPointAsync(int id)
        {
            if (id <= 0)
                throw new ArgumentException("数据点ID必须大于0", nameof(id));

            // 检查数据点是否存在
            var dataPoint = await _dataPointRepository.GetByIdAsync(id);
            if (dataPoint == null)
                throw new InvalidOperationException($"数据点ID {id} 不存在");

            return await _dataPointRepository.DeleteAsync(id);
        }

        /// <summary>
        /// 验证数据点地址格式
        /// </summary>
        public ValidationResult ValidateDataPointAddress(string protocolType, string address, DataType dataType)
        {
            if (string.IsNullOrWhiteSpace(protocolType))
                return new ValidationResult(false, "协议类型不能为空");

            if (string.IsNullOrWhiteSpace(address))
                return new ValidationResult(false, "地址不能为空");

            switch (protocolType.ToUpper())
            {
                case "MODBUSTCP":
                    return ValidateModbusTcpAddress(address, dataType);
                case "SERIALPORT":
                    return ValidateSerialPortAddress(address, dataType);
                case "CUSTOM":
                    return ValidateCustomAddress(address, dataType);
                default:
                    return new ValidationResult(false, $"不支持的协议类型: {protocolType}");
            }
        }

        /// <summary>
        /// 获取协议支持的数据类型
        /// </summary>
        public IEnumerable<DataType> GetSupportedDataTypes(string protocolType)
        {
            if (string.IsNullOrWhiteSpace(protocolType))
                return Enumerable.Empty<DataType>();

            switch (protocolType.ToUpper())
            {
                case "MODBUSTCP":
                    return new[] { DataType.Boolean, DataType.Int16, DataType.Int32, DataType.Float, DataType.Double };
                case "SERIALPORT":
                    return new[] { DataType.Boolean, DataType.Int16, DataType.Int32, DataType.Float, DataType.String };
                case "CUSTOM":
                    return (DataType[])Enum.GetValues(typeof(DataType));
                default:
                    return Enumerable.Empty<DataType>();
            }
        }

        /// <summary>
        /// 验证设备信息
        /// </summary>
        private async Task ValidateDeviceAsync(DeviceModels device, bool isUpdate)
        {
            if (device == null)
                throw new ArgumentNullException(nameof(device));

            // 验证必填字段
            if (string.IsNullOrWhiteSpace(device.Name))
                throw new ArgumentException("设备名称不能为空", nameof(device.Name));

            if (string.IsNullOrWhiteSpace(device.Model))
                throw new ArgumentException("设备型号不能为空", nameof(device.Model));

            if (string.IsNullOrWhiteSpace(device.SerialNumber))
                throw new ArgumentException("序列号不能为空", nameof(device.SerialNumber));

            if (string.IsNullOrWhiteSpace(device.ProtocolType))
                throw new ArgumentException("通信协议类型不能为空", nameof(device.ProtocolType));

            // 验证字段长度
            if (device.Name.Length > 100)
                throw new ArgumentException("设备名称长度不能超过100个字符", nameof(device.Name));

            if (device.Model.Length > 100)
                throw new ArgumentException("设备型号长度不能超过100个字符", nameof(device.Model));

            if (device.SerialNumber.Length > 50)
                throw new ArgumentException("序列号长度不能超过50个字符", nameof(device.SerialNumber));

            if (device.ProtocolType.Length > 50)
                throw new ArgumentException("通信协议类型长度不能超过50个字符", nameof(device.ProtocolType));

            if (!string.IsNullOrEmpty(device.Description) && device.Description.Length > 500)
                throw new ArgumentException("设备描述长度不能超过500个字符", nameof(device.Description));

            // 验证设备状态
            if (!Enum.IsDefined(typeof(DeviceStatus), device.Status))
                throw new ArgumentException("无效的设备状态", nameof(device.Status));

            // 验证连接配置JSON格式
            if (!string.IsNullOrWhiteSpace(device.ConnectionConfig))
            {
                try
                {
                    JsonDocument.Parse(device.ConnectionConfig);
                }
                catch (JsonException)
                {
                    throw new ArgumentException("连接配置必须是有效的JSON格式", nameof(device.ConnectionConfig));
                }
            }

            // 检查序列号唯一性
            var existingDevices = await _deviceRepository.GetAllAsync();
            var duplicateDevice = existingDevices.FirstOrDefault(d => d.SerialNumber == device.SerialNumber && (!isUpdate || d.Id != device.Id));
            
            if (duplicateDevice != null)
            {
                if (isUpdate)
                {
                    throw new InvalidOperationException($"序列号 '{device.SerialNumber}' 已被设备 '{duplicateDevice.Name}' 使用");
                }
                else
                {
                    throw new InvalidOperationException($"序列号 '{device.SerialNumber}' 已存在");
                }
            }

            // 验证协议类型（可以根据实际支持的协议进行扩展）
            var supportedProtocols = new[] { "ModbusTCP", "SerialPort", "Custom" };
            if (!supportedProtocols.Contains(device.ProtocolType))
            {
                throw new ArgumentException($"不支持的协议类型 '{device.ProtocolType}'。支持的协议类型：{string.Join(", ", supportedProtocols)}", nameof(device.ProtocolType));
            }
        }

        /// <summary>
        /// 验证数据点信息
        /// </summary>
        private async Task ValidateDataPointAsync(DataPoint dataPoint, bool isUpdate)
        {
            if (dataPoint == null)
                throw new ArgumentNullException(nameof(dataPoint));

            // 验证设备ID
            if (dataPoint.DeviceId <= 0)
                throw new ArgumentException("设备ID必须大于0", nameof(dataPoint.DeviceId));

            // 检查设备是否存在
            var device = await _deviceRepository.GetByIdAsync(dataPoint.DeviceId);
            if (device == null)
                throw new InvalidOperationException($"设备ID {dataPoint.DeviceId} 不存在");

            // 验证必填字段
            if (string.IsNullOrWhiteSpace(dataPoint.Name))
                throw new ArgumentException("数据点名称不能为空", nameof(dataPoint.Name));


            // 验证字段长度
            if (dataPoint.Name.Length > 100)
                throw new ArgumentException("数据点名称长度不能超过100个字符", nameof(dataPoint.Name));


            if (!string.IsNullOrEmpty(dataPoint.Unit) && dataPoint.Unit.Length > 20)
                throw new ArgumentException("单位长度不能超过20个字符", nameof(dataPoint.Unit));

            if (!string.IsNullOrEmpty(dataPoint.Description) && dataPoint.Description.Length > 500)
                throw new ArgumentException("数据点描述长度不能超过500个字符", nameof(dataPoint.Description));

            // 验证枚举值
            if (!Enum.IsDefined(typeof(DataType), dataPoint.DataType))
                throw new ArgumentException("无效的数据类型", nameof(dataPoint.DataType));

            if (!Enum.IsDefined(typeof(AccessType), dataPoint.AccessType))
                throw new ArgumentException("无效的访问类型", nameof(dataPoint.AccessType));

            // 检查地址在设备中的唯一性
            var excludeId = isUpdate ? dataPoint.Id : (int?)null;
            var isAddressUnique = await _dataPointRepository.IsAddressUniqueInDeviceAsync(dataPoint.DeviceId, dataPoint.Address, excludeId);
            if (!isAddressUnique)
            {
                throw new InvalidOperationException($"地址 '{dataPoint.Address}' 在设备中已存在");
            }
        }

        /// <summary>
        /// 验证ModbusTCP地址格式
        /// </summary>
        private ValidationResult ValidateModbusTcpAddress(string address, DataType dataType)
        {
            var parts = address.Split(':');
            if (parts.Length != 2)
                return new ValidationResult(false, "地址格式必须为 '功能码:地址'");

            if (!byte.TryParse(parts[0], out var functionCode))
                return new ValidationResult(false, "功能码必须是数字");

            if (!int.TryParse(parts[1], out var registerAddress) || registerAddress < 1 || registerAddress > 65535)
                return new ValidationResult(false, "寄存器地址必须在1-65535范围内");

            // 验证功能码和数据类型的兼容性
            switch (functionCode)
            {
                case 1: // 线圈
                case 2: // 离散输入
                    if (dataType != DataType.Boolean)
                        return new ValidationResult(false, "线圈和离散输入只支持Boolean数据类型");
                    break;
                case 3: // 保持寄存器
                case 4: // 输入寄存器
                    if (dataType == DataType.String)
                        return new ValidationResult(false, "寄存器不支持String数据类型");
                    break;
                default:
                    return new ValidationResult(false, "不支持的功能码，支持的功能码: 01, 02, 03, 04");
            }

            return new ValidationResult(true, "地址格式正确");
        }

        /// <summary>
        /// 验证串口地址格式
        /// </summary>
        private ValidationResult ValidateSerialPortAddress(string address, DataType dataType)
        {
            var parts = address.Split(':');
            if (parts.Length != 2)
                return new ValidationResult(false, "地址格式必须为 '命令:参数'");

            var command = parts[0].ToUpper();
            var parameter = parts[1];

            if (!new[] { "READ", "WRITE", "CMD" }.Contains(command))
                return new ValidationResult(false, "命令必须是 read, write 或 cmd");

            if (parameter.Length > 20)
                return new ValidationResult(false, "参数长度不能超过20个字符");

            if (!System.Text.RegularExpressions.Regex.IsMatch(parameter, @"^[a-zA-Z0-9_]+$"))
                return new ValidationResult(false, "参数只能包含字母、数字和下划线");

            return new ValidationResult(true, "地址格式正确");
        }

        /// <summary>
        /// 验证自定义协议地址格式
        /// </summary>
        private ValidationResult ValidateCustomAddress(string address, DataType dataType)
        {
            if (address.Length > 50)
                return new ValidationResult(false, "地址长度不能超过50个字符");

            return new ValidationResult(true, "地址格式正确");
        }
    }
}