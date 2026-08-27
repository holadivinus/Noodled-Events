#if UNITY_EDITOR
using System;
using System.Linq;
using System.Reflection;
using UltEvents;
using UnityEngine;

namespace NoodledEvents
{
    [Serializable]
    public class SerializedMethod
    {
        public SerializedMethod() { }
        public SerializedMethod(MethodBase m) => Method = m;
        public MethodBase Method 
        {
            get 
            {
                if (m != null)
                    return m;

                // shiiit, _assemblyMethodName changed format so we need to catch & update allat
                if (_assemblyMethodName.Contains('.'))
                {
                    string[] bits = _assemblyMethodName.Split('.');
                    string typeStr = string.Join('.', bits[..^1]);
                    string name = bits[bits.Length-1];
                    DeclaringType = Type.GetType(typeStr);
                    _assemblyMethodName = name;
                }

                foreach (var pm in DeclaringType.Type.GetMethods((BindingFlags)60))
                {
                    if (pm.Name != _assemblyMethodName) continue;
                    if (pm.GetParameters().Length != Parameters.Length)
                        continue;

                    if (!BaseGenericParameters.IsEmpty())
                    {
                        if (pm.GetGenericArguments().Length != BaseGenericParameters.Length) continue;
                        int i = 0;
                        if (!pm.GetGenericMethodDefinition().GetGenericArguments().All(arg => BaseGenericParameters[i++].Equals(arg))) continue;
                    }
                    MethodInfo cur;
                    if (!GenericParameters.IsEmpty())
                        cur = pm.MakeGenericMethod(GenericParameters.Select(t => t.Type).ToArray());
                    else cur = pm;

                    


                    int j = 0;
                    bool correctParams = cur.GetParameters().All(p => Parameters[j++].Equals(p.ParameterType));
                    if (!correctParams) continue;

                    m = cur;
                    return m;
                }
                return null; // piss
            }
            set
            {
                m = value;
                DeclaringType = m.DeclaringType;
                _assemblyMethodName = m.Name;
                Parameters = m.GetParameters().Select(p => new SerializedType(p.ParameterType)).ToArray();

                if (m.GetGenericArguments().Length == 0)
                {
                    BaseGenericParameters = null;
                    GenericParameters = null;
                }
                else
                {
                    MethodInfo rm = (MethodInfo)m;
                    BaseGenericParameters = rm.GetGenericMethodDefinition().GetGenericArguments().Select(t => new SerializedType(t)).ToArray();
                    if (rm.IsConstructedGenericMethod)
                        GenericParameters = rm.GetGenericArguments().Select(t => new SerializedType(t)).ToArray();
                    else GenericParameters = null;
                }
            }
        }
        public MethodBase RawMethod => m;
        
        private MethodBase m;
        [SerializeField] public SerializedType DeclaringType;
        [SerializeField] string _assemblyMethodName;
        [SerializeField] public SerializedType[] BaseGenericParameters;
        [SerializeField] public SerializedType[] GenericParameters;
        [SerializeField] public SerializedType[] Parameters;
    }
}
#endif