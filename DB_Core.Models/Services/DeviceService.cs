using DB_Core.Models.Attributes;
using DB_Core.Models.DTOs;

using DB_Core.Models.Enums;
using DB_Core.Models.Interfaces.Repositories;
using DB_Core.Models.Interfaces.Services;
using DB_Core.Models.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;

namespace DB_Core.Models.Services
{
    /// <summary>
    /// 设备管理服务实现
    /// </summary>
    public class DeviceService : BasePermissionService, IDeviceService
    {
        private readonly IDeviceRepository _deviceRepository;
        private readonly IDataPointRepository _dataPointRepository;
        private readonly IMonitoringService _monitoringService;

        public DeviceService(
            IDeviceRepository deviceRepository,
            IDataPointRepository dataPointRepository,
            IPermissionInterceptorService permissionInterceptor,
            IPermissionContextService permissionContext,
            IMonitoringService monitoringService = null)
            : base(permissionInterceptor, permissionContext)
        {
            _deviceRepository = deviceRepository ?? throw new ArgumentNullException(nameof(deviceRepository));
            _dataPointRepository = dataPointRepository ?? throw new ArgumentNullException(nameof(dataPointRepository));
            _monitoringService = monitoringService;
        }

        /// <summary>
        /// 获取所有设备
        /// </summary>
        /// <returns>设备列表</returns>
        [RequirePermission("Device", "View", Description = "查看设备列表")]
        public async Task<IEnumerable<DeviceModels>> GetAllDevicesAsync()
        {
            await CheckPermissionAsync();
            return await _deviceRepository.GetAllAsync();
        }

        /// <summary>
        /// 根据ID获取设备
        /// </summary>
        /// <param name="id">设备ID</param>
        /// <returns>设备信息</returns>
        [RequirePermission("Device", "View", Description = "查看设备详情")]
        public async Task<DeviceModels> GetDeviceByIdAsync(int id)
        {
            await CheckPermissionAsync();
            
            if (id <= 0)
                throw new ArgumentException("设备ID必须大于0", nameof(id));

            return await _deviceRepository.GetByIdAsync(id);
        }

        /// <summary>
        /// 创建设备
        /// </summary>
        /// <param name="device">设备信息</param>
        /// <returns>创建的设备ID</returns>
        [RequirePermission("Device", "Create", Description = "创建新设备")]
        public async Task<int> CreateDeviceAsync(DeviceModels device)
        {
            await CheckPermissionAsync();
            
            // 验证设备信息
            await ValidateDeviceAsync(device, isUpdate: false);

            // 设置默认状态
            device.Status = DeviceStatus.Offline;
            device.CreatedAt = DateTime.UtcNow;
            device.UpdatedAt = DateTime.UtcNow;

            return await _deviceRepository.AddAsync(device);
        }

