#if UNITY_EDITOR
using System;
using System.Text;
using UnityEngine;

namespace NoodledEvents
{
    [Serializable]
    public class SerializedType
    {
        public SerializedType(Type type) => Type = type;
        public Type Type 
        {
            get => t ??= _assemblyTypeName[0] != '#' ? Type.GetType(_assemblyTypeName, true, true) : null;
            set
            {
                t = value;

                if (!t.ContainsGenericParameters)
                    _assemblyTypeName = value.AssemblyQualifiedName;
                else if (value.AssemblyQualifiedName == null && value.Name != null)
                    _assemblyTypeName = "#" + value.Name;
                else
                {
                    try
                    {
                        if (!t.IsNested)
                            _assemblyTypeName = $"{t.AssemblyQualifiedName.Split('`')[0]}`{t.GetGenericArguments().Length}, {t.Assembly}";
                        else _assemblyTypeName = t.AssemblyQualifiedName;
                    }
                    catch (Exception e)
                    {
                        Debug.LogException(e);
                    }
                }
            }
        }
        private Type t;
        [SerializeField] public string _assemblyTypeName;

        public bool IsValid()
        {
            try
            {
                return this.Type != null;
            } catch(Exception)
            {
                return false;
            }
        }

        public bool Equals(Type other)
        {
            if (_assemblyTypeName[0] == '#') // Generic / fake types
                return other.AssemblyQualifiedName == null & other.Name == _assemblyTypeName.Substring(1);
            else return other == Type;
        }

        public bool Equals(SerializedType other) => other._assemblyTypeName == _assemblyTypeName;

        public SerializedType Clone() => (SerializedType)MemberwiseClone();

        public bool IsGeneric => _assemblyTypeName[0] == '#';

        public static implicit operator Type(SerializedType st) => st.Type;
        public static implicit operator SerializedType(Type t) => new SerializedType(t);

        public void ToJson(StringBuilder sb) => sb.Add("{\"", nameof(_assemblyTypeName), "\":\"", _assemblyTypeName, "\"}");
        
    }
}
#endif