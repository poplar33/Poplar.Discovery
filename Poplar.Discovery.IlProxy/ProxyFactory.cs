using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;

namespace Poplar.Discovery.IlProxy
{
    public static class ProxyFactory
    {
        private static int _step;
        private static readonly ModuleBuilder CustomModuleBuilder;
        private static readonly ConcurrentDictionary<Type, Type> InterfaceAndInstanceMap;

        static ProxyFactory()
        {
            var assemblyName = new AssemblyName("DynamicAssembly");
            var assemblyBuilder = AssemblyBuilder.DefineDynamicAssembly(assemblyName, AssemblyBuilderAccess.Run);
            CustomModuleBuilder = assemblyBuilder.DefineDynamicModule("MainModule");
            InterfaceAndInstanceMap = new ConcurrentDictionary<Type, Type>();
        }

        /// <summary>
        /// 获取实例
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <returns></returns>
        public static T GetInstance<T>()
        {
            var interfaceType = typeof(T);
            if (!InterfaceAndInstanceMap.ContainsKey(interfaceType))
            {
                //加入字典中，下次使用
                InterfaceAndInstanceMap.TryAdd(interfaceType, CreateImplType(interfaceType));
            }

            return (T)Activator.CreateInstance(InterfaceAndInstanceMap[interfaceType]);
        }

        /// <summary>
        /// 创建实现类型
        /// </summary>
        /// <param name="interfaceType"></param>
        /// <returns></returns>
        private static Type CreateImplType(Type interfaceType)
        {
            //动态类型名称
            var dynamicTypeName = $"{interfaceType.Name}_Proxy_DynamicType_{_step++}";
            //类型构建器
            var typeBuilder = CustomModuleBuilder.DefineType(dynamicTypeName, TypeAttributes.Public);
            // 实现接口
            typeBuilder.AddInterfaceImplementation(interfaceType);

            foreach (var method in interfaceType.GetMethods())
            {
                var methodBuilder = CreateImplTypeMethodBuilder(typeBuilder, method);
                //定义重写
                typeBuilder.DefineMethodOverride(methodBuilder, method);
            }

            var typeInfo = typeBuilder.CreateTypeInfo();
            if (typeInfo == null)
            {
                throw new InvalidOperationException("创建失败");
            }
            return typeInfo.AsType();
        }

        /// <summary>
        /// 创建实现类的实现方法
        /// </summary>
        /// <param name="typeBuilder"></param>
        /// <param name="method"></param>   
        /// <returns></returns>
        private static MethodBuilder CreateImplTypeMethodBuilder(TypeBuilder typeBuilder, MethodInfo method)
        {
            //方法标识
            var methodAttributes = MethodAttributes.Public | MethodAttributes.HideBySig | MethodAttributes.NewSlot | MethodAttributes.Virtual | MethodAttributes.Final;
            var parameterTypes = method.GetParameters().Select(item => item.ParameterType).ToArray();

            //方法构建器
            var methodBuilder = typeBuilder.DefineMethod(method.Name, methodAttributes, method.ReturnType, parameterTypes);
            //il代码创建
            var ilGenerator = methodBuilder.GetILGenerator();

            ilGenerator.Emit(OpCodes.Nop);

            //构建参数容器
            var parameterContainerType = typeof(Dictionary<string, object>);
            var parameterContainerLocal = ilGenerator.DeclareLocal(parameterContainerType);
            // ReSharper disable once AssignNullToNotNullAttribute
            ilGenerator.Emit(OpCodes.Newobj, parameterContainerType.GetConstructor(Type.EmptyTypes));
            ilGenerator.Emit(OpCodes.Stloc, parameterContainerLocal);

            ilGenerator.Emit(OpCodes.Nop);

            //第0个参数指的是当前this对象，方法真正参数是从1开始
            var argIndex = 1;
            //将参数加入字典中
            foreach (var parameter in method.GetParameters())
            {
                ilGenerator.Emit(OpCodes.Ldloc, parameterContainerLocal);
                ilGenerator.Emit(OpCodes.Ldstr, parameter.Name);
                ilGenerator.Emit(OpCodes.Ldarg_S, argIndex++);

                //值类型需要装箱
                if (parameter.ParameterType.IsValueType)
                {
                    ilGenerator.Emit(OpCodes.Box, parameter.ParameterType);
                }

                // ReSharper disable once AssignNullToNotNullAttribute
                ilGenerator.Emit(OpCodes.Callvirt, parameterContainerType.GetMethod("Add"));
                ilGenerator.Emit(OpCodes.Nop);
            }

            if (string.Equals(method.ReturnType.FullName, "System.Void", StringComparison.OrdinalIgnoreCase))
            {
                ilGenerator.Emit(OpCodes.Ldloc, parameterContainerLocal);
                // ReSharper disable once AssignNullToNotNullAttribute
                ilGenerator.Emit(OpCodes.Call, typeof(HttpClientHelper).GetMethod("PostNoReturn"));
                ilGenerator.Emit(OpCodes.Ret);
            }
            else
            {
                var methodGenericDefinition = typeof(HttpClientHelper).GetMethod("Post");
                // ReSharper disable once PossibleNullReferenceException
                var postMethod = methodGenericDefinition.MakeGenericMethod(method.ReturnType);

                var returnLocal = ilGenerator.DeclareLocal(method.ReturnType);
                ilGenerator.Emit(OpCodes.Ldloc, parameterContainerLocal);
                ilGenerator.Emit(OpCodes.Call, postMethod);
                ilGenerator.Emit(OpCodes.Stloc, returnLocal);

                ilGenerator.Emit(OpCodes.Ldloc, returnLocal);
                ilGenerator.Emit(OpCodes.Ret);
            }

            return methodBuilder;
        }
    }
}