        /// <summary>
        /// 更新设备
        /// </summary>
        /// <param name="device">设备信息</param>
        /// <returns>更新结果</returns>
        [RequirePermission("Device", "Edit", Description = "编辑设备信息")]
        public async Task<bool> UpdateDeviceAsync(DeviceModels device)
        {
            await CheckPermissionAsync();
            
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
        /// <param name="id">设备ID</param>
        /// <returns>删除结果</returns>
        [RequirePermission("Device", "Delete", Description = "删除设备")]
        public async Task<bool> DeleteDeviceAsync(int id)
        {
            await CheckPermissionAsync();
            
            if (id <= 0)
                throw new ArgumentException("设备ID必须大于0", nameof(id));

            // 检查设备是否存在
            var device = await _deviceRepository.GetByIdAsync(id);
            if (device == null)
                throw new InvalidOperationException($"设备ID {id} 不存在");

            // 安全检查：检查设备是否正在连接中
            if (_monitoringService != null)
            {
                var isMonitoring = await _monitoringService.IsMonitoringAsync(id);
                if (isMonitoring)
                {
                    throw new InvalidOperationException($"设备 '{device.Name}' 正在监控中，无法删除。请先停止监控。");
                }
            }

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
        /// <param name="deviceId">设备ID</param>
        /// <returns>数据点列表</returns>
        [RequirePermission("DataPoint", "View", Description = "查看数据点配置")]
        public async Task<IEnumerable<DataPoint>> GetDeviceDataPointsAsync(int deviceId)
        {
            await CheckPermissionAsync();
            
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
        /// <param name="id">数据点ID</param>
        /// <returns>数据点信息</returns>
        [RequirePermission("DataPoint", "View", Description = "查看数据点配置")]
        public async Task<DataPoint> GetDataPointByIdAsync(int id)
        {
            await CheckPermissionAsync();
            
            if (id <= 0)
                throw new ArgumentException("数据点ID必须大于0", nameof(id));

            return await _dataPointRepository.GetByIdAsync(id);
        }

        /// <summary>
        /// 创建数据点
        /// </summary>
        /// <param name="dataPoint">数据点信息</param>
        /// <returns>创建的数据点ID</returns>
        [RequirePermission("DataPoint", "Create", Description = "创建数据点")]
        public async Task<int> CreateDataPointAsync(DataPoint dataPoint)
        {
            await CheckPermissionAsync();
            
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
        /// <param name="dataPoint">数据点信息</param>
        /// <returns>更新结果</returns>
        [RequirePermission("DataPoint", "Edit", Description = "编辑数据点配置")]
        public async Task<bool> UpdateDataPointAsync(DataPoint dataPoint)
        {
            await CheckPermissionAsync();
            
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
        /// <param name="id">数据点ID</param>
        /// <returns>删除结果</returns>
        [RequirePermission("DataPoint", "Delete", Description = "删除数据点")]
        public async Task<bool> DeleteDataPointAsync(int id)
        {
            await CheckPermissionAsync();
            
            if (id <= 0)
                throw new ArgumentException("数据点ID必须大于0", nameof(id));

            // 检查数据点是否存在
            var dataPoint = await _dataPointRepository.GetByIdAsync(id);
            if (dataPoint == null)
                throw new InvalidOperationException($"数据点ID {id} 不存在");

            return await _dataPointRepository.DeleteAsync(id);
        }

        /// <summary>
        /// 根据协议类型获取数据点配置模板
        /// </summary>
        /// <param name="protocolType">协议类型</param>
        /// <returns>数据点配置模板</returns>
        public DataPointConfigTemplate GetDataPointConfigTemplate(string protocolType)
        {
            if (string.IsNullOrWhiteSpace(protocolType))
                throw new ArgumentException("协议类型不能为空", nameof(protocolType));

            switch (protocolType.ToUpper())
            {
                case "MODBUSTCP":
                    return GetModbusTcpDataPointTemplate();
                case "SERIALPORT":
                    return GetSerialPortDataPointTemplate();
                case "CUSTOM":
                    return GetCustomDataPointTemplate();
                default:
                    throw new ArgumentException($"不支持的协议类型: {protocolType}", nameof(protocolType));
            }
        }

        /// <summary>
        /// 验证数据点地址格式
        /// </summary>
        /// <param name="protocolType">协议类型</param>
        /// <param name="address">地址</param>
        /// <param name="dataType">数据类型</param>
        /// <returns>验证结果</returns>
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
        /// <param name="protocolType">协议类型</param>
        /// <returns>支持的数据类型列表</returns>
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
        /// 批量创建数据点
        /// </summary>
        /// <param name="deviceId">设备ID</param>
        /// <param name="dataPoints">数据点列表</param>
        /// <returns>创建结果</returns>
        public async Task<BatchCreateResult> BatchCreateDataPointsAsync(int deviceId, IEnumerable<DataPoint> dataPoints)
        {
            if (deviceId <= 0)
                throw new ArgumentException("设备ID必须大于0", nameof(deviceId));

            if (dataPoints == null || !dataPoints.Any())
                throw new ArgumentException("数据点列表不能为空", nameof(dataPoints));

            // 检查设备是否存在
            var device = await _deviceRepository.GetByIdAsync(deviceId);
            if (device == null)
                throw new InvalidOperationException($"设备ID {deviceId} 不存在");

            var result = new BatchCreateResult();
            var createdIds = new List<int>();

            foreach (var dataPoint in dataPoints)
            {
                try
                {
                    dataPoint.DeviceId = deviceId;
                    await ValidateDataPointAsync(dataPoint, isUpdate: false);
                    
                    dataPoint.CreatedAt = DateTime.UtcNow;
                    dataPoint.UpdatedAt = DateTime.UtcNow;
                    
                    var id = await _dataPointRepository.AddAsync(dataPoint);
                    createdIds.Add(id);
                    result.SuccessCount++;
                }
                catch (Exception ex)
                {
                    result.Errors.Add(new BatchCreateError
                    {
                        DataPointName = dataPoint.Name,
                        Address = dataPoint.Address,
                        ErrorMessage = ex.Message
                    });
                    result.FailureCount++;
                }
            }

            result.CreatedIds = createdIds;
            return result;
        }

        /// <summary>
        /// 验证设备信息
        /// </summary>
        /// <param name="device">设备信息</param>
        /// <param name="isUpdate">是否为更新操作</param>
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
            var existsBySerialNumber = await _deviceRepository.ExistsBySerialNumberAsync(device.SerialNumber);
            if (existsBySerialNumber)
            {
                // 如果是更新操作，需要排除当前设备
                if (isUpdate)
                {
                    var existingDevices = await _deviceRepository.GetAllAsync();
                    var duplicateDevice = existingDevices.FirstOrDefault(d => d.SerialNumber == device.SerialNumber && d.Id != device.Id);
                    if (duplicateDevice != null)
                    {
                        throw new InvalidOperationException($"序列号 '{device.SerialNumber}' 已被设备 '{duplicateDevice.Name}' 使用");
                    }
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
        /// <param name="dataPoint">数据点信息</param>
        /// <param name="isUpdate">是否为更新操作</param>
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

        #region Protocol-Specific Data Point Configuration

        /// <summary>
        /// 获取ModbusTCP数据点配置模板
        /// </summary>
        private DataPointConfigTemplate GetModbusTcpDataPointTemplate()
        {
            return new DataPointConfigTemplate
            {
                ProtocolType = "ModbusTCP",
                AddressFormat = "功能码:地址 (例如: 03:40001, 01:00001, 04:30001)",
                AddressExamples = new[]
                {
                    "03:40001 - 保持寄存器，地址40001",
                    "04:30001 - 输入寄存器，地址30001", 
                    "01:00001 - 线圈，地址00001",
                    "02:10001 - 离散输入，地址10001"
                },
                SupportedDataTypes = new[] { DataType.Boolean, DataType.Int16, DataType.Int32, DataType.Float, DataType.Double },
                ValidationRules = new[]
                {
                    "地址格式必须为 '功能码:地址'",
                    "功能码支持: 01(线圈), 02(离散输入), 03(保持寄存器), 04(输入寄存器)",
                    "地址范围: 1-65535",
                    "线圈和离散输入只支持Boolean类型",
                    "寄存器支持Int16, Int32, Float, Double类型"
                },
                DefaultAccessType = AccessType.ReadWrite,
                ConfigurationFields = new[]
                {
                    new ConfigurationField { Name = "FunctionCode", DisplayName = "功能码", Type = "select", Options = new[] { "01", "02", "03", "04" } },
                    new ConfigurationField { Name = "Address", DisplayName = "寄存器地址", Type = "number", Min = 1, Max = 65535 },
                    new ConfigurationField { Name = "DataType", DisplayName = "数据类型", Type = "select" },
                    new ConfigurationField { Name = "AccessType", DisplayName = "访问类型", Type = "select" }
                }
            };
        }

        /// <summary>
        /// 获取串口数据点配置模板
        /// </summary>
        private DataPointConfigTemplate GetSerialPortDataPointTemplate()
        {
            return new DataPointConfigTemplate
            {
                ProtocolType = "SerialPort",
                AddressFormat = "命令:参数 (例如: READ:TEMP, WRITE:VALVE01)",
                AddressExamples = new[]
                {
                    "READ:TEMP - 读取温度",
                    "READ:PRESSURE - 读取压力",
                    "WRITE:VALVE01 - 控制阀门1",
                    "CMD:STATUS - 查询状态"
                },
                SupportedDataTypes = new[] { DataType.Boolean, DataType.Int16, DataType.Int32, DataType.Float, DataType.String },
                ValidationRules = new[]
                {
                    "地址格式必须为 '命令:参数'",
                    "命令支持: READ(读取), WRITE(写入), CMD(命令)",
                    "参数长度不超过20个字符",
                    "参数只能包含字母、数字和下划线"
                },
                DefaultAccessType = AccessType.ReadOnly,
                ConfigurationFields = new[]
                {
                    new ConfigurationField { Name = "Command", DisplayName = "命令", Type = "select", Options = new[] { "READ", "WRITE", "CMD" } },
                    new ConfigurationField { Name = "Parameter", DisplayName = "参数", Type = "text", MaxLength = 20 },
                    new ConfigurationField { Name = "DataType", DisplayName = "数据类型", Type = "select" },
                    new ConfigurationField { Name = "AccessType", DisplayName = "访问类型", Type = "select" }
                }
            };
        }

        /// <summary>
        /// 获取自定义协议数据点配置模板
        /// </summary>
        private DataPointConfigTemplate GetCustomDataPointTemplate()
        {
            return new DataPointConfigTemplate
            {
                ProtocolType = "Custom",
                AddressFormat = "自定义地址格式",
                AddressExamples = new[]
                {
                    "根据具体协议定义地址格式"
                },
                SupportedDataTypes = (DataType[])Enum.GetValues(typeof(DataType)),
                ValidationRules = new[]
                {
                    "地址格式由具体协议实现定义",
                    "地址长度不超过50个字符"
                },
                DefaultAccessType = AccessType.ReadWrite,
                ConfigurationFields = new[]
                {
                    new ConfigurationField { Name = "Address", DisplayName = "地址", Type = "text", MaxLength = 50 },
                    new ConfigurationField { Name = "DataType", DisplayName = "数据类型", Type = "select" },
                    new ConfigurationField { Name = "AccessType", DisplayName = "访问类型", Type = "select" }
                }
            };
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
                return new ValidationResult(false, "命令必须是 READ, write 或 cmd");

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

        #endregion
    }
}