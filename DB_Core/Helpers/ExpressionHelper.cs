using System;
using System.Linq.Expressions;
using System.Reflection;
using System.Text;

namespace DB_Core.Helpers
{
    public static class ExpressionHelper
    {
        public static string BuildWhereClause<T>(Expression<Func<T, bool>> predicate)
        {
            if (predicate == null)
                return string.Empty;

            var visitor = new SqlExpressionVisitor();
            visitor.Visit(predicate.Body);
            return visitor.GetSql();
        }
    }

    internal class SqlExpressionVisitor : ExpressionVisitor
    {
        private StringBuilder _sql = new StringBuilder();

        public string GetSql()
        {
            return _sql.ToString();
        }

        protected override Expression VisitBinary(BinaryExpression node)
        {
            _sql.Append("(");
            Visit(node.Left);
            
            switch (node.NodeType)
            {
                case ExpressionType.Equal:
                    _sql.Append(" = ");
                    break;
                case ExpressionType.NotEqual:
                    _sql.Append(" <> ");
                    break;
                case ExpressionType.LessThan:
                    _sql.Append(" < ");
                    break;
                case ExpressionType.LessThanOrEqual:
                    _sql.Append(" <= ");
                    break;
                case ExpressionType.GreaterThan:
                    _sql.Append(" > ");
                    break;
                case ExpressionType.GreaterThanOrEqual:
                    _sql.Append(" >= ");
                    break;
                case ExpressionType.AndAlso:
                    _sql.Append(" AND ");
                    break;
                case ExpressionType.OrElse:
                    _sql.Append(" OR ");
                    break;
                default:
                    throw new NotSupportedException($"Binary operator {node.NodeType} is not supported");
            }
            
            Visit(node.Right);
            _sql.Append(")");
            
            return node;
        }

        protected override Expression VisitMember(MemberExpression node)
        {
            if (node.Expression?.NodeType == ExpressionType.Parameter)
            {
                // 这是一个属性访问，转换为列名
                if (node.Member is PropertyInfo propertyInfo)
                {
                    var columnName = EntityHelper.GetColumnName(propertyInfo);
                    _sql.Append(columnName);
                }
                else
                {
                    // 如果不是属性，直接使用成员名称
                    _sql.Append(node.Member.Name);
                }
            }
            else
            {
                // 这是一个常量值访问
                var value = GetMemberValue(node);
                AppendValue(value);
            }
            
            return node;
        }

        protected override Expression VisitConstant(ConstantExpression node)
        {
            AppendValue(node.Value);
            return node;
        }

        protected override Expression VisitMethodCall(MethodCallExpression node)
        {
            if (node.Method.Name == "Contains" && node.Method.DeclaringType == typeof(string))
            {
                Visit(node.Object);
                _sql.Append(" LIKE '%' || ");
                Visit(node.Arguments[0]);
                _sql.Append(" || '%'");
                return node;
            }
            
            throw new NotSupportedException($"Method {node.Method.Name} is not supported");
        }

        private void AppendValue(object value)
        {
            if (value == null)
            {
                _sql.Append("NULL");
            }
            else if (value is string)
            {
                _sql.Append($"'{value.ToString().Replace("'", "''")}'");
            }
            else if (value is DateTime dateTime)
            {
                _sql.Append($"'{dateTime:yyyy-MM-dd HH:mm:ss.fff}'");
            }
            else if (value is bool)
            {
                _sql.Append((bool)value ? "1" : "0");
            }
            else
            {
                _sql.Append(value.ToString());
            }
        }

        private object GetMemberValue(MemberExpression member)
        {
            var objectMember = Expression.Convert(member, typeof(object));
            var getterLambda = Expression.Lambda<Func<object>>(objectMember);
            var getter = getterLambda.Compile();
            return getter();
        }
    }
}