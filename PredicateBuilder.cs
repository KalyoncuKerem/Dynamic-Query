using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;

namespace MyProject.Core.DynamicQuery
{
    /// <summary>
    /// Core katmanında yer alan, LINQ için dinamik predicate (şart) üreten yardımcı sınıf.
    /// Tüm projede tekrar kullanılabilecek generic bir yapıdır.
    /// </summary>
    public static class PredicateBuilder
    {
        /// <summary>
        /// Her zaman true dönen başlangıç predicate'i.
        /// Dinamik filtre oluştururken başlangıç noktası olarak kullanılır.
        /// </summary>
        public static Expression<Func<T, bool>> True<T>() => param => true;

        /// <summary>
        /// Her zaman false dönen başlangıç predicate'i.
        /// </summary>
        public static Expression<Func<T, bool>> False<T>() => param => false;

        /// <summary>
        /// Verilen expression'ı doğrudan predicate olarak döndürür.
        /// </summary>
        public static Expression<Func<T, bool>> Create<T>(Expression<Func<T, bool>> predicate) => predicate;

        /// <summary>
        /// İki predicate'i AND (ve) operatörü ile birleştirir.
        /// </summary>
        public static Expression<Func<T, bool>> And<T>(
            this Expression<Func<T, bool>> first,
            Expression<Func<T, bool>> second)
        {
            return first.Compose(second, Expression.AndAlso);
        }

        /// <summary>
        /// İki predicate'i OR (veya) operatörü ile birleştirir.
        /// </summary>
        public static Expression<Func<T, bool>> Or<T>(
            this Expression<Func<T, bool>> first,
            Expression<Func<T, bool>> second)
        {
            return first.Compose(second, Expression.OrElse);
        }

        /// <summary>
        /// Predicate'i NOT (değil) ile tersine çevirir.
        /// </summary>
        public static Expression<Func<T, bool>> Not<T>(
            this Expression<Func<T, bool>> expression)
        {
            var negated = Expression.Not(expression.Body);
            return Expression.Lambda<Func<T, bool>>(negated, expression.Parameters);
        }

        /// <summary>
        /// İki expression'ı verilen merge fonksiyonunu (AND / OR) kullanarak birleştirir.
        /// </summary>
        private static Expression<T> Compose<T>(
            this Expression<T> first,
            Expression<T> second,
            Func<Expression, Expression, Expression> merge)
        {
            // Second expression parametrelerini first expression parametrelerine map et
            var map = first.Parameters
                .Select((f, i) => new { First = f, Second = second.Parameters[i] })
                .ToDictionary(p => p.Second, p => p.First);

            // Second body içindeki parametreleri map'e göre değiştir
            var secondBody = ParameterRebinder.ReplaceParameters(map, second.Body);

            // AND / OR merge işlemini uygula
            return Expression.Lambda<T>(merge(first.Body, secondBody), first.Parameters);
        }

        /// <summary>
        /// Expression ağacındaki parametreleri verilen map'e göre değiştiren yardımcı sınıf.
        /// </summary>
        private class ParameterRebinder : ExpressionVisitor
        {
            private readonly Dictionary<ParameterExpression, ParameterExpression> _map;

            private ParameterRebinder(Dictionary<ParameterExpression, ParameterExpression> map)
            {
                _map = map ?? new Dictionary<ParameterExpression, ParameterExpression>();
            }

            public static Expression ReplaceParameters(
                Dictionary<ParameterExpression, ParameterExpression> map,
                Expression exp)
            {
                return new ParameterRebinder(map).Visit(exp);
            }

            /// <summary>
            /// Bir parametre ile karşılaşıldığında çalışır; map'te varsa yeni parametre ile değiştirir.
            /// </summary>
            protected override Expression VisitParameter(ParameterExpression node)
            {
                if (_map.TryGetValue(node, out var replacement))
                {
                    node = replacement;
                }

                return base.VisitParameter(node);
            }
        }
    }
}
