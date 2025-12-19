using DB_Core.Models.Models;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Maui_L_M_System.ViewModels
{

    /// <summary>
    /// 设备监控状态
    /// </summary>
    public class DeviceMonitoringState
    {
        public bool IsMonitoring { get; set; }
        public bool IsConnected { get; set; }
        public DateTime? MonitoringStartTime { get; set; }
        public DateTime LastUpdateTime { get; set; }
        public ObservableCollection<ExtendedRealTimeDataItem> RealTimeData { get; set; } = new();
        public ObservableCollection<Alert> Alerts { get; set; } = new();
    }
}
