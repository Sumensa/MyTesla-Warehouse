// 自定义验证特性（检查字符串是否在允许的列表中）
using System;
using System.ComponentModel.DataAnnotations;
using System.Linq;

public class StringInAttribute : ValidationAttribute
    {
        private readonly string[] _allowedValues;

        public StringInAttribute(params string[] allowedValues)
        {
            _allowedValues = allowedValues;
        }

        protected override ValidationResult IsValid(object value, ValidationContext validationContext)
        {
            if (value == null)
                return new ValidationResult(ErrorMessage ?? "值不能为空");
                
            if (!_allowedValues.Contains(value.ToString(), StringComparer.OrdinalIgnoreCase))
                return new ValidationResult(ErrorMessage ?? "不支持的值");
                
            return ValidationResult.Success;
        }
    } 