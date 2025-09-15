using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace Poplar.Discovery.IlProxy
{
    public class HttpClientHelper
    {
        public static T Post<T>(Dictionary<string, object> body)
        {
            Console.WriteLine(JsonConvert.SerializeObject(body));
            if (typeof(T).GetConstructor(Type.EmptyTypes) != null)
            {
                return Activator.CreateInstance<T>();
            }
            return default(T);
        }

        public static void PostNoReturn(Dictionary<string, object> body)
        {
            Console.WriteLine(JsonConvert.SerializeObject(body));
        }
    }
}