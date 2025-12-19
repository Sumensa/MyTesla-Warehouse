using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Maui_L_M_System.Global
{
    public class CoreAction
    {
        /// <summary>
        /// 调用数据更新加载
        /// </summary>
       public static Action MonitoringViewModelLoadDevicesAsync { get; set; }
        /// <summary>
        /// 强制刷新集合视图
        /// </summary>
        public static Action ReferenceCollectionView { get; set; }
    }
}
