using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Reflection;

namespace NexusAPI.Attributes
{
    [AttributeUsage(AttributeTargets.Method | AttributeTargets.Delegate, AllowMultiple = true)]
    public class PatchAttribute : Attribute
    {

        //
        // Summary:
        //     The original method
        public MethodInfo method;

        //
        // Summary:
        //     Class/type declaring this patch
        public Type declaringType;

        //
        // Summary:
        //     Patch method name
        public string methodName;

        //
        // Summary:
        //     Optional patch HarmonyLib.MethodType
        public MethodType? methodType;

        //
        // Summary:
        //     Array of argument types of the patch method
        public Type[] argumentTypes;


        public PatchAttribute(Type declaringType, string methodName, Type[] argumentTypes, ArgumentType[] argumentVariations)
        {
            this.declaringType = declaringType;
            this.methodName = methodName;
            ParseSpecialArguments(argumentTypes, argumentVariations);
        }

        public PatchAttribute(Type declaringType, string methodName, params Type[] argumentTypes)
        {
            this.declaringType = declaringType;
            this.methodName = methodName;
            this.argumentTypes = argumentTypes;
        }

        public PatchAttribute(Type declaringType, string methodName)
        {
            this.declaringType = declaringType;
            this.methodName = methodName;
        }

        public PatchAttribute()
        {


        }


        private void ParseSpecialArguments(Type[] argumentTypes, ArgumentType[] argumentVariations)
        {
            if (argumentVariations == null || argumentVariations.Length == 0)
            {
                this.argumentTypes = argumentTypes;
                return;
            }

            if (argumentTypes.Length < argumentVariations.Length)
            {
                throw new ArgumentException("argumentVariations contains more elements than argumentTypes", "argumentVariations");
            }

            List<Type> list = new List<Type>();
            for (int i = 0; i < argumentTypes.Length; i++)
            {
                Type type = argumentTypes[i];
                switch (argumentVariations[i])
                {
                    case ArgumentType.Ref:
                    case ArgumentType.Out:
                        type = type.MakeByRefType();
                        break;
                    case ArgumentType.Pointer:
                        type = type.MakePointerType();
                        break;
                }

                list.Add(type);
            }

            this.argumentTypes = list.ToArray();
        }


    }


}
