using System;

namespace Maui_L_M_System.Exceptions
{
    public class DataValidationException : Exception
    {
        public string FieldName { get; }
        
        public DataValidationException(string fieldName, string message) : base(message)
        {
            FieldName = fieldName ?? string.Empty;
        }
        
        public DataValidationException(string fieldName, string message, Exception innerException) : base(message, innerException)
        {
            FieldName = fieldName ?? string.Empty;
        }
    }
}