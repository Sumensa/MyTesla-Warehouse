using System;

namespace Maui_L_M_System.Exceptions
{
    public class CommunicationException : Exception
    {
        public string ProtocolName { get; }
        
        public CommunicationException(string protocolName, string message) : base(message)
        {
            ProtocolName = protocolName ?? string.Empty;
        }
        
        public CommunicationException(string protocolName, string message, Exception innerException) : base(message, innerException)
        {
            ProtocolName = protocolName ?? string.Empty;
        }
    }
}