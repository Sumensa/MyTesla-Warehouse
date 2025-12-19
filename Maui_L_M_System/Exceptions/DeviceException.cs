using System;

namespace Maui_L_M_System.Exceptions
{
    public class DeviceException : Exception
    {
        public int DeviceId { get; }
        
        public DeviceException(int deviceId, string message) : base(message)
        {
            DeviceId = deviceId;
        }
        
        public DeviceException(int deviceId, string message, Exception innerException) : base(message, innerException)
        {
            DeviceId = deviceId;
        }
    }
}