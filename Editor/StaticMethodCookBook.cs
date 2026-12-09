#if UNITY_EDITOR
using NoodledEvents;
using SLZ.Marrow.VoidLogic;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UltEvents;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using static NoodledEvents.CookBook.NodeDef;
using static SLZ.Marrow.PuppetMasta.Muscle;


public class StaticMethodCookBook : CookBook
{
    public static NodeDef ObjExistsNode;
    public static NodeDef SysObjEqualNode;
    public static NodeDef SysObjRefEqualNode;
    public static NodeDef ObjDestroyNode;

    public static NodeDef GetCompDef;
    public static NodeDef GetTransfDef;
    public static NodeDef GetGobjDef;

    public static NodeDef LogNode;
    public static NodeDef StrNode;
    

    private Dictionary<MethodBase, NodeDef> MyDefs = new();
    static ThreadLocal<StringBuilder> st = new(() => new());
    static ThreadLocal<StringBuilder> dt = new(() => new());
    public override void CollectDefs(Action<IEnumerable<NodeDef>, float> progressCallback, Action completedCallback)
    {
        MyDefs.Clear();
        int i = 0;

        CancellationTokenSource cts = new();

        // Use ParallelOptions instance to store the CancellationToken
        ParallelOptions options = new()
        {
            CancellationToken = cts.Token,
            MaxDegreeOfParallelism = Environment.ProcessorCount
        };

        EditorApplication.quitting += () =>
        {
            cts.Cancel();
        };

        if (DisableHeavyCompilation)
        {
            completedCallback.Invoke();
            return;
        }

        MethodBase existsMethod = typeof(UnityEngine.Object).GetMethod("op_Implicit", (BindingFlags)60, null, new Type[] { typeof(UnityEngine.Object) }, null);
        MethodBase destroyMethod = typeof(UnityEngine.Object).GetMethod("Destroy", (BindingFlags)60, null, new Type[] { typeof(UnityEngine.Object) }, null);
        MethodBase objEqualMethod = typeof(object).GetMethod("Equals", UltEventUtils.AnyAccessBindings, null, new Type[] { typeof(object), typeof(object) }, null);
        MethodBase refEqMethod = typeof(object).GetMethod("ReferenceEquals", UltEventUtils.AnyAccessBindings, null, new Type[] { typeof(object), typeof(object) }, null);

        MethodBase getCompMeth = typeof(Accessors).GetMethod("GetComponent", UltEventUtils.AnyAccessBindings, null, new Type[] { typeof(UnityEngine.Object), typeof(string) }, null);
        MethodBase getGobjMeth = typeof(Accessors).GetMethod("GetGameObject", UltEventUtils.AnyAccessBindings, null, new Type[] { typeof(Component) }, null);
        MethodBase getTransfMeth = typeof(Accessors).GetMethod("GetTransform", UltEventUtils.AnyAccessBindings, null, new Type[] { typeof(GameObject) }, null);

        MethodBase logMeth = typeof(UnityEngine.Debug).GetMethod("Log", UltEventUtils.AnyAccessBindings, null, new Type[] { typeof(object) }, null);
        
        MethodBase strMeth = typeof(string).GetMethod("Format", UltEventUtils.AnyAccessBindings, null, new Type[] { typeof(string), typeof(object) }, null);

        
        var p = Task.Run(() => Parallel.ForEach<Type>(UltNoodleEditor.SearchableTypes, options, (t) =>
        {
            var newDefs = new List<NodeDef>();
            var searchText = st.Value;
            var descriptiveText = dt.Value;
            try
            {
                newDefs.Clear();
                void Nodeify(MethodBase meth)
                {
                    if (meth.IsConstructor && typeof(Attribute).IsAssignableFrom(t)) return;
                    if (meth.DeclaringType != t && !meth.DeclaringType.IsConstructedGenericType) return;

                    searchText.Clear(); descriptiveText.Clear();
                    searchText.Add("static ", t.GetFriendlyName(), ".", meth.Name);
                    descriptiveText.Add("static ", meth.GetReturnType().GetFriendlyName(), " ", t.Namespace, ".", t.GetFriendlyName(), ".", meth.Name);

                    var parames = meth.GetParameters();
                    if (parames.Length == 0) descriptiveText.Add("()");
                    else
                    {
                        if (!meth.IsConstructor)
                        {
                            var gargs = meth.GetGenericArguments();
                            if (gargs.Length != 0)
                            {
                                descriptiveText.Add("<");
                                searchText.Add("<");
                                foreach (var garg in gargs)
                                {
                                    searchText.Add(garg.Name);
                                    descriptiveText.Add(garg.Name);
                                }
                                descriptiveText.Length -= 2;
                                searchText.Length -= 2;
                                searchText.Add(">");
                                descriptiveText.Add(">");
                            }
                        }

                        descriptiveText.Add("(");
                        searchText.Add("(");
                        foreach (var param in parames)
                        {
                            searchText.Add(param.ParameterType.GetFriendlyName(), ", ");
                            descriptiveText.Add(param.ParameterType.GetFriendlyName(), " ", param.Name, ", ");
                        }
                        descriptiveText.Length -= 2;
                        searchText.Length -= 2;
                        descriptiveText.Add(")");
                        searchText.Add(")");
                    }

                    descriptiveText.Add(", ", t.Assembly.FullName.Split(',')[0]);


                    var newDef = new NodeDef(this, t.GetFriendlyName() + "." + (meth.IsConstructor ? meth.Name[..] : meth.Name),
                        inputs: () => ObjectMethodCookBook.Method2InputPins(meth),
                        outputs: () => ObjectMethodCookBook.Method2OutputPins(meth),
                        bookTag: new SerializedMethod() { Method = meth }.ToJson(),
                        searchTextOverride: searchText.ToString(),
                        tooltipOverride: descriptiveText.ToString());
                    newDefs.Add(newDef);
                    if (meth == existsMethod) ObjExistsNode = newDef;
                    if (meth == objEqualMethod) SysObjEqualNode = newDef;
                    if (meth == destroyMethod) ObjDestroyNode = newDef;
                    if (meth == refEqMethod) SysObjRefEqualNode = newDef;

                    if (meth == getGobjMeth) GetGobjDef = newDef;
                    if (meth == getTransfMeth) GetTransfDef = newDef;
                    if (meth == getCompMeth) GetCompDef = newDef;

                    if (meth == refEqMethod) SysObjRefEqualNode = newDef;
                    if (meth == logMeth) LogNode = newDef;
                    if (meth == strMeth) StrNode = newDef;

                    
                    UltNoodleEditor.MainThread.Enqueue(() => MyDefs.Add(meth, newDef));
                }
                foreach (var meth in t.GetMethods((BindingFlags)56))
                    Nodeify(meth);
                foreach (var ctor in t.GetConstructors((BindingFlags)52))
                    Nodeify(ctor);
                progressCallback.Invoke(newDefs, (++i / (float)UltNoodleEditor.SearchableTypes.Length));
            }
            catch (TypeLoadException) { }
            catch (Exception ex) { Debug.LogException(ex); throw ex; }
        }));
        p.ContinueWith(t => completedCallback.Invoke());
    }
    
    public override void CompileNode(UltEventBase evt, SerializedNode node, Transform dataRoot)
    {
        evt.EnsurePCallList();
        base.CompileNode(evt, node, dataRoot);

        // just pass compilation off to the Object Method Cook Book (I repurposed it :3 techdebt my beloved)
        ObjectMethodCookBook.Instance.CompileNode(evt, node, dataRoot);
    }

    public override Dictionary<string, NodeDef> GetAlternatives(SerializedNode node)
    {
        Type srcType = null;
        if (node.Book == this || node.Book.name == "ObjectMethodCookBook")
        {
            SerializedMethod meth = JsonUtility.FromJson<SerializedMethod>(node.BookTag);
            srcType = meth.Method.DeclaringType;
        }
        else if (node.Book.name == "ObjectFieldCookBook")
        {
            SerializedField srcField = JsonUtility.FromJson<SerializedField>(node.BookTag);
            srcType = srcField.Field.DeclaringType;
        }
        else return null;
        Dictionary<string, NodeDef> o = new();
        // figure node method

        List<Type> relatives = new List<Type> { srcType };
        Type cur = srcType;
        while (cur != typeof(object))
        {
            cur = cur.BaseType;
            relatives.Add(cur);
        }
        relatives.Add(cur);

        foreach (var t in relatives)
        {
            string tName = t.GetFriendlyName();
            PropertyInfo[] props = t.GetProperties(UltEventUtils.AnyAccessBindings).Where(p=> (p.CanRead && p.GetMethod.IsStatic) || (p.CanWrite && p.SetMethod.IsStatic)).ToArray();
            MethodInfo[] meths = t.GetMethods(UltEventUtils.AnyAccessBindings).Where(m => m.IsStatic && !props.Any(p => p.GetMethod == m || p.SetMethod == m)).ToArray();
            ConstructorInfo[] ctors = t.GetConstructors((BindingFlags)52);
            
            foreach (var method in meths.Distinct())
            {
                if (!MyDefs.TryGetValue(method, out NodeDef def)) continue;

                // lets collapse each overload into a submenu!
                // also collapse "Injected" methods
                if (meths.Any(m => m.Name == method.Name && m != method))
                {
                    o.TryAdd(tName + "/Static/Methods/" + method.ReturnType.GetFriendlyName() + " " + def.SearchItem.text.Split('(').First() + "(...)/("
                        + string.Join(", ", method.GetParameters().Select(p => p.ParameterType.GetFriendlyName() + " " + p.Name)) + ")", def);
                }
                else
                    o.TryAdd(tName + "/Static/Methods/" + method.ReturnType.GetFriendlyName() + " " + def.SearchItem.text, def);
            }
            foreach (var prop in props)
            {
                if (prop.CanRead && MyDefs.TryGetValue(prop.GetMethod, out NodeDef getter))
                {
                    o.TryAdd(tName + "/Static/Properties/" + getter.SearchItem.text.Replace(".get_", ".").Split('(').First() + "/Get", getter);
                }
                if (prop.CanWrite && MyDefs.TryGetValue(prop.SetMethod, out NodeDef setter))
                {
                    o.TryAdd(tName + "/Static/Properties/" + setter.SearchItem.text.Replace(".set_", ".").Split('(').First() + "/Set", setter);
                }
            }
            foreach (var ctor in ctors)
            {
                if (MyDefs.TryGetValue(ctor, out NodeDef nod))
                    o.TryAdd(tName + "/Constructors/" + ctor.DeclaringType.GetFriendlyName() + ".ctor(" + string.Join(", ", ctor.GetParameters().Select(p => p.ParameterType.GetFriendlyName() + " " + p.Name)) + ")", nod);
            }
        }
        return o;
    }

    public override void VerifyNodeUI(UltNoodleNodeView nodeUI)
    {
        base.VerifyNodeUI(nodeUI);

        var style = nodeUI.Q("node-border").style;
        void SetColor(Color c)
        {
            style.borderBottomColor = c;
            style.borderLeftColor = c;
            style.borderRightColor = c;
            style.borderTopColor = c;
        }
        try
        {
            SerializedMethod meth = JsonUtility.FromJson<SerializedMethod>(nodeUI.Node.BookTag);
            if (!meth.Method.ContainsGenericParameters && !meth.Method.DeclaringType.ContainsGenericParameters)
            if (meth.Method.DeclaringType?.Namespace?.StartsWith("System") ?? false)
            {
                if (meth.Method.DeclaringType.Namespace.Contains("Numerics"))
                    SetColor(Color.red * .5f);
                else
                    SetColor(Color.blue * .5f);
            } else if (meth.Method.DeclaringType == typeof(Vector3))
                    SetColor(Color.blue * .5f);


            var titleRoot = nodeUI.Q("title");

            if (typeof(UnityEngine.Object).IsAssignableFrom(meth.Method.DeclaringType) && titleRoot[0].name != "Icon")
            {
                var icon = EditorGUIUtility.ObjectContent(null, meth.Method.DeclaringType)?.image;
                if (icon != null)
                {
                    var img = new VisualElement();
                    img.style.backgroundImage = (StyleBackground)icon;
                    var t = nodeUI.Q("title");
                    t.Add(img);
                    img.SendToBack();
                    img.name = "Icon";
                    img.style.minWidth = 20;
                    img.style.marginLeft = 5;
                    img.style.marginTop = 8;
                    img.style.maxHeight = 20;
                    t[1].style.marginLeft = 2;
                    t.style.justifyContent = Justify.FlexStart;
                    var spacer = new VisualElement();
                    spacer.style.flexGrow = 1;
                    spacer.name = "spacer";
                    t.Insert(2, spacer);
                }
            }
        }
        catch (Exception ex) 
        {
            Debug.LogError("[NoodledEvents]: Error Verifying node UI! \n Node Booktag: " + (nodeUI?.Node?.BookTag ?? "null"));
            Debug.LogException(ex);
        }
    }
}
#endif
