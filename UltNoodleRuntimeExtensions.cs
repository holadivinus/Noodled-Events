#if UNITY_EDITOR
using Newtonsoft.Json;
using NoodledEvents;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using UltEvents;
using UnityEngine;


public static class UltNoodleRuntimeExtensions
{
    private static FieldInfo s_methodGetSet = typeof(PersistentCall).GetField("_Method", UltEventUtils.AnyAccessBindings);
    private static FieldInfo s_methodNameGetSet = typeof(PersistentCall).GetField("_MethodName", UltEventUtils.AnyAccessBindings);
    private static FieldInfo s_targetGetSet = typeof(PersistentCall).GetField("_Target", UltEventUtils.AnyAccessBindings);
    private static FieldInfo s_listGetSet = typeof(UltEventBase).GetField("_PersistentCalls", UltEventUtils.AnyAccessBindings);
    private static FieldInfo s_PersistentArgumentsGetSet = typeof(PersistentCall).GetField("_PersistentArguments", UltEventUtils.AnyAccessBindings);
    private static FieldInfo s_PersistentArgumentTypeGetSet = typeof(PersistentArgument).GetField("_Type", UltEventUtils.AnyAccessBindings);
    private static FieldInfo s_PersistentArgumentStringGetSet = typeof(PersistentArgument).GetField("_String", UltEventUtils.AnyAccessBindings);
    private static FieldInfo s_PersistentArgumentIntGetSet = typeof(PersistentArgument).GetField("_Int", UltEventUtils.AnyAccessBindings);
    private static FieldInfo s_PersistentArgumentObjectGetSet = typeof(PersistentArgument).GetField("_Object", UltEventUtils.AnyAccessBindings);
    public static UnityEngine.Object FGetTarget(this PersistentCall call)
        => (UnityEngine.Object)s_targetGetSet.GetValue(call);
    public static void FSetTarget(this PersistentCall call, UnityEngine.Object target)
        => s_targetGetSet.SetValue(call, target);
    public static MethodBase FGetMethod(this PersistentCall call)
        => (MethodBase)s_methodGetSet.GetValue(call);
    public static void FSetMethod(this PersistentCall call, MethodBase method)
        => s_methodGetSet.SetValue(call, method);
    public static void FSetMethodName(this PersistentCall call, string name)
        => s_methodNameGetSet.SetValue(call, name);
    public static void FSetArguments(this PersistentCall call, params PersistentArgument[] args)
        => s_PersistentArgumentsGetSet.SetValue(call, args);
    public static PersistentArgument FSetType(this PersistentArgument arg, PersistentArgumentType t)
    { s_PersistentArgumentTypeGetSet.SetValue(arg, t); return arg; }
    public static PersistentArgument SafeSetValue(this PersistentArgument arg, Type t, object @const)
    {
        arg.FSetType((@const == null ? t : @const.GetType()).GetArgType());



        if (arg.Type == PersistentArgumentType.None || @const == null || (t != typeof(string) && @const.ToString() == "null"))// kms
        {
            arg.FSetType(PersistentArgumentType.Object);
            arg.FSetObject(null);
            arg.FSetString(t.AssemblyQualifiedName);
            return arg;
        }
        if (@const.GetType().IsEnum)
        {
            arg.Value = @const;
            arg.FSetString(@const.GetType().AssemblyQualifiedName);
        }
        else arg.Value = @const;
        return arg;
    }
    public static PersistentArgumentType FGetType(this PersistentArgument arg)
        => (PersistentArgumentType)s_PersistentArgumentTypeGetSet.GetValue(arg);
    public static PersistentArgument FSetString(this PersistentArgument arg, string s)
    { s_PersistentArgumentStringGetSet.SetValue(arg, s); return arg; }
    public static string FGetString(this PersistentArgument arg) => (string)s_PersistentArgumentStringGetSet.GetValue(arg);
    public static PersistentArgument FSetObject(this PersistentArgument arg, object obj)
    { s_PersistentArgumentObjectGetSet.SetValue(arg, obj); return arg; }
    public static object FGetObject(this PersistentArgument arg) => s_PersistentArgumentObjectGetSet.GetValue(arg);
    public static PersistentArgument FSetInt(this PersistentArgument arg, int i)
    {
        s_PersistentArgumentIntGetSet.SetValue(arg, i);
        return arg;
    }
    public static bool IsEmpty(this Array arr) => arr == null || arr.Length == 0;
    public static void FSetPCalls(this UltEventBase evt, List<PersistentCall> list)
    {
        s_listGetSet.SetValue(evt, list);
    }
    public static int FGetInt(this PersistentArgument arg)
        => (int)s_PersistentArgumentIntGetSet.GetValue(arg);

    public static Type[] ToTypeArray(this SerializedType[] types)
    {
        Type[] o = new Type[types.Length];
        for (int i = 0; i < types.Length; i++)
            o[i] = types[i].Type;
        return o;
    }
    public static SerializedType[] ToSerializedTypeArray(this Type[] types)
    {
        SerializedType[] o = new SerializedType[types.Length];
        for (int i = 0; i < types.Length; i++)
            o[i] = types[i];
        return o;
    }
    public static Type[] ToTypeArray(this ParameterInfo[] types)
    {
        Type[] o = new Type[types.Length];
        for (int i = 0; i < types.Length; i++)
            o[i] = types[i].ParameterType;
        return o;
    }
    public static void ToJson(this SerializedType[] arr, StringBuilder sb)
    {
        sb.Add("[");
        if (arr != null)
            for (int i = 0; i < arr.Length; i++)
            {
                bool last = i == arr.Length - 1;
                arr[i].ToJson(sb);
                if (!last) sb.Add(",");
            }
        sb.Add("]");
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void Add(this StringBuilder sb, string a) => sb.Append(a);
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void Add(this StringBuilder sb, string a, string b) { sb.Append(a); sb.Append(b); }
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void Add(this StringBuilder sb, string a, string b, string c) { sb.Append(a); sb.Append(b); sb.Append(c); }
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void Add(this StringBuilder sb, string a, string b, string c, string d) { sb.Append(a); sb.Append(b); sb.Append(c); sb.Append(d); }
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void Add(this StringBuilder sb, string a, string b, string c, string d, string e) { sb.Append(a); sb.Append(b); sb.Append(c); sb.Append(d); sb.Append(e); }
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void Add(this StringBuilder sb, string a, string b, string c, string d, string e, string f) { sb.Append(a); sb.Append(b); sb.Append(c); sb.Append(d); sb.Append(e); sb.Append(f); }
    public static void Add(this StringBuilder sb, string a, string b, string c, string d, string e, string f, string g) { sb.Append(a); sb.Append(b); sb.Append(c); sb.Append(d); sb.Append(e); sb.Append(f); sb.Append(g); }
    public static void Add(this StringBuilder sb, string a, string b, string c, string d, string e, string f, string g, string h) { sb.Append(a); sb.Append(b); sb.Append(c); sb.Append(d); sb.Append(e); sb.Append(f); sb.Append(g); sb.Append(h); }
    public static SerializedType[] ToSerializedTypeArray(this ParameterInfo[] types)
    {
        SerializedType[] o = new SerializedType[types.Length];
        for (int i = 0; i < types.Length; i++)
            o[i] = types[i].ParameterType;
        return o;
    }
    public static bool NeedsInstance(this MethodBase m) => !m.IsConstructor && !m.IsStatic;

    public static void SafeInsert(this List<PersistentCall> list, int idx, PersistentCall call)
    {
        list.Insert(idx, call);
        foreach (var pc in list)
            foreach (var ar in pc.PersistentArguments)
                if (ar.Type == PersistentArgumentType.ReturnValue && ar.FGetInt() >= idx)
                    ar.FSetInt(ar.FGetInt() + 1);

    }
    public static List<PersistentCall> EnsurePCallList(this UltEventBase evt)
    {
        if (evt.PersistentCallsList == null)
            evt.FSetPCalls(new List<PersistentCall>()); // bruh
        return evt.PersistentCallsList;
    }
    public static PersistentArgument ToRetVal(this PersistentArgument arg, int idx, Type t)
    {
        arg.FSetType(PersistentArgumentType.ReturnValue);
        arg.FSetInt(idx);
        arg.FSetString(t.AssemblyQualifiedName);
        return arg;
    }
    public static PersistentArgument ToNull(this PersistentArgument arg, Type t)
    {
        arg.FSetType(PersistentArgumentType.Object);
        arg.FSetObject(null);
        arg.FSetString(t.AssemblyQualifiedName);
        return arg;
    }
    public static PersistentArgument ToParamVal(this PersistentArgument arg, int argIdx, Type t)
    {
        arg.FSetType(PersistentArgumentType.Parameter);
        arg.FSetInt(argIdx);
        arg.FSetString(t.AssemblyQualifiedName);
        return arg;
    }
    public static PersistentArgument ToObjVal(this PersistentArgument arg, object argObj, Type t)
    {
        arg.FSetType(PersistentArgumentType.Object);
        arg.FSetObject(argObj);
        arg.FSetString(t.AssemblyQualifiedName);
        return arg;
    }
    public static T StoreComp<T>(this Transform dataStore, string name = null) where T : Component
    {
        var gobj = new GameObject(name ?? (typeof(T).Name + " store"), typeof(T));
        gobj.SetActive(false);
        gobj.transform.SetParent(dataStore.transform, false);
        return gobj.GetComponent<T>();
    }
    public static Component StoreComp(this Transform dataStore, Type compType, string name = null)
    {
        var gobj = new GameObject(name ?? (compType.Name + " store"), compType);
        gobj.SetActive(false);
        gobj.transform.SetParent(dataStore.transform, false);
        return gobj.GetComponent(compType);
    }
    public static Transform StoreTransform(this Transform dataStore, string name = null)
    {
        var gobj = new GameObject(name ?? "Transform store");
        gobj.SetActive(false);
        gobj.transform.parent = dataStore.transform;
        return gobj.transform;
    }
    public static Type GetRetType(this MethodBase method)
    {
        switch (method)
        {
            case MethodInfo mi:
                return mi.ReturnType;
            case ConstructorInfo:
                return method.DeclaringType;
            default:
                throw new Exception("MethodBase has no retval: " + method.DeclaringType.Name + "." + method.Name);
        }
    }
    public static string GetParamName(this ParameterInfo parameterInfo, bool brackets = false) // unsure if prefix should be capitalized or not
    {
        if (parameterInfo.IsIn)
            return (brackets ? "[In] " : "in " )+ parameterInfo.Name;
        else if (parameterInfo.IsOut)
            return (brackets ? "[Out] " : "out ") + parameterInfo.Name;
        else if (parameterInfo.ParameterType.IsByRef)
            return (brackets ? "[Ref] " : "ref ") + parameterInfo.Name;
        else return parameterInfo.Name;
    }
    public static List<SerializedNode> GatherDescendants(this SerializedNode node, List<SerializedNode> list = null)
    {
        if (list == null) list = new List<SerializedNode>();
        foreach (var o in node.FlowOutputs)
        {
            if (o.Target != null)
            {
                list.Add(o.Target.Node);
                GatherDescendants(o.Target.Node, list);
            }
        }
        return list;
    }
    public static SerializedNode MatchDef(this SerializedNode nod, CookBook.NodeDef def)
    {
        foreach (var @in in def.Inputs)
        {
            if (@in.Flow) nod.AddFlowIn(@in.Name);
            else nod.AddDataIn(@in.Name, @in.Type, null, @in.Const);
        }
        foreach (var @out in def.Outputs)
        {
            if (@out.Flow) nod.AddFlowOut(@out.Name);
            else nod.AddDataOut(@out.Name, @out.Type);
        }

        if (def.BookTag == "flow_redirect" || def.BookTag == "data_redirect")
            nod.NoadType = SerializedNode.NodeType.Redirect;

        return nod;
    }
    public static PersistentArgumentType GetArgType(this Type type)
    {
        if (type == typeof(bool)) return PersistentArgumentType.Bool;
        if (type == typeof(int)) return PersistentArgumentType.Int;
        if (type == typeof(string)) return PersistentArgumentType.String;
        if (type.IsEnum) return PersistentArgumentType.Enum;
        if (type == typeof(float)) return PersistentArgumentType.Float;
        if (type == typeof(Vector2)) return PersistentArgumentType.Vector2;
        if (type == typeof(Vector3)) return PersistentArgumentType.Vector3;
        if (type == typeof(Vector4)) return PersistentArgumentType.Vector4;
        if (type == typeof(Quaternion)) return PersistentArgumentType.Quaternion;
        if (type == typeof(Color)) return PersistentArgumentType.Color;
        if (type == typeof(Color32)) return PersistentArgumentType.Color32;
        if (type == typeof(Rect)) return PersistentArgumentType.Rect;
        if (type.IsSubclassOf(typeof(UnityEngine.Object)) || type == typeof(UnityEngine.Object)) return PersistentArgumentType.Object;
        return PersistentArgumentType.None;
    }
    public static MethodBase ToMethod(this string serializedMethodName, Type[] paramz)
    {
        Type declaringType = null;
        string methodName = "";
        var lastDot = serializedMethodName.LastIndexOf('.');
        if (lastDot < 0)
            return null;
        else
        {
            declaringType = Type.GetType(serializedMethodName.Substring(0, lastDot));
            lastDot++;
            methodName = serializedMethodName.Substring(lastDot, serializedMethodName.Length - lastDot);
            if (methodName == "ctor") return declaringType.GetConstructor(UltEventUtils.AnyAccessBindings, null, paramz, null); ;
            return declaringType.GetMethod(methodName, UltEventUtils.AnyAccessBindings, null, paramz, null);
        }
    }
    public static bool CompareIgnoringGenerics(this Type[] a, Type[] b)
    {
        if (a.Length != b.Length)
            return false;
        for (int i = 0; i < a.Length; i++)
        {
            if (a[i].AssemblyQualifiedName == null || b[i].AssemblyQualifiedName == null) continue;
            if (a[i] != b[i]) return false;
        }
        return true;
    }
    public static Type ToType(this string serializedMethodName)
    {
        var lastDot = serializedMethodName.LastIndexOf('.');
        if (lastDot < 0)
            return null;
        else return Type.GetType(serializedMethodName.Substring(0, lastDot));
    }

    public static void ArrayItemSetter1(Array array, int idx, object obj) => array.SetValue(obj, idx);

    public static MethodInfo GetTypeMethod = typeof(Reflectors).GetMethod("GetType", new[] { typeof(string), typeof(bool), typeof(bool) });
    public static int FindOrAddGetTyper<T>(this List<PersistentCall> list) => list.FindOrAddGetTyper(typeof(T));
    public static int FindOrAddGetTyper(this List<PersistentCall> list, Type t)
    {
        return list.FindOrAddGetTyper(t.AssemblyQualifiedName);
    }
    public static int FindOrAddGetTyper(this List<PersistentCall> list, string t)
    {
        for (int i = 0; i < list.Count; i++)
        {
            PersistentCall call = list[i];
            if (call.Method == GetTypeMethod
             && call.PersistentArguments[0].Type == PersistentArgumentType.String
             && call.PersistentArguments[0].String == t) // if is GetType call
                return i;
        }
        // none found, add
        var newCall = new PersistentCall(GetTypeMethod, null);
        newCall.PersistentArguments[0].String = t;
        newCall.PersistentArguments[1].Bool = true;
        newCall.PersistentArguments[2].Bool = true;
        list.Add(newCall);
        return list.Count - 1;
    }
    public static MethodInfo ArrayCreateMethod = typeof(Array).GetMethod("CreateInstance", UltEventUtils.AnyAccessBindings, null,
                new Type[] { typeof(Type), typeof(int) }, null);
    public static MethodInfo JsonDeserializeMethod = typeof(JsonConvert).GetMethod("DeserializeObject", UltEventUtils.AnyAccessBindings, null,
                new Type[] { typeof(string), typeof(Type) }, null);
    public static MethodInfo JsonSeserializeMethod = typeof(JsonConvert).GetMethod("SerializeObject", UltEventUtils.AnyAccessBindings, null,
                new Type[] { typeof(object) }, null);
    public static MethodInfo JsonUtilitySeserializeMethod = typeof(JsonUtility).GetMethod("ToJson", UltEventUtils.AnyAccessBindings, null,
                new Type[] { typeof(object) }, null);
    public static int FindOrAddJsonDeserialize(this List<PersistentCall> list, string jsonString, Type targType)
    {
        int typeGet = list.FindOrAddGetTyper(targType);
        for (int i = 0; i < list.Count; i++)
        {
            PersistentCall pcall = list[i];
            if (pcall.Method == JsonDeserializeMethod
             && pcall.PersistentArguments[0].FGetString() == jsonString
             && pcall.PersistentArguments[1].FGetInt() == typeGet)
            {
                return i;
            }
        }
        var newCall = new PersistentCall(JsonDeserializeMethod, null);
        newCall.PersistentArguments[0].FSetString(jsonString);
        newCall.PersistentArguments[1].ToRetVal(typeGet, typeof(Type));
        list.Add(newCall);
        return list.Count - 1;
    }
    public static int CreateArray(this List<PersistentCall> list, Type arrayType, int length, bool @new = false)
    {
        int typeGet = list.FindOrAddGetTyper(arrayType);
        if (!@new)
        {
            for (int i = 0; i < list.Count; i++)
            {
                PersistentCall pcall = list[i];
                if (pcall.Method == ArrayCreateMethod
                 && pcall.PersistentArguments[0].FGetInt() == typeGet
                 && pcall.PersistentArguments[1].FGetInt() == length)
                {
                    return i;
                }
            }
        }

        var arrCreateCall = new PersistentCall(ArrayCreateMethod, null);
        arrCreateCall.PersistentArguments[0].ToRetVal(typeGet, typeof(Type));
        arrCreateCall.PersistentArguments[1].FSetInt(length);
        list.Add(arrCreateCall);
        return list.Count - 1;
    }
    public static int AddPCall(this List<PersistentCall> list, Type t, string methodName, params Type[] paramz)
        => AddPCall(list, t, methodName, null, paramz);
    public static int AddPCall(this List<PersistentCall> list, Type t, string methodName, UnityEngine.Object targ, params Type[] paramz)
    {
        MethodInfo m = t.GetMethod(methodName, (BindingFlags)60, null, paramz, null);

        var pcall = new PersistentCall(m, targ);
        list.Add(pcall);
        return list.Count - 1;
    }
    public static int FindOrAddGetTypeArr(this List<PersistentCall> list, params Type[] ts)
    {
        if (ts.Length == 0)
            return list.CreateArray(typeof(Type), 0);

        // finding is dead; but! this only runs once now due to caching
        // soooo its okay

        int arrIdx = list.CreateArray(typeof(Type), ts.Length, @new:true);
        for (int i = 0; i < ts.Length; i++) 
        {
            Type t = ts[i];
            int getTyper = list.FindOrAddGetTyper(t);
            list.AddArraySet(arrIdx, getTyper, i);
        }
        return arrIdx;
    }
    public static MethodInfo FindMethod = typeof(System.ComponentModel.MemberDescriptor).GetMethod("FindMethod", UltEventUtils.AnyAccessBindings, null,
                new Type[] { typeof(Type), typeof(string), typeof(Type[]), typeof(Type), typeof(bool) }, null);
    public static MethodInfo GetMethod = typeof(Type).GetMethod("GetMethod", new Type[] { typeof(string), typeof(BindingFlags), typeof(Binder), typeof(Type[]), typeof(ParameterModifier[]) });
    public static int FindOrAddGetMethodInfo(this List<PersistentCall> list, MethodInfo m)
    {
        int declaringType = list.FindOrAddGetTyper(m.DeclaringType);
        return FindOrAddGetMethodInfo(list, declaringType, m.Name, m.GetParameters().Select(p => p.ParameterType).ToArray(), m.IsConstructedGenericMethod ? m.GetGenericArguments() : null);
    }
    public static int FindOrAddGetMethodInfo(this List<PersistentCall> list, int declaringType, string methodName, Type[] @params, Type[] typeGenerics)
    {
        // first get the paramz
        int paramArr = list.FindOrAddGetTypeArr(@params);
        int typeGenericsArr;
        if (typeGenerics != null && typeGenerics.Length > 0)
            typeGenericsArr = list.FindOrAddGetTypeArr(typeGenerics);
        else typeGenericsArr = -1;

            var pc = list.AddPCall(typeof(Reflectors), nameof(Reflectors.GetMethod), typeof(Type), typeof(string), typeof(Type[]), typeof(Type[]));
        list[pc].PersistentArguments[0].ToRetVal(declaringType, typeof(Type));
        list[pc].PersistentArguments[1].FSetString(methodName);
        list[pc].PersistentArguments[2].ToRetVal(paramArr, typeof(Type[]));
        if (typeGenericsArr == -1)
            list[pc].PersistentArguments[3].ToNull(typeof(Type[]));
        else
            list[pc].PersistentArguments[3].ToRetVal(typeGenericsArr, typeof(Type[]));
        return pc;
    }
    public static int AddGetFieldInfo(this List<PersistentCall> list, FieldInfo f)
        => list.AddGetFieldInfo(f.DeclaringType, f.Name);
    public static int AddGetFieldInfo(this List<PersistentCall> list, Type declarer, string fieldName)
    {
        int declaringType = list.FindOrAddGetTyper(declarer);
        return list.AddGetFieldInfo(declaringType, fieldName);
    }
    public static int AddGetFieldInfo(this List<PersistentCall> list, int declarer, string fieldName)
    {
        var pc = list.AddPCall(typeof(Reflectors), nameof(Reflectors.GetField), typeof(Type), typeof(string));
        list[pc].PersistentArguments[0].ToRetVal(declarer, typeof(Type));
        list[pc].PersistentArguments[1].ToRetVal(declarer, typeof(string));
        return list.Count - 1;
    }
    public static int AddArraySet(this List<PersistentCall> list, int array, int obj, int idx)
    {
        var setCall = list.AddPCall(typeof(Accessors), "SetArrayElement", typeof(Array), typeof(int), typeof(object));
        list[setCall].PersistentArguments[0].ToRetVal(array, typeof(Array));
        list[setCall].PersistentArguments[1].FSetInt(idx);
        list[setCall].PersistentArguments[2].ToRetVal(obj, typeof(object));
        return setCall;
    }
    public static void AddArraySet(this List<PersistentCall> list, int array, PersistentArgument @const, int idx)
    {
        var setCall = list.AddPCall(typeof(Accessors), "SetArrayElement", typeof(Array), typeof(int), typeof(object));
        list[setCall].PersistentArguments[0].ToRetVal(array, typeof(Array));
        list[setCall].PersistentArguments[1].FSetInt(idx);
        list[setCall].PersistentArguments[2] = @const;
        return;
    }
    public static bool DebugLogsActive = false;
    public static SerializedNode CurrentNode;
    public static void AddDebugLog(this List<PersistentCall> list, int retVal, bool useJson = false)
    {
        if (!DebugLogsActive && !CurrentNode.ForceDebugLogs) return;
        if (useJson)
        {
            var jsonSerialize = new PersistentCall(JsonUtilitySeserializeMethod, null);
            jsonSerialize.PersistentArguments[0].ToRetVal(retVal, typeof(object));
            list.Add(jsonSerialize);
            var dbg2 = new PersistentCall(typeof(Debug).GetMethod("Log", new Type[] { typeof(object) }), null);
            dbg2.PersistentArguments[0].ToRetVal(list.Count - 1, typeof(object));
            list.Add(dbg2);
            return;
        }

        var dbg = new PersistentCall(typeof(Debug).GetMethod("Log", new Type[] { typeof(object) }), null);
        dbg.PersistentArguments[0].ToRetVal(retVal, typeof(object));
        list.Add(dbg);
    }
    public static void AddDebugLog(this List<PersistentCall> list, string str)
    {
        if (!DebugLogsActive && !CurrentNode.ForceDebugLogs) return;
        var dbg = new PersistentCall(typeof(Debug).GetMethod("Log", new Type[] { typeof(object) }), null);
        dbg.PersistentArguments[0].FSetType(PersistentArgumentType.String).FSetString(str);
        list.Add(dbg);
    }
    public static int AddRunMethod(this List<PersistentCall> list, int methodIdx, int objIdx, params object[] @params)
        => list.AddRunDbgMethod(methodIdx, objIdx, false, @params);
    public static int AddRunDbgMethod(this List<PersistentCall> list, int methodIdx, int objIdx, bool debug, object[] @params)
    {
        @params ??= new object[0];
        int paramArr = list.CreateArray(typeof(object), @params.Length, @new: true);
        // setup paramz
        for (int i = 0; i < @params.Length; i++)
        {
            var curParam = @params[i];
            if (curParam == null)
                continue; 
            else if (curParam is int retVal)
                list.AddArraySet(paramArr, retVal, i);
            else if (curParam is PersistentArgument pa)
            {
                // const usually.
                list.AddArraySet(paramArr, pa, i);
            }
        }

        var invok = list.AddPCall(typeof(Reflectors), nameof(Reflectors.Invoke), typeof(MethodInfo), typeof(object), typeof(object[]));
        list[invok].PersistentArguments[0].ToRetVal(methodIdx, typeof(MethodInfo));
        list[invok].PersistentArguments[2].ToRetVal(objIdx, typeof(object));
        list[invok].PersistentArguments[2].ToRetVal(paramArr, typeof(object[]));

        return list.Count - 1;
    }
    public static int AddRunMethod(this List<PersistentCall> list, MethodInfo method, int objIdx, params object[] @params)
    {
        int m = list.FindOrAddGetMethodInfo(method);
        return list.AddRunMethod(m, objIdx, @params);
    }
    public static MethodInfo GetFieldValue = typeof(FieldInfo).GetMethod("GetValue");
    public static int AddGetFieldValue(this List<PersistentCall> list, FieldInfo field, object obj)
    {
        int fieldIdx = list.AddGetFieldInfo(field);
        return list.AddRunMethod(GetFieldValue, fieldIdx, obj);
    }
    public static int AddGetFieldValue(this List<PersistentCall> list, int fieldIdx, object obj)
    {
        return list.AddRunMethod(GetFieldValue, fieldIdx, obj);
    }
    public static MethodInfo SetFieldValue = typeof(FieldInfo).GetMethod("SetValue", new Type[] { typeof(object), typeof(object) });
    public static int AddSetFieldValue(this List<PersistentCall> list, FieldInfo field, int objIdx, object value)
    {
        int fieldIdx = list.AddGetFieldInfo(field);
        return list.AddSetFieldValue(fieldIdx, objIdx, value);
    }
    public static int AddSetFieldValue(this List<PersistentCall> list, FieldInfo field, object targ, object value)
    {
        int fieldIdx = list.AddGetFieldInfo(field);
        return list.AddRunMethod(SetFieldValue, fieldIdx, targ, value);
    }
    public static int AddSetFieldValue(this List<PersistentCall> list, int field, int objIdx, object value)
    {
        return list.AddRunMethod(SetFieldValue, field, objIdx, value);
    }
    public static int AddCreateInstance<T>(this List<PersistentCall> list)
    {
        int t = list.FindOrAddGetTyper<T>();

        var makeDict = new PersistentCall(typeof(Activator).GetMethod("CreateInstance", new Type[] { typeof(Type) }), null);
        makeDict.PersistentArguments[0].ToRetVal(t, typeof(Type));
        list.Add(makeDict);
        return list.Count - 1;
    }
    public static int AddGetDict(this List<PersistentCall> list)
    {
        list.AddDebugLog("getting dictionary (extension)");
        int dictStoreType = list.FindOrAddGetTyper(CommonsCookBook.dictStoreTypeStr);
        int dictField = list.AddGetFieldInfo(dictStoreType, CommonsCookBook.dictStoreFieldStr);
        int gotDict = list.AddRunMethod(GetFieldValue, dictField, @params: new object[1]);
        list.AddDebugLog("got dict:");
        list.AddDebugLog(gotDict);
        return gotDict;
    }
    public static int AddEnsureDict(this List<PersistentCall> list, SerializedNode node)
    {
        // Because this only needs to run once ever, we can use the properties of lifecycleevents to make it not execute after it does once.

        const string SubroutineName = "subroutine dict init check";
        var dataRoot = node.Bowl.LastGenerated.transform;
        var srt = dataRoot.Find(SubroutineName);
        LifeCycleEvents subRoot;

        if (srt)
        {
            list.AddDebugLog(SubroutineName + " already existed");
            subRoot = srt.GetChild(0).GetComponent<LifeCycleEvents>();
        }
        else
        {
            srt = new GameObject(SubroutineName).transform;
            srt.parent = dataRoot;
            list.AddDebugLog(SubroutineName + " was generated here");
            subRoot = srt.StoreComp<LifeCycleEvents>("check");
            subRoot.gameObject.AddComponent<LifeCycleEvtEditorRunner>();
            subRoot.EnableEvent = new UltEvent();
            var evt = subRoot.EnableEvent;
            evt.EnsurePCallList();

            var subPCalls = evt.PersistentCallsList;

            subPCalls.AddDebugLog("start of ensure dict");
            int gotDictA = subPCalls.AddGetDict();

            // if null, create dict...
            var dictCreateEvt = srt.StoreComp<LifeCycleEvents>("init");
            {
                dictCreateEvt.EnableEvent = new UltEvent();
                dictCreateEvt.gameObject.AddComponent<LifeCycleEvtEditorRunner>();
                dictCreateEvt.EnableEvent.EnsurePCallList();
                dictCreateEvt.EnableEvent.PersistentCallsList.AddDebugLog("dict was uninitialized, creating");

                // Create Dict
                int dictStoreType = dictCreateEvt.EnableEvent.PersistentCallsList.FindOrAddGetTyper(CommonsCookBook.dictStoreTypeStr);
                int dictField = dictCreateEvt.EnableEvent.PersistentCallsList.AddGetFieldInfo(dictStoreType, CommonsCookBook.dictStoreFieldStr);
                int madeDictIdx = dictCreateEvt.EnableEvent.PersistentCallsList.AddCreateInstance<Dictionary<string, object>>();
                dictCreateEvt.EnableEvent.PersistentCallsList.AddSetFieldValue(dictField, -1, madeDictIdx); // does -1 work here??

                dictCreateEvt.EnableEvent.PersistentCallsList.AddDebugLog("created dict:");
                dictCreateEvt.EnableEvent.PersistentCallsList.AddDebugLog(madeDictIdx);
            }
            var formatCall = CookBook.MakeCall<string>("Format", new Type[] { typeof(string), typeof(object) });
            formatCall.PersistentArguments[0].FSetType(PersistentArgumentType.String);
            formatCall.PersistentArguments[0].FSetString("{0}");
            formatCall.PersistentArguments[1].ToRetVal(gotDictA, typeof(object));
            subPCalls.Add(formatCall);

            var compareCall = CookBook.MakeCall<object>("Equals", new Type[] { typeof(object), typeof(object) });
            compareCall.PersistentArguments[0].ToRetVal(subPCalls.IndexOf(formatCall), typeof(object));
            compareCall.PersistentArguments[1].FSetType(PersistentArgumentType.String);
            compareCall.PersistentArguments[1].FSetString("System.Object");
            subPCalls.Add(compareCall);

            subPCalls.AddDebugLog("dict is"); subPCalls.AddDebugLog(subPCalls.IndexOf(formatCall));
            subPCalls.AddDebugLog("result is"); subPCalls.AddDebugLog(subPCalls.IndexOf(compareCall));

            var decideCallA = CookBook.MakeCall<GameObject>("SetActive", dictCreateEvt.gameObject, typeof(bool));
            decideCallA.PersistentArguments[0].ToRetVal(subPCalls.IndexOf(compareCall), typeof(bool));
            subPCalls.Add(decideCallA);

            var burnfuseCall = CookBook.MakeCall<GameObject>("SetActive", srt.gameObject, typeof(bool));
            burnfuseCall.PersistentArguments[0].Bool = false;
            subPCalls.Add(burnfuseCall);
        }

        // call subroutine and return
        list.AddDebugLog("to call dict ensurance");

        var invCall = CookBook.MakeCall<GameObject>("SetActive", subRoot.gameObject, typeof(bool));
        invCall.PersistentArguments[0].Bool = true;
        list.Add(invCall);
        return list.Count - 1;
    }

    public static Dictionary<string, object> TestDict = new Dictionary<string, object>() { { "hi", "hello" } };
}
public static class TypeTranslator
{
    private static Dictionary<Type, string> _defaultDictionary = new Dictionary<System.Type, string>
    {
        {typeof(int), "int"},
        {typeof(uint), "uint"},
        {typeof(long), "long"},
        {typeof(ulong), "ulong"},
        {typeof(short), "short"},
        {typeof(ushort), "ushort"},
        {typeof(byte), "byte"},
        {typeof(sbyte), "sbyte"},
        {typeof(bool), "bool"},
        {typeof(float), "float"},
        {typeof(double), "double"},
        {typeof(decimal), "decimal"},
        {typeof(char), "char"},
        {typeof(string), "string"},
        {typeof(object), "object"},
        {typeof(void), "void"}
    };
    public static Dictionary<string, Type> SimpleNames2Types = _defaultDictionary.ToDictionary(x => x.Value, x => x.Key);

    public static string GetFriendlyName(this Type type, Dictionary<Type, string> translations)
    {
        if (translations.TryGetValue(type, out string name))
            return name;
        else if (type.IsArray)
        {
            var rank = type.GetArrayRank();
            var commas = rank > 1
                ? new string(',', rank - 1)
                : "";

            return translations[type] = GetFriendlyName(type.GetElementType(), translations) + $"[{commas}]";
        }
        else if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(Nullable<>))
            return translations[type] = type.GetGenericArguments()[0].GetFriendlyName() + "?";
        else if (type.IsGenericType)
            return translations[type] = type.Name.Split('`')[0] + "<" + string.Join(", ", type.GetGenericArguments().Select(x => GetFriendlyName(x)).ToArray()) + ">";
        else
            return translations[type] = type.Name;
    }

    public static string GetFriendlyName(this Type type)
    {
        return type.GetFriendlyName(_defaultDictionary); 
    }
}
#endif