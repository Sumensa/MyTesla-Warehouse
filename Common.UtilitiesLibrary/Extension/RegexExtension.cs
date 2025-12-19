using System.Text.RegularExpressions;

namespace Common.UtilitiesLibrary.Extension
{

/// <summary>
/// 正则表达式扩展类
/// </summary>
public static partial class RegexExtension
{
        /// <summary>
        /// IPV4正则表达式
        /// </summary>
        private static readonly Regex Ipv4Regex = new Regex(
            @"^((2(5[0-5]|[0-4]\d))|[0-1]?\d{1,2})(\.((2(5[0-5]|[0-4]\d))|[0-1]?\d{1,2})){3}$",
            RegexOptions.Compiled | RegexOptions.CultureInvariant
        );

        /// <summary>
        /// 字符串是否为IPV4地址
        /// </summary>
        /// <param name="host">主机地址</param>
        /// <returns>字符串是否为IPV4地址</returns>
        public static bool IsIpv4(this string host) => Ipv4Regex.IsMatch(host);
    }
}