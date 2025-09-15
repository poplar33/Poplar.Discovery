using System;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;

namespace Poplar.Discovery.EmitMapper
{
    /// <summary>
    /// 映射的工厂
    /// </summary>
    internal static class MapperFactory
    {
        public static object CreateMapper<TFrom, TTo>()
        {
            return new ObjectsMapper<TFrom, TTo>(ObjectsMapperBaseImplFactory.CreateImpl<TFrom, TTo>());
        }

        /// <summary>
        /// 实现的工厂
        /// </summary>
        private static class ObjectsMapperBaseImplFactory
        {
            private static int _step;
            private static readonly ModuleBuilder CustomModuleBuilder;

            static ObjectsMapperBaseImplFactory()
            {
                var assemblyName = new AssemblyName("DynamicAssembly");
                var assemblyBuilder = AssemblyBuilder.DefineDynamicAssembly(assemblyName, AssemblyBuilderAccess.Run);
                CustomModuleBuilder = assemblyBuilder.DefineDynamicModule("MainModule");
            }

            public static ObjectsMapperBaseImpl CreateImpl<TFrom, TTo>()
            {
                var type = CreateImplType<TFrom, TTo>();

                return (ObjectsMapperBaseImpl)Activator.CreateInstance(type);
            }

            private static Type CreateImplType<TFrom, TTo>()
            {
                var fromType = typeof(TFrom);
                var toType = typeof(TTo);
                var baseImplType = typeof(ObjectsMapperBaseImpl);

                //动态类型名称
                var dynamicTypeName = $"{fromType.Name}_{toType.Name}_MapperImpl_DynamicType_{_step++}";
                //类型构建器
                var typeBuilder = CustomModuleBuilder.DefineType(dynamicTypeName, TypeAttributes.Public, baseImplType);

                //映射方法
                var mapMethod = baseImplType.GetMethod("Map");
                if (mapMethod == null)
                {
                    throw new InvalidOperationException("创建失败");
                }

                //创建map方法
                CreateMapMethod(fromType, toType, typeBuilder, mapMethod);

                var typeInfo = typeBuilder.CreateTypeInfo();
                if (typeInfo == null)
                {
                    throw new InvalidOperationException("创建失败");
                }
                return typeInfo.AsType();
            }

            /// <summary>
            /// 创建映射方法的实现
            /// </summary>
            /// <param name="fromType"></param>
            /// <param name="toType"></param>
            /// <param name="typeBuilder"></param>
            /// <param name="method"></param>
            /// <returns></returns>
            private static void CreateMapMethod(Type fromType, Type toType, TypeBuilder typeBuilder, MethodInfo method)
            {
                //方法标识
                var methodAttributes = MethodAttributes.Public | MethodAttributes.Virtual | MethodAttributes.HideBySig;
                var parameterTypes = method.GetParameters().Select(item => item.ParameterType).ToArray();
                //方法构建器
                var methodBuilder = typeBuilder.DefineMethod(method.Name, methodAttributes, method.ReturnType, parameterTypes);
                //il代码创建
                var ilGenerator = methodBuilder.GetILGenerator();

                //定义转换源变量
                var fromLocal = ilGenerator.DeclareLocal(fromType);
                ilGenerator.Emit(OpCodes.Ldarg_S, 1);
                ilGenerator.Emit(OpCodes.Castclass, fromType);
                ilGenerator.Emit(OpCodes.Stloc, fromLocal);
                ilGenerator.Emit(OpCodes.Nop);

                //定义转换目标变量
                var toLocal = ilGenerator.DeclareLocal(toType);
                // ReSharper disable once AssignNullToNotNullAttribute
                ilGenerator.Emit(OpCodes.Newobj, toType.GetConstructor(Type.EmptyTypes));
                ilGenerator.Emit(OpCodes.Stloc, toLocal);
                ilGenerator.Emit(OpCodes.Nop);

                var fromPropertyNameAndPropertyMap = fromType.GetProperties().ToDictionary(item => item.Name);
                var toProperties = toType.GetProperties();

                foreach (var toProperty in toProperties)
                {
                    fromPropertyNameAndPropertyMap.TryGetValue(toProperty.Name, out var fromProperty);

                    //原对象不包含这个属性，就忽略
                    if (fromProperty == null)
                    {
                        continue;
                    }

                    //目标属性不可写或者不是公共，原属性不可读或者不是公共，都忽略
                    if (!toProperty.CanWrite || !toProperty.SetMethod.IsPublic || !fromProperty.CanRead || !fromProperty.GetMethod.IsPublic)
                    {
                        continue;
                    }

                    //类型不一致，忽略
                    if (fromProperty.PropertyType != toProperty.PropertyType)
                    {
                        //TODO 兼容从int到double这样可以安全转型的场景
                        if (fromProperty.PropertyType.IsValueType && toProperty.PropertyType.IsValueType)
                        {
                            //ilGenerator.Emit(OpCodes.conv);
                        }

                        continue;
                    }

                    ilGenerator.Emit(OpCodes.Ldloc, toLocal);
                    ilGenerator.Emit(OpCodes.Ldloc, fromLocal);
                    ilGenerator.Emit(OpCodes.Callvirt, fromProperty.GetMethod);
                    ilGenerator.Emit(OpCodes.Callvirt, toProperty.SetMethod);

                    ilGenerator.Emit(OpCodes.Nop);
                }

                ilGenerator.Emit(OpCodes.Ldloc, toLocal);
                ilGenerator.Emit(OpCodes.Ret);
            }
        }
    }
}
