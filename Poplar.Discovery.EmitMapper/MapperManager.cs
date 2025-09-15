using System.Collections.Generic;

namespace Poplar.Discovery.EmitMapper
{
    /// <summary>
    /// 
    /// </summary>
    public class MapperManager
    {
        /// <summary>
        /// 容器
        /// </summary>
        private static readonly Dictionary<string, object> Container = new Dictionary<string, object>();

        /// <summary>
        /// 锁
        /// </summary>
        private static readonly object LockObj = new object();

        /// <summary>
        /// 获取
        /// </summary>
        /// <typeparam name="TFrom"></typeparam>
        /// <typeparam name="TTo"></typeparam>
        /// <returns></returns>
        public static ObjectsMapper<TFrom, TTo> GetMapper<TFrom, TTo>()
        {
            var key = BuildKey<TFrom, TTo>();
            if (!Container.ContainsKey(key))
            {
                Register<TFrom, TTo>();
            }

            return Container[key] as ObjectsMapper<TFrom, TTo>;
        }

        /// <summary>
        /// 注册
        /// </summary>
        /// <typeparam name="TFrom"></typeparam>
        /// <typeparam name="TTo"></typeparam>
        public static void Register<TFrom, TTo>()
        {
            var key = BuildKey<TFrom, TTo>();
            if (!Container.ContainsKey(key))
            {
                lock (LockObj)
                {
                    if (!Container.ContainsKey(key))
                    {
                        var mapper = MapperFactory.CreateMapper<TFrom, TTo>();

                        Container.Add(key, mapper);
                    }
                }
            }
        }

        /// <summary>
        /// 获取key
        /// </summary>
        /// <typeparam name="TFrom"></typeparam>
        /// <typeparam name="TTo"></typeparam>
        /// <returns></returns>
        private static string BuildKey<TFrom, TTo>()
        {
            return typeof(TFrom).FullName + "_" + typeof(TTo).FullName;
        }
    }
}
