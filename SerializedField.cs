#if UNITY_EDITOR
using System;
using System.Reflection;
using UltEvents;
using UnityEngine;

namespace NoodledEvents
{
    [Serializable]
    public class SerializedField
    {
        public FieldInfo Field 
        {
            get
            {
                if (_assemblyTypeName != null && _assemblyTypeName.Length > 0)
                {
                    _declaringType = new SerializedType(Type.GetType(_assemblyTypeName));
                    _assemblyTypeName = null;
                }
                return f ??= _declaringType.Type.GetField(_fieldName, UltEventUtils.AnyAccessBindings);
            }
            set
            {
                f = value;
                _declaringType = value.DeclaringType;
                _fieldName = f.Name;
                _assemblyTypeName = null;
            }
        }
        private FieldInfo f;
        [SerializeField] SerializedType _declaringType;
        [SerializeField] string _assemblyTypeName;
        [SerializeField] string _fieldName;
    }
}
#endif