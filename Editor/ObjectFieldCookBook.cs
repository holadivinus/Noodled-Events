#if UNITY_EDITOR
using Newtonsoft.Json;
using NoodledEvents;
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using UltEvents;
using UnityEditor;
using UnityEngine;
using static NoodledEvents.CookBook.NodeDef;


public class ObjectFieldCookBook : CookBook
{
    private Dictionary<FieldInfo, (NodeDef, NodeDef)> MyDefs = new();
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
        var p = Task.Run(() => Parallel.ForEach<Type>(UltNoodleEditor.SearchableTypes, options, (t) =>
        {

            try
            {
                List<NodeDef> newDefs = new();
                foreach (var field in t.GetFields(UltEventUtils.AnyAccessBindings))
                {
                    if (field.DeclaringType.ContainsGenericParameters)
                    {
                        var gatter =
                        (new NodeDef(this, $"{t.GetFriendlyName()}.getf_{field.Name}",
                            inputs: () =>
                            {
                                var gar = field.DeclaringType.GetGenericArguments();
                                Pin[] o = new Pin[gar.Length];
                                for (int j = 0; j < gar.Length; j++)
                                {
                                    Type t = gar[j];
                                    o[j] = new Pin(t.Name, typeof(Type));
                                }
                                return o;
                            },
                            outputs: () => Array.Empty<Pin>(),
                            bookTag: JsonUtility.ToJson(new SerializedField() { Field = field }),
                            tooltipOverride: $"{t.Namespace}.{t.GetFriendlyName()}.getf_{field.Name}",
                            searchTextOverride: (field.IsStatic ? $"static {t.GetFriendlyName()}.getf_{field.Name}" : string.Empty))
                        );
                        newDefs.Add(gatter);
                        var satter =
                        (new NodeDef(this, $"{t.GetFriendlyName()}.setf_{field.Name}",
                            inputs: () =>
                            {
                                var gar = field.DeclaringType.GetGenericArguments();
                                Pin[] o = new Pin[gar.Length];
                                for (int j = 0; j < gar.Length; j++)
                                {
                                    Type t = gar[j];
                                    o[j] = new Pin(t.Name, typeof(Type));
                                }
                                return o;
                            },
                            outputs: () => Array.Empty<Pin>(),
                            bookTag: JsonUtility.ToJson(new SerializedField() { Field = field }),
                            tooltipOverride: $"{t.Namespace}.{t.GetFriendlyName()}.setf_{field.Name}, {t.Assembly.FullName.Split(',')[0]}",
                            searchTextOverride: (field.IsStatic ? $"static {t.GetFriendlyName()}.setf_{field.Name}" : string.Empty))
                        );
                        newDefs.Add(satter);
                        UltNoodleEditor.MainThread.Enqueue(() => MyDefs.Add(field, (gatter, satter)));
                        continue;
                    }
                    var getter =
                        (new NodeDef(this, $"{t.GetFriendlyName()}.getf_{field.Name}",
                            inputs: () => field.IsStatic ? new Pin[] { new Pin("Get") } : new Pin[] { new Pin("Get"), new Pin(t.GetFriendlyName(), t) },
                            outputs: () => new[] { new NodeDef.Pin("got"), new NodeDef.Pin(field.Name, field.FieldType) },
                            bookTag: JsonUtility.ToJson(new SerializedField() { Field = field }),
                            tooltipOverride: $"{t.Namespace}.{t.GetFriendlyName()}.getf_{field.Name}",
                            searchTextOverride: (field.IsStatic ? $"static {t.GetFriendlyName()}.getf_{field.Name}" : string.Empty))
                        );
                    newDefs.Add(getter);
                    var setter =
                    (new NodeDef(this, $"{t.GetFriendlyName()}.setf_{field.Name}",
                        inputs: () => field.IsStatic ? new Pin[] { new Pin("Set"), new NodeDef.Pin(field.Name, field.FieldType) } : new Pin[] { new Pin("Set"), new Pin(t.GetFriendlyName(), t), new NodeDef.Pin(field.Name, field.FieldType) },
                        outputs: () => new[] { new NodeDef.Pin("sot") },
                        bookTag: JsonUtility.ToJson(new SerializedField() { Field = field }),
                        tooltipOverride: $"{t.Namespace}.{t.GetFriendlyName()}.setf_{field.Name}, {t.Assembly.FullName.Split(',')[0]}",
                            searchTextOverride: (field.IsStatic ? $"static {t.GetFriendlyName()}.setf_{field.Name}" : string.Empty))
                    );
                    newDefs.Add(setter);
                    UltNoodleEditor.MainThread.Enqueue(() => MyDefs.Add(field, (getter, setter)));
                }
                progressCallback.Invoke(newDefs, (++i / (float)UltNoodleEditor.SearchableTypes.Length));
            }
            catch (TypeLoadException) { };
            
        }));
        
        p.ContinueWith(t => completedCallback.Invoke());
    }
    
    public override void CompileNode(UltEventBase evt, SerializedNode node, Transform dataRoot)
    {
        base.CompileNode(evt, node, dataRoot);
        SerializedField field = JsonUtility.FromJson<SerializedField>(node.BookTag);
        evt.EnsurePCallList();

        bool setter = field.Field.IsStatic ? node.DataInputs.Length == 1 : node.DataInputs.Length == 2;

        if (!field.Field.IsStatic && node.DataInputs[0].Source != null) // reflection based fieldinfo
        {
            var fieldInfoStor = dataRoot.StoreComp<SystemObjectHolder>(field.Field.DeclaringType.Name + "." + field.Field.Name + " field cache");
            var fetcher = fieldInfoStor.transform.StoreComp<LifeCycleEvents>("getter");
            fetcher.gameObject.AddComponent<LifeCycleEvtEditorRunner>();
            fetcher.gameObject.SetActive(true);
            fetcher.EnableEvent.EnsurePCallList();
            var fetchEvt = fetcher.EnableEvent.PersistentCallsList;

            // enable cache
            int enabler = evt.PersistentCallsList.AddPCallInt(typeof(GameObject), "SetActive", fieldInfoStor.gameObject, typeof(bool));
            evt.PersistentCallsList[enabler].PersistentArguments[0].Bool = true;

            int decTyp = fetchEvt.FindOrAddGetTyper(field.Field.DeclaringType);
            int getFiel = fetchEvt.AddPCallInt(typeof(Reflectors), nameof(Reflectors.GetField), typeof(Type), typeof(string));
            fetchEvt[getFiel].PersistentArguments[0].ToRetVal(decTyp, typeof(Type));
            fetchEvt[getFiel].PersistentArguments[1].FSetType(PersistentArgumentType.String).FSetString(field.Field.Name);

            var methSetPcal = new PersistentCall();
            methSetPcal.FSetMethodName("set_HeldValue");
            methSetPcal.FSetTarget(fieldInfoStor);
            methSetPcal.FSetArguments(new PersistentArgument[] { new() });
            methSetPcal.PersistentArguments[0].ToRetVal(getFiel, typeof(object));
            fetchEvt.Add(methSetPcal);

            int nuke = fetchEvt.AddPCallInt(typeof(UnityEngine.Object), "DestroyImmediate", typeof(UnityEngine.Object));
            fetchEvt[nuke].PersistentArguments[0].ToObjVal(fetcher.gameObject, typeof(UnityEngine.Object));

            var fielGetPcal = new PersistentCall();
            fielGetPcal.FSetMethodName("get_HeldValue");
            fielGetPcal.FSetTarget(fieldInfoStor);
            evt.PersistentCallsList.Add(fielGetPcal);
            int filGet = evt.PersistentCallsList.Count - 1;

            if (setter)
            {
                int setCall = evt.PersistentCallsList.AddPCallInt(typeof(Reflectors), nameof(Reflectors.SetFieldValue), typeof(FieldInfo), typeof(object), typeof(object));
                var pcall = evt.PersistentCallsList[setCall];
                evt.PersistentCallsList[setCall].PersistentArguments[0].ToRetVal(filGet, typeof(FieldInfo));
                node.DataInputs[0].QuickCompile(evt, pcall, 1, dataRoot);
                node.DataInputs[1].QuickCompile(evt, pcall, 2, dataRoot);
            } else
            {  
                int getCall = evt.PersistentCallsList.AddPCallInt(typeof(Reflectors), nameof(Reflectors.GetFieldValue), typeof(FieldInfo), typeof(object));
                var pcall = evt.PersistentCallsList[getCall];
                evt.PersistentCallsList[getCall].PersistentArguments[0].ToRetVal(filGet, typeof(FieldInfo));
                node.DataInputs[0].QuickCompile(evt, pcall, 1, dataRoot);
                node.DataOutputs[0].CompEvt = evt;
                node.DataOutputs[0].CompCall = pcall;
            }

            node.CompileNext(evt, dataRoot);
            return;
        }
        
        if (setter)
        {
            var setCall = new PersistentCall();
            setCall.FSetMethodName((field.Field.IsStatic ? field.Field.DeclaringType.AssemblyQualifiedName + "." : string.Empty ) + field.Field.Name + "=");
            setCall.FSetArguments(new PersistentArgument[] { new PersistentArgument() });
            if (!field.Field.IsStatic) 
                setCall.FSetTarget(node.DataInputs[0].DefaultObject);
            node.DataInputs[field.Field.IsStatic ? 0 : 1].QuickCompile(field.Field.FieldType, evt, setCall, 0, dataRoot);
            evt.PersistentCallsList.Add(setCall);

            node.CompileNext(evt, dataRoot);
            return;
        }
        else 
        {
            var getCall = new PersistentCall();
            getCall.FSetMethodName((field.Field.IsStatic ? field.Field.DeclaringType.AssemblyQualifiedName + "." : string.Empty) + field.Field.Name + "=");
            if (!field.Field.IsStatic)
                getCall.FSetTarget(node.DataInputs[0].DefaultObject);
            node.DataOutputs[0].CompEvt = evt;
            node.DataOutputs[0].CompCall = getCall;
            evt.PersistentCallsList.Add(getCall);

            node.CompileNext(evt, dataRoot);
            return;
        }
    }

    public override Dictionary<string, NodeDef> GetAlternatives(SerializedNode node)
    {
        Type srcType = null;
        if (node.Book == this)
        {
            SerializedField srcField = JsonUtility.FromJson<SerializedField>(node.BookTag);
            srcType = srcField.Field.DeclaringType;
        }
        else if (node.Book.GetType() == typeof(ObjectMethodCookBook) || node.Book.GetType() == typeof(StaticMethodCookBook))
        {
            SerializedMethod meth = JsonUtility.FromJson<SerializedMethod>(node.BookTag);
            srcType = meth.Method.DeclaringType;
        }
        else return null;

        Dictionary<string, NodeDef> o = new();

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
            if (typeof(UnityEngine.Object).IsAssignableFrom(t) && !typeof(MonoBehaviour).IsAssignableFrom(t) && !typeof(ScriptableObject).IsAssignableFrom(t))
                continue;

            string tName = t.GetFriendlyName();
            foreach (var field in t.GetFields(UltEventUtils.AnyAccessBindings))
            {
                if (field.DeclaringType != t) continue;

                // reflection :)
                //if (!(typeof(UnityEngine.Object).IsAssignableFrom(field.FieldType) || field.FieldType == typeof(string) || field.FieldType == typeof(int) || field.FieldType == typeof(float) || field.FieldType == typeof(bool))) continue;
                //if (field.GetCustomAttribute<NonSerializedAttribute>() != null) continue;
                //if (!(field.IsPublic || field.GetCustomAttribute<SerializeField>() != null)) continue;

                if (!MyDefs.TryGetValue(field, out (NodeDef, NodeDef) nodes)) continue;

                if (!field.IsStatic)
                {
                    o.TryAdd(tName + "/Fields/" + field.FieldType.GetFriendlyName() + " " + field.Name.Replace('_', ' ') + "/Get", nodes.Item1);
                    o.TryAdd(tName + "/Fields/" + field.FieldType.GetFriendlyName() + " " + field.Name.Replace('_', ' ') + "/Set", nodes.Item2);
                } else
                {
                    o.TryAdd(tName + "/Static/Fields/" + field.FieldType.GetFriendlyName() + " " + field.Name.Replace('_', ' ') + "/Get", nodes.Item1);
                    o.TryAdd(tName + "/Static/Fields/" + field.FieldType.GetFriendlyName() + " " + field.Name.Replace('_', ' ') + "/Set", nodes.Item2);
                }
            }
        }
        return o;
    }
    public override void SwapConnections(SerializedNode oldNode, SerializedNode newNode)
    {
        base.SwapConnections(oldNode, newNode);

        if (oldNode.DataInputs.Length > 0 && newNode.DataInputs.Length > 0)
        {
            if (oldNode.DataInputs[0].Source != null)
            {
                if (newNode.DataInputs[0].Type.Type.IsAssignableFrom(oldNode.DataInputs[0].Source.Type))
                    oldNode.DataInputs[0].Source.Connect(newNode.DataInputs[0]);
            }
            else newNode.DataInputs[0].DefaultObject = oldNode.DataInputs[0].DefaultObject;
        }
    }
    public override void PostCompile(SerializedBowl bowl) 
    {
    }
}
#endif
