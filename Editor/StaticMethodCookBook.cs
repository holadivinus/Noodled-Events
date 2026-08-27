#if UNITY_EDITOR
using NoodledEvents;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using UltEvents;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using static NoodledEvents.CookBook.NodeDef;


public class StaticMethodCookBook : CookBook
{
    private Dictionary<MethodInfo, NodeDef> MyDefs = new();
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

        var p = Task.Run(() => Parallel.ForEach<Type>(UltNoodleEditor.SearchableTypes, options, (t) =>
        {
            try
            {
                List<NodeDef> newDefs = new();
                foreach (var meth in t.GetMethods(UltEventUtils.AnyAccessBindings))
                {
                    if (meth.DeclaringType != t) continue;
                    if (!meth.IsStatic) continue;

                    string searchText = $"static {t.GetFriendlyName()}.{meth.Name}";
                    string descriptiveText = $"static {meth.ReturnType.GetFriendlyName()} {t.Namespace}.{t.GetFriendlyName()}.{meth.Name}";

                    var parames = meth.GetParameters();
                    if (parames.Length == 0) descriptiveText += "()";
                    else
                    {
                        if (meth.GetGenericArguments().Length != 0)
                        {
                            descriptiveText += "<";
                            searchText += "<";
                            foreach (var garg in meth.GetGenericArguments())
                            {
                                searchText += $"{garg.Name}, ";
                                descriptiveText += $"{garg.Name}, ";
                            }
                            descriptiveText = descriptiveText.Substring(0, descriptiveText.Length - 2);
                            searchText = searchText.Substring(0, searchText.Length - 2);
                            searchText += ">";
                            descriptiveText += ">";
                        }

                        descriptiveText += "(";
                        searchText += "(";
                        foreach (var param in parames)
                        {
                            searchText += $"{param.ParameterType.GetFriendlyName()}, ";
                            descriptiveText += $"{param.ParameterType.GetFriendlyName()} {param.Name}, ";
                        }
                        descriptiveText = descriptiveText.Substring(0, descriptiveText.Length - 2);
                        searchText = searchText.Substring(0, searchText.Length - 2);
                        descriptiveText += ")";
                        searchText += ")";
                    }

                    descriptiveText += $", {t.Assembly.FullName.Split(',')[0]}";


                    bool hasRefParam = false;
                    var y = meth.GetParameters();
                    for (int i = 0; i < y.Length; i++)
                    {
                        if (y[i].ParameterType.IsByRef)
                        {
                            hasRefParam = true;
                            break;
                        }
                    }
                    string execPinMsg = hasRefParam ? "Reflection Exec" : "Exec";
                    var newDef = new NodeDef(this, t.GetFriendlyName() + "." + meth.Name,
                        inputs: () =>
                        {
                            if (meth.ContainsGenericParameters) // shoot
                            {
                                Type[] targs = meth.DeclaringType.GetGenericArguments();
                                Type[] margs = meth.GetGenericArguments();
                                Pin[] genPins = new Pin[targs.Length + margs.Length];
                                for (int i = 0; i < targs.Length; i++)
                                    genPins[i] = new Pin(targs[i].Name, typeof(Type), true);
                                for (int i = targs.Length; i < (targs.Length + margs.Length); i++)
                                    genPins[i] = new Pin(margs[i - targs.Length].Name, typeof(Type), true);
                                return genPins;
                            }

                            var @params = meth.GetParameters();
                            if (@params == null || @params.Length == 0) return new Pin[] { new NodeDef.Pin(execPinMsg) };
                            return @params.Select(p => new Pin(p.GetParamName(brackets: true), p.ParameterType)).Prepend(new NodeDef.Pin(execPinMsg)).ToArray();
                        },
                        outputs: () =>
                        {
                            if (meth.ContainsGenericParameters)
                                return new Pin[0];

                            var pins = new List<Pin>() { new NodeDef.Pin("Done") };

                            if (meth.GetRetType() != typeof(void))
                                pins.Add( new NodeDef.Pin(meth.ReturnType.GetFriendlyName(), meth.ReturnType) );

                            var refparams = meth.GetParameters().Where(p => p.ParameterType.IsByRef);
                            foreach(var refparam in refparams)
                                pins.Add(new Pin(refparam.GetParamName(), refparam.ParameterType));
                            

                            return pins.ToArray();
                        },
                        bookTag: JsonUtility.ToJson(new SerializedMethod() { Method = meth }),
                        searchTextOverride: searchText,
                        tooltipOverride: descriptiveText);
                    newDefs.Add(newDef);
                    UltNoodleEditor.MainThread.Enqueue(() => MyDefs.Add(meth, newDef));
                }
                progressCallback.Invoke(newDefs, (++i / (float)UltNoodleEditor.SearchableTypes.Length));
            }
            catch (TypeLoadException) { }
        }));
        p.ContinueWith(t => completedCallback.Invoke());
    }
    
    public override void CompileNode(UltEventBase evt, SerializedNode node, Transform dataRoot)
    {
        base.CompileNode(evt, node, dataRoot);
        // figure node method
        SerializedMethod meth = JsonUtility.FromJson<SerializedMethod>(node.BookTag);

        // sanity check (AddComponent() leaves this field empty)
        if (evt.PersistentCallsList == null) evt.FSetPCalls(new());

        // check for ref params
        bool hasRefParam = false;
        var y = meth.Method.GetParameters();
        for (int i = 0; i < y.Length; i++)
        {
            if (y[i].ParameterType.IsByRef)
            {
                hasRefParam = true;
                break;
            }
        }
        if (hasRefParam || meth.Method.DeclaringType.IsConstructedGenericType || meth.Method.IsConstructedGenericMethod) // just pass compilation off to the Object Method Cook Book (I repurposed it :3 techdebt my beloved)
        {
            // no singleton pattern </3
            UltNoodleEditor.AllBooks.FirstOrDefault(b => b.GetType() == typeof(ObjectMethodCookBook))
                .CompileNode(evt, node, dataRoot);
            return;
        }


        // foreach input

        PersistentCall myCall = new PersistentCall(); // make my PCall
        myCall.SetMethod(meth.Method, null);
        if (node.DataInputs.Length > 0)
            myCall.FSetArguments(new PersistentArgument[node.DataInputs.Length]);


        for (int j = 0; j < node.DataInputs.Length; j++) // foreach node input
        {

            NoodleDataInput @in = node.DataInputs[j];
            @in.CompEvt = evt;
            @in.CompCall = myCall;

            if (@in.Source != null) // is connected
            {
                new PendingConnection(@in.Source, evt, myCall, j).Connect(dataRoot);
            } else
            {
                @in.CompArg = myCall.PersistentArguments[j] = new PersistentArgument(meth.Parameters[j]);

                // this input uses a default value!
                PersistentArgumentType t = PersistentArgumentType.None;
                if (node.DataInputs[j].ConstInput != PersistentArgumentType.None) // takes consts!
                {
                    t = node.DataInputs[j].ConstInput;
                    // force this arg to be the const lol, ui todo
                    myCall.PersistentArguments[j].FSetType(t);
                }
                else t = myCall.PersistentArguments[j].Type;

                switch (t)
                {
                    case PersistentArgumentType.Bool:
                        myCall.PersistentArguments[j].Bool = node.DataInputs[j].DefaultBoolValue;
                        break;
                    case PersistentArgumentType.String:
                        myCall.PersistentArguments[j].String = node.DataInputs[j].DefaultStringValue;
                        break;
                    case PersistentArgumentType.Int:
                        myCall.PersistentArguments[j].Int = node.DataInputs[j].DefaultIntValue;
                        break;
                    case PersistentArgumentType.Enum:
                        myCall.PersistentArguments[j].Enum = node.DataInputs[j].DefaultIntValue;
                        break;
                    case PersistentArgumentType.Float:
                        myCall.PersistentArguments[j].Float = node.DataInputs[j].DefaultFloatValue;
                        break;
                    case PersistentArgumentType.Vector2:
                        myCall.PersistentArguments[j].Vector2 = node.DataInputs[j].DefaultVector2Value;
                        break;
                    case PersistentArgumentType.Vector3:
                        myCall.PersistentArguments[j].Vector3 = node.DataInputs[j].DefaultVector3Value;
                        break;
                    case PersistentArgumentType.Vector4:
                        myCall.PersistentArguments[j].Vector4 = node.DataInputs[j].DefaultVector4Value;
                        break;
                    case PersistentArgumentType.Quaternion:
                        myCall.PersistentArguments[j].Quaternion = node.DataInputs[j].DefaultQuaternionValue;
                        break;
                    case PersistentArgumentType.Color:
                        myCall.PersistentArguments[j].Color = node.DataInputs[j].DefaultColorValue;
                        break;
                    case PersistentArgumentType.Color32:
                        myCall.PersistentArguments[j].Color32 = node.DataInputs[j].DefaultColorValue; // hope this implicitly casts well
                        break;
                    case PersistentArgumentType.Rect:
                        Vector4 v = node.DataInputs[j].DefaultVector4Value;
                        myCall.PersistentArguments[j].Rect = new Rect(v.x, v.y, v.z, v.w);
                        break;
                    case PersistentArgumentType.Object:
                        myCall.PersistentArguments[j].Object = node.DataInputs[j].DefaultObject;
                        myCall.PersistentArguments[j].FSetString(node.DataInputs[j].Type.Type.AssemblyQualifiedName);
                        break;
                }
            }
        }
        
        if (evt.PersistentCallsList == null) evt.FSetPCalls(new List<PersistentCall>());
        evt.PersistentCallsList.Add(myCall);
        // calls have been added/linked;
        // set compcall and compile next node.
        if (node.DataOutputs.Length > 0)
        {
            node.DataOutputs[0].CompEvt = evt;
            node.DataOutputs[0].CompCall = myCall;
        }
        var nextNode = node.FlowOutputs[0].Target?.Node;
        if (nextNode != null)
            nextNode.Book.CompileNode(evt, nextNode, dataRoot);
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
            if (meth.Method.DeclaringType.Namespace.StartsWith("System"))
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
