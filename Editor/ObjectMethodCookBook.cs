#if UNITY_EDITOR
using Newtonsoft.Json;
using NoodledEvents;
using SLZ.Marrow.Warehouse;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UltEvents;
using UnityEditor;
using UnityEngine;
using UnityEngine.Assertions.Must;
using UnityEngine.UIElements;
using static NoodledEvents.CookBook.NodeDef;


public class ObjectMethodCookBook : CookBook
{
    public static NodeDef TransformFindDef;
    
    public static ObjectMethodCookBook Instance => _i ??= UltNoodleEditor.AllBooks.FirstOrDefault(b => b.GetType() == typeof(ObjectMethodCookBook)) as ObjectMethodCookBook;
    private static ObjectMethodCookBook _i;

    private ConcurrentDictionary<string, NodeDef> MyDefs = new();

    static ThreadLocal<StringBuilder> st = new(() => new());
    static ThreadLocal<StringBuilder> dt = new(() => new());
    public override void CollectDefs(Action<IEnumerable<NodeDef>, float> progressCallback, Action completedCallback)
    {
        MyDefs.Clear();

        // This is bc unity calls do not work off-thread. When the wiki is rewritten it should be noted that node labels are only accurate to the settings that were set when generated.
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

        MethodInfo transformFindMeth = typeof(Transform).GetMethod("Find");

        var p = Task.Run(() => Parallel.ForEach<Type>(UltNoodleEditor.SearchableTypes, options,(t) =>
        {
            var newNodes = new List<NodeDef>(); 
            var searchText = st.Value; 
            var descriptiveText = dt.Value;
            try
            {
                newNodes.Clear();
                foreach (var meth in t.GetMethods((BindingFlags)52))
                {
                    if ((meth.DeclaringType != t && !meth.DeclaringType.IsConstructedGenericType) || !meth.NeedsInstance()) continue;
                    string json = new SerializedMethod() { Method = meth }.ToJson();
                    if (MyDefs.ContainsKey(json)) continue;
                    searchText.Clear();
                    searchText.Add(t.GetFriendlyName(), ".", meth.Name);
                    descriptiveText.Clear();
                    descriptiveText.Add(t.Namespace, ".", t.GetFriendlyName(), ".", meth.Name);

                    // make full name
                    var parames = meth.GetParameters();
                    if (parames.Length == 0) { descriptiveText.Add("()"); searchText.Add("()"); }
                    else
                    {
                        if (meth.GetGenericArguments().Length != 0)
                        {
                            descriptiveText.Add("<");
                            searchText.Add("<");
                            foreach (var garg in meth.GetGenericArguments())
                            {
                                searchText.Add(garg.Name, ", ");
                                descriptiveText.Add(garg.Name, ", ");
                            }
                            descriptiveText.Length -= 2;
                            searchText.Length -= 2;
                            searchText.Add(">");
                            descriptiveText.Add(">");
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

                    var newDef = new NodeDef(this, t.GetFriendlyName() + "." + meth.Name.Split('.').Last(),
                        inputs: () => Method2InputPins(meth),
                        outputs: () => Method2OutputPins(meth),
                        bookTag: json,
                        searchTextOverride: searchText.ToString(),
                        tooltipOverride: descriptiveText.ToString());
                    newNodes.Add(newDef);
                    if (meth == transformFindMeth) TransformFindDef = newDef;

                    MyDefs.TryAdd(newDef.BookTag, newDef);
                }
                progressCallback.Invoke(newNodes, (++i / (float)UltNoodleEditor.SearchableTypes.Length));
            }
            catch (TypeLoadException) { } // bro
        }));
        List<NodeDef> lastDefs = new();
        lastDefs.Add(new NodeDef(this, "flow.ult_swap",
            inputs: () => new Pin[] { new("") },
            outputs: () => new Pin[] { new("On Cache"), new("Post Cache"), new("Cached", typeof(UnityEngine.Object)) },
            bookTag: "UltSwap-Head",
            tooltipOverride: "Cache and Use a found UnityObject."));

        lastDefs.Add(new NodeDef(this, "flow.ult_swap_end",
            inputs: () => new Pin[] { new("Finish Cache"), new("Cached", typeof(UnityEngine.Object)) },
            outputs: () => new Pin[] { },
            bookTag: "UltSwap-Foot",
            tooltipOverride: "Caches an UnityObject for an Ultswap"));

        lastDefs.Add(new NodeDef(this, "flow.ult_swap_reset",
            inputs: () => new Pin[] { new("Reset Cache"), new("Re-cache Immediately?", typeof(bool), @const: true) },
            outputs: () => new Pin[] { },
            bookTag: "UltSwap-Reset",
            tooltipOverride: "Resets an Ultswap, use in the Post Cache exec."));

        progressCallback.Invoke(lastDefs, 0);

        p.ContinueWith(t => completedCallback.Invoke());
    }
    public static Pin[] Method2InputPins(MethodBase meth)
    {
        if (meth.ContainsGenericParameters) // shoot
        {
            Type[] targs = meth.DeclaringType.GetGenericArguments();
            Type[] margs = !meth.IsConstructor ? meth.GetGenericArguments() : Array.Empty<Type>();
            Pin[] genPins = new Pin[targs.Length + margs.Length];
            for (int i = 0; i < targs.Length; i++)
                genPins[i] = new Pin(targs[i].Name, typeof(Type), true);
            for (int i = targs.Length; i < (targs.Length + margs.Length); i++)
                genPins[i] = new Pin(margs[i - targs.Length].Name, typeof(Type), true);
            return genPins;
        }

        string execPinMsg = NeedsReflection(meth) ? "Reflection Exec" : "Exec";
        var @params = meth.GetParameters();
        if (@params == null || @params.Length == 0)
            return meth.NeedsInstance() ? new Pin[] { new NodeDef.Pin(execPinMsg), new Pin(meth.DeclaringType.GetFriendlyName(), meth.DeclaringType) } : new Pin[] { new Pin(execPinMsg) };

        int pinCount = (meth.NeedsInstance() ? 1 : 0) + meth.GetParameters().Length + 1;
        Pin[] o = new Pin[pinCount];
        int c = 0;
        o[c++] = new Pin(execPinMsg);
        if (meth.NeedsInstance()) o[c++] = new Pin(meth.DeclaringType.GetFriendlyName(), meth.DeclaringType);
        foreach (var p in meth.GetParameters())
            o[c++] = new Pin(p.Name, p.ParameterType.IsByRef ? p.ParameterType.GetElementType() : p.ParameterType);
        return o;
    }
    public static Pin[] Method2OutputPins(MethodBase meth)
    {
        if (meth.ContainsGenericParameters)
            return Array.Empty<Pin>();

        Type retType = meth.GetRetType();
        ParameterInfo[] paramz = meth.GetParameters();
        int pinCount = 1 + (retType != typeof(void) ? 1 : 0);
        foreach (var p in paramz)
            if (p.ParameterType.IsByRef) pinCount++;
        var pins = new Pin[pinCount];
        int c = 0;
        pins[c++] = new Pin("Done");
        if (retType != typeof(void))
            pins[c++] = new Pin(retType.GetFriendlyName(), retType);
        foreach (var p in paramz)
            if (p.ParameterType.IsByRef) pins[c++] = new Pin(p.Name, p.ParameterType.GetElementType());

        return pins;
    }

    private static bool NeedsReflection(MethodBase meth)
        => !meth.IsConstructor
          &&(meth.DeclaringType.IsConstructedGenericType
          || meth.IsConstructedGenericMethod
          || meth.GetParameters().Any(p => p.IsOut || p.ParameterType.IsByRef));
    
          
    public override void CompileNode(UltEventBase evt, SerializedNode node, Transform dataRoot)
    {
        base.CompileNode(evt, node, dataRoot);
        evt.EnsurePCallList();

        #region Ultswap Stuff
        if (!node.BookTag.StartsWith('{')) // UltSwap stuff
        {
            (Type storT, (MethodInfo get, MethodInfo set) methods) Storz = PendingConnection.CompStoragers[typeof(UnityEngine.Object)];
            switch (node.BookTag)
            {
                case "UltSwap-Head":
                    {
                        // Here's what the heirarchy will look like:
                        // bowl_generated/UltSwap/OnCache/OnEnable
                        // bowl_generated/UltSwap/PostCache/Safety/OnEnable
                        //
                        // on Invoke, we'll enable "bowl_generated/UltSwap/OnCache";
                        //    OnCache will run (finding the targ obj as the user specifies)
                        //    will "ultswap" "bowl_generated/UltSwap/PostCache"
                        //    will enable bowl_generated/UltSwap/PostCache/Safety
                        //    will kill itself (as an optimization)
                        //
                        // then we'll enable "bowl_generated/UltSwap/PostCache" (will only do final exec if OnCache succeeded! :>)

                        var swapRoot = dataRoot.StoreTransform("UltSwap");
                        swapRoot.gameObject.SetActive(true);
                        var onCache = swapRoot.StoreTransform("OnCache");
                        var onCacheEvt = onCache.StoreComp<LifeCycleEvents>("OnEnable");
                        onCacheEvt.gameObject.AddComponent<LifeCycleEvtEditorRunner>();
                        onCacheEvt.gameObject.SetActive(true);
                        var postCacheA = swapRoot.StoreTransform("PostCache");
                        var postCacheB = postCacheA.StoreTransform("Safety");
                        var postCache = postCacheB.StoreComp<LifeCycleEvents>("PostCache");
                        postCache.gameObject.SetActive(true);
                        postCache.gameObject.AddComponent<LifeCycleEvtEditorRunner>();
                        var BLXRStorager = swapRoot.StoreComp(Storz.Item1, "Obj Storage");
                        Storz.methods.set.Invoke(BLXRStorager, new[] { node.Bowl.EventHolder });

                        // activate OnCache
                        var pcal1 = new PersistentCall(SetActive, onCache.gameObject);
                        pcal1.PersistentArguments[0].Bool = true;
                        evt.PersistentCallsList.Add(pcal1);
                        // reset
                        var pcala = new PersistentCall(SetActive, onCache.gameObject);
                        pcala.PersistentArguments[0].Bool = false;
                        evt.PersistentCallsList.Add(pcala);

                        // Try Invoke PostCache
                        var pcal2 = new PersistentCall(SetActive, postCacheA.gameObject);
                        pcal2.PersistentArguments[0].Bool = true;
                        evt.PersistentCallsList.Add(pcal2);
                        // reset
                        var pcal3 = new PersistentCall(SetActive, postCacheA.gameObject);
                        pcal3.PersistentArguments[0].Bool = false;
                        evt.PersistentCallsList.Add(pcal3);


                        // Compile PostCache, having the Cache Output being BLXR Getter
                        node.DataOutputs[0].CompEvt = postCache.EnableEvent;
                        postCache.EnableEvent.FSetPCalls(new List<PersistentCall>());
                        postCache.EnableEvent.PersistentCallsList.Add(node.DataOutputs[0].CompCall = new PersistentCall(Storz.methods.get, BLXRStorager));

                        var postCacheNode = node.FlowOutputs[1].Target?.Node;
                        if (postCacheNode != null)
                            postCacheNode.Book.CompileNode(postCache.EnableEvent, postCacheNode, postCache.gameObject.transform);

                        // compile the footer
                        var onCacheNode = node.FlowOutputs[0].Target?.Node;
                        if (onCacheNode != null)
                        {
                            onCacheEvt.EnableEvent.FSetPCalls(new List<PersistentCall>());
                            onCacheNode.Book.CompileNode(onCacheEvt.EnableEvent, onCacheNode, onCacheEvt.gameObject.transform);
                        }
                        break;
                    }
                case "UltSwap-Foot":
                    {
                        // this node will seek up to its head;
                        // find the bowl_generated/UltSwap/PostCache event;
                        // generate ult-swapping code for all descending evts that ref Head's "Cached" output

                        // find first "OnCache" in parents!
                        Transform p = dataRoot.transform;
                        while (p != null && p.gameObject.name != "OnCache")
                            p = p.parent;
                        if (p == null) return; // user error lol

                        var fakeVar = p.parent.GetChild(2).GetComponent(Storz.storT);

                        // if a PCall has this as its source, it needs to be retargetted.
                        UnityEngine.Object SourceMarker = (UnityEngine.Object)Storz.methods.get.Invoke(fakeVar, null);

                        
                        int fakeID;
                        {
                            int mkJson = evt.PersistentCallsList.AddPCallInt(typeof(JsonUtility), "ToJson", typeof(object));
                            evt.PersistentCallsList[mkJson].PersistentArguments[0].ToObjVal(fakeVar, typeof(object));
                            int cutStart = evt.PersistentCallsList.AddPCallInt(typeof(Accessors), nameof(Accessors.Replace), typeof(string), typeof(string), typeof(string));
                            evt.PersistentCallsList[cutStart].PersistentArguments[0].ToRetVal(mkJson, typeof(string));
                            evt.PersistentCallsList[cutStart].PersistentArguments[1].String = "{\"heldValue\":{";
                            evt.PersistentCallsList[cutStart].PersistentArguments[2].String = string.Empty;
                            int cutEnd = evt.PersistentCallsList.AddPCallInt(typeof(Accessors), nameof(Accessors.Replace), typeof(string), typeof(string), typeof(string));
                            evt.PersistentCallsList[cutEnd].PersistentArguments[0].ToRetVal(cutStart, typeof(string));
                            evt.PersistentCallsList[cutEnd].PersistentArguments[1].String = "}}";
                            evt.PersistentCallsList[cutEnd].PersistentArguments[2].String = string.Empty;

                            fakeID = cutEnd;
                        }

                        var blxrChange = new PersistentCall(Storz.methods.set, fakeVar);
                        evt.PersistentCallsList.Add(blxrChange);
                        node.DataInputs[0].QuickCompile(evt, blxrChange, 0, dataRoot);

                        int realID;
                        {
                            int mkJson = evt.PersistentCallsList.AddPCallInt(typeof(JsonUtility), "ToJson", typeof(object));
                            evt.PersistentCallsList[mkJson].PersistentArguments[0].ToObjVal(fakeVar, typeof(object));
                            int cutStart = evt.PersistentCallsList.AddPCallInt(typeof(Accessors), nameof(Accessors.Replace), typeof(string), typeof(string), typeof(string));
                            evt.PersistentCallsList[cutStart].PersistentArguments[0].ToRetVal(mkJson, typeof(string));
                            evt.PersistentCallsList[cutStart].PersistentArguments[1].String = "{\"heldValue\":{";
                            evt.PersistentCallsList[cutStart].PersistentArguments[2].String = string.Empty;
                            int cutEnd = evt.PersistentCallsList.AddPCallInt(typeof(Accessors), nameof(Accessors.Replace), typeof(string), typeof(string), typeof(string));
                            evt.PersistentCallsList[cutEnd].PersistentArguments[0].ToRetVal(cutStart, typeof(string));
                            evt.PersistentCallsList[cutEnd].PersistentArguments[1].String = "}}";
                            evt.PersistentCallsList[cutEnd].PersistentArguments[2].String = string.Empty;

                            realID = cutEnd;
                        }

                        // now we'll tojson all descendent comps that ref SourceMarker.
                        foreach (Component comp in p.parent.GetChild(1).GetComponentsInChildren<Component>(true))
                        {
                            foreach (var compField in comp.GetType().GetFields(UltEventUtils.AnyAccessBindings))
                            {
                                if (typeof(UltEventBase).IsAssignableFrom(compField.FieldType)) // this field is an ultevent!
                                {
                                    // So, we'll do the whole shebang with this comp.

                                    // ToJson this comp:
                                    var toJson = new PersistentCall(typeof(JsonUtility).GetMethod("ToJson", new Type[] { typeof(object) }), null);
                                    toJson.PersistentArguments[0].FSetType(PersistentArgumentType.Object).Object = comp;
                                    evt.PersistentCallsList.Add(toJson);
                                    // Replace old ID with new 
                                    var replaceIDcall = evt.PersistentCallsList.AddPCallInt(typeof(Accessors), nameof(Accessors.Replace), typeof(string), typeof(string), typeof(string));
                                    evt.PersistentCallsList[replaceIDcall].FSetArguments(
                                        new PersistentArgument().ToRetVal(evt.PersistentCallsList.Count - 2, typeof(string)),
                                        new PersistentArgument().ToRetVal(fakeID, typeof(string)),
                                        new PersistentArgument().ToRetVal(realID, typeof(string))
                                        );
                                    // FromJson this comp:
                                    var fromJson = new PersistentCall(typeof(JsonUtility).GetMethod("FromJsonOverwrite", new Type[] { typeof(string), typeof(object) }), null);
                                    fromJson.PersistentArguments[0].ToRetVal(evt.PersistentCallsList.Count - 1, typeof(string));
                                    fromJson.PersistentArguments[1].FSetType(PersistentArgumentType.Object).Object = comp;
                                    evt.PersistentCallsList.Add(fromJson);

                                    break; // move to next comp
                                }
                            }
                        }
                        // enable PostCache's safety, so it'll get called by head in all future invokes:
                        var safetyOff = new PersistentCall(SetActive, p.parent.GetChild(1).GetChild(0).gameObject);
                        safetyOff.PersistentArguments[0].Bool = true;
                        evt.PersistentCallsList.Add(safetyOff);

                        // and finally delete ourself
                        // okay editor hates deleting for a multitude of reasons, so we'll just deactivate lol
                        var deactivation = new PersistentCall(SetActive, p.GetChild(0).gameObject);
                        deactivation.PersistentArguments[0].Bool = false;
                        evt.PersistentCallsList.Add(deactivation);

                        break;
                    }
                case "UltSwap-Reset":
                    {
                        // bowl_generated/UltSwap/OnCache/OnEnable
                        // bowl_generated/UltSwap/PostCache/Safety/OnEnable
                        // this one is stored somewhere in PostCache;
                        // We'll seek upwards untill we find Safety with PostCache above

                        Transform p = dataRoot.transform;
                        while (p != null && p.name != "Safety") // again we need a more "secure" system for in-book tagging.
                            p = p.parent;
                        if (p == null) return; //user error lol 3000

                        // turn safety back on (aka disabled
                        var safeOff = new PersistentCall(SetActive, p.gameObject);
                        safeOff.PersistentArguments[0].Bool = false;
                        evt.PersistentCallsList.Add(safeOff);

                        // tell OnEnable that recaching is go. :)
                        var OnCache = p.parent.parent.GetChild(0).GetChild(0).gameObject;
                        var cacheOn = new PersistentCall(SetActive, OnCache);
                        cacheOn.PersistentArguments[0].Bool = true;
                        evt.PersistentCallsList.Add(cacheOn);

                        // turn off postcache preemtively (since root hasn't yet :/
                        var postcacheOff = new PersistentCall(SetActive, p.parent.gameObject);
                        postcacheOff.PersistentArguments[0].Bool = false;
                        evt.PersistentCallsList.Add(postcacheOff);

                        if (node.DataInputs[0].DefaultBoolValue)
                        {
                            var reset = dataRoot.StoreTransform("off").StoreComp<LifeCycleEvents>("Reset");
                            reset.gameObject.AddComponent<LifeCycleEvtEditorRunner>();
                            reset.EnableEvent.FSetPCalls(new());
                            reset.gameObject.SetActive(true);

                            //  real resetcall
                            var resetCall = new PersistentCall(typeof(UnityEngine.Object).GetMethod("Instantiate", new Type[] { typeof(UnityEngine.Object), typeof(Transform) }), reset);
                            resetCall.PersistentArguments[0].Object = reset.gameObject;
                            resetCall.PersistentArguments[1].Object = null;
                            resetCall.PersistentArguments[1].FSetString(typeof(Transform).AssemblyQualifiedName);
                            evt.PersistentCallsList.Add(resetCall);

                            // now we on-off cache;
                            var rs1 = new PersistentCall(SetActive, OnCache.transform.parent.gameObject);
                            rs1.PersistentArguments[0].Bool = true;
                            reset.EnableEvent.PersistentCallsList.Add(rs1);

                            var rs2 = new PersistentCall(SetActive, OnCache.transform.parent.gameObject);
                            rs2.PersistentArguments[0].Bool = false;
                            reset.EnableEvent.PersistentCallsList.Add(rs2);
                            // then on-off postcache.
                            var rs3 = new PersistentCall(SetActive, p.parent.gameObject);
                            rs3.PersistentArguments[0].Bool = true;
                            reset.EnableEvent.PersistentCallsList.Add(rs3);

                            var rs4 = new PersistentCall(SetActive, p.parent.gameObject);
                            rs4.PersistentArguments[0].Bool = false;
                            reset.EnableEvent.PersistentCallsList.Add(rs4);

                            //var dbg = new PersistentCall(typeof(Debug).GetMethod("Log", new Type[] { typeof(object) }), null);
                            //dbg.PersistentArguments[0].FSetType(PersistentArgumentType.String).FSetString("aaa");
                            //reset.EnableEvent.PersistentCallsList.Add(dbg);
                            var del = new PersistentCall(typeof(UnityEngine.Object).GetMethod("DestroyImmediate", new Type[] { typeof(UnityEngine.Object) }), null);
                            del.PersistentArguments[0].Object = reset.gameObject;
                            reset.EnableEvent.PersistentCallsList.Add(del);
                        }
                        // do note that sadly, this behavior cannot loop. use a while loop
                        break;
                    }
            }
            return;
        }
        #endregion

        // figure node method
        SerializedMethod meth = JsonUtility.FromJson<SerializedMethod>(node.BookTag);

        // die if attempting to compile a node with const null for instance targ
        if (meth.Method.NeedsInstance())
            if (node.DataInputs[0].Source == null && !node.DataInputs[0].HasConstUObjInput() && node.DataInputs[0].Type != typeof(Type))
                throw new Exception("Attempted to compile instance node with no instance specified!");


        bool shouldUltSwap = (EditorPrefs.GetBool("InlineUltswaps") && typeof(UnityEngine.Object).IsAssignableFrom(meth.DeclaringType) && meth.Method.NeedsInstance() && node.DataInputs[0].Source != null);
        bool isReflectionRetVal = meth.Method.NeedsInstance() && (!typeof(UnityEngine.Object).IsAssignableFrom(meth.DeclaringType) || node.DataInputs[0].Source != null);

        shouldUltSwap |= meth.Method.NeedsInstance() && !NeedsReflection(meth.Method) && node.DataInputs[0].Source?.Node?.BookTag == "UltSwap-Head";

        #region Reflection Based Method
        if (!shouldUltSwap && (NeedsReflection(meth.Method) || isReflectionRetVal))
        {
            if (meth.Method.ContainsGenericParameters)
                throw new Exception("Cannot compile node with Generic Types, Please specify types for " + meth.Method.Name);
            
            // We can do caching now!!!! :3 vvvvvvvvvvvvvvvv get MethodInfo vvvvvvvvvvvvv
            var cache = dataRoot.StoreComp<SystemObjectHolder>($"{meth.Method.DeclaringType.Name}.{meth.Method.Name}(...) cache");
            var filler = cache.transform.StoreComp<LifeCycleEvents>("Getter");
            filler.gameObject.AddComponent<LifeCycleEvtEditorRunner>();
            filler.gameObject.SetActive(true);
            var getEvt = filler.EnableEvent.EnsurePCallList();
            int methInfo = getEvt.FindOrAddGetMethodInfo((MethodInfo)meth.Method);

            var methSetPcal = new PersistentCall();
            methSetPcal.FSetMethodName("set_HeldValue");
            methSetPcal.FSetTarget(cache);
            methSetPcal.FSetArguments(new PersistentArgument[] { new() });
            methSetPcal.PersistentArguments[0].ToRetVal(methInfo, typeof(object));
            getEvt.Add(methSetPcal);

            getEvt.AddDebugLog("Set Method to Cache:");
            getEvt.AddDebugLog(methInfo);

            // fill list
            var paramsList = cache.gameObject.AddComponent<SystemObjectListHolder>();
            int objT = getEvt.FindOrAddGetTyper<object>();
            var mkArr = getEvt.AddPCallInt(typeof(Array), nameof(Array.CreateInstance), typeof(Type), typeof(int));
            getEvt[mkArr].PersistentArguments[0].ToRetVal(objT, typeof(Type));
            getEvt[mkArr].PersistentArguments[1].FSetType(PersistentArgumentType.Int).FSetInt(meth.Parameters.Length).FSetString(typeof(int).AssemblyQualifiedName);
            var stArr = getEvt.AddPCallInt(typeof(SystemObjectListHolder), "SetFromArray", paramsList, typeof(object[]));
            getEvt[stArr].PersistentArguments[0].ToRetVal(mkArr, typeof(object[]));

            int nuke = getEvt.AddPCallInt(typeof(UnityEngine.Object), "DestroyImmediate", typeof(UnityEngine.Object));
            getEvt[nuke].PersistentArguments[0].ToObjVal(filler.gameObject, typeof(UnityEngine.Object));

            var cacheGo = evt.PersistentCallsList.AddPCallInt(typeof(UnityEngine.GameObject), "SetActive", cache.gameObject, typeof(bool));
            evt.PersistentCallsList[cacheGo].PersistentArguments[0].Bool = true;

            // gotta fill this, hopefully cam says yes
            // vvvvvvvvvvvvvvvvv fill ParamArray vvvvvvvvvvvvvvv

            var resetList = new PersistentCall(typeof(SystemObjectListHolder).GetMethod("Clear"), paramsList);
            evt.PersistentCallsList.Add(resetList);

            var paramz = node.DataInputs.Skip(meth.Method.NeedsInstance() ? 1 : 0);
            foreach (var p in paramz)
            {
                var addP = new PersistentCall(typeof(SystemObjectListHolder).GetMethod("Add", new Type[] { typeof(object) }), paramsList);
                p.QuickCompile(typeof(object), evt, addP, 0, dataRoot);
                evt.PersistentCallsList.Add(addP);
            }
            var paramArrPcal = new PersistentCall();
            paramArrPcal.FSetMethodName("ToArray");
            paramArrPcal.FSetTarget(paramsList);
            evt.PersistentCallsList.Add(paramArrPcal);
            int paramArr = evt.PersistentCallsList.Count - 1;

            var methGetPcal = new PersistentCall();
            methGetPcal.FSetMethodName("get_HeldValue");
            methGetPcal.FSetTarget(cache);
            evt.PersistentCallsList.Add(methGetPcal);
            int methGet = evt.PersistentCallsList.Count - 1;

            evt.PersistentCallsList.AddDebugLog("Got Method from Cache:");
            evt.PersistentCallsList.AddDebugLog(methGet);
            
            if (meth.Method.NeedsInstance())
            {
                evt.PersistentCallsList.AddDebugLog("Invoking on obj:");
                evt.PersistentCallsList.AddDebugLog(node.DataInputs[0], evt:evt, dr:dataRoot);
            }
            var finInvok = new PersistentCall(typeof(Reflectors).GetMethod("Invoke", (BindingFlags)60, null, new Type[] { typeof(MethodInfo), typeof(object), typeof(object[]) }, null), null);
            finInvok.PersistentArguments[0].ToRetVal(methGet, typeof(MethodInfo));
            if (!meth.Method.NeedsInstance())
                finInvok.PersistentArguments[1].ToNull(typeof(object));
            else node.DataInputs[0].QuickCompile(evt, finInvok, 1, dataRoot);
            finInvok.PersistentArguments[2].ToRetVal(paramArr, typeof(object[]));
            evt.PersistentCallsList.Add(finInvok);

            int c = 0;
            if (meth.Method.GetReturnType() != typeof(void))
            {
                node.DataOutputs[c].CompEvt = evt;
                node.DataOutputs[c].CompCall = finInvok;
                c++;
            }
            for (; c < node.DataOutputs.Length; c++)
            {
                var getIt = evt.PersistentCallsList[evt.PersistentCallsList.AddPCallInt(typeof(Accessors), nameof(Accessors.GetArrayElement), typeof(Array), typeof(int))];
                getIt.PersistentArguments[0].ToRetVal(paramArr, typeof(Array));
                int pNum = Array.IndexOf(node.DataInputs, node.DataInputs.FirstOrDefault(di => di.Name == node.DataOutputs[c].Name));
                if (meth.Method.NeedsInstance()) pNum--;
                getIt.PersistentArguments[1].Int = pNum;
                node.DataOutputs[c].CompCall = getIt;
                node.DataOutputs[c].CompEvt = evt;
            }
            

            node.CompileNext(evt, dataRoot);
            return;
        }
        #endregion

        #region PCall Based Method
        // make my PCall    
        PersistentCall myCall = new PersistentCall();
        myCall.SetMethod(meth.Method, node.DataInputs.FirstOrDefault()?.DefaultObject);
        if (node.DataInputs.Length > 0)
        {
            myCall.FSetArguments(new PersistentArgument[node.DataInputs.Length - (meth.Method.NeedsInstance() ? 1 : 0)]);
            for (int i = 0; i < myCall.PersistentArguments.Length; i++)
                myCall.PersistentArguments[i] = new();
        }

        UltEventHolder varyEvt = null;
        UltEventBase pre = evt;

        // if the source varies
        bool instanceInputVaries = meth.Method.NeedsInstance() && !node.DataInputs[0].HasConstUObjInput();
        if (instanceInputVaries) // Okay, for Ult-Swap-Caching: uhhh
        {                                      // if the source node is an ult-swap head, we ref a template object (lets just use the src evt)
            // we need to json
            // make event for jsonning
            // TODO: UltSwap Cach chip
            varyEvt = dataRoot.StoreComp<UltEventHolder>("varyingEvt");
            varyEvt.Event = new UltEvent();
            varyEvt.Event.FSetPCalls(new());
            evt = varyEvt.Event; // move stuff to the targevt
            myCall.FSetTarget(null);
        }
        else if (node.DataInputs.FirstOrDefault()?.TrueSource?.Node.BookTag == "UltSwap-Head")
        {
            myCall.FSetTarget(node.DataInputs[0].TrueSource.Node.Bowl.EventHolder);
        }



        // foreach input
        for (int j = 0; j < node.DataInputs.Length; j++)
        {
            // first data-in is allways the targ obj;
            if (meth.Method.NeedsInstance() && j == 0) continue;

            NoodleDataInput @in = node.DataInputs[j];

            @in.QuickCompile(meth.Method, evt, myCall, j - (meth.Method.NeedsInstance() ? 1 : 0), dataRoot);
        }

        evt.PersistentCallsList.Add(myCall);


        // calls have been added/linked;
        // set compcall and compile next node.
        if (node.DataOutputs.Length > 0)
        {
            node.DataOutputs[0].CompEvt = evt;
            node.DataOutputs[0].CompCall = myCall;
        }

        node.CompileNext(evt, dataRoot);
        #endregion
    }

    public override Dictionary<string, NodeDef> GetAlternatives(SerializedNode node)
    {
        Type srcType = null;
        if (node.Book == this || node.Book.GetType() == typeof(StaticMethodCookBook))
        {
            SerializedMethod meth = JsonUtility.FromJson<SerializedMethod>(node.BookTag);
            srcType = meth.Method.DeclaringType;
        }
        else if (node.Book.GetType() == typeof(ObjectFieldCookBook))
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
            PropertyInfo[] props = t.GetProperties(UltEventUtils.AnyAccessBindings);
            MethodInfo[] meths = t.GetMethods(UltEventUtils.AnyAccessBindings);
            // this code sucks BUT since it only runs on mouse hover, idc
            var lasts = meths.Where(m => m.Name.ToLower().StartsWith("internal_") || m.Name.EndsWith("_Injected"));
            var firsts = meths.Where(m => !lasts.Contains(m));
            foreach (var method in firsts.Concat(lasts))
            {
                if (props.Any(p => p.GetMethod == method || p.SetMethod == method)) continue;
                if (!MyDefs.TryGetValue(new SerializedMethod(method).ToJson(), out NodeDef def)) continue;

                // lets collapse each overload into a submenu!
                // also collapse "Injected" methods
                string inj = method.Name.EndsWith("_Injected") ? "Injected/" : "";
                string inter = method.Name.ToLower().StartsWith("internal_") ? "Internal/" : "";
                if (meths.Any(m => (m.Name == method.Name && m != method) && m.DeclaringType == method.DeclaringType))
                {
                    o.TryAdd(tName + "/Methods/" + inj + inter + method.ReturnType.GetFriendlyName() + " " + def.SearchItem.text.Split('(').First() + "(...)/("
                        + string.Join(", ", method.GetParameters().Select(p => p.ParameterType.GetFriendlyName() + " " + p.Name)) + ")", def);
                }
                else
                    o.TryAdd(tName + "/Methods/" + inj + inter + method.ReturnType.GetFriendlyName() + " " + def.SearchItem.text, def);
            }
            foreach (var prop in props)
            {
                if (prop.CanRead && MyDefs.TryGetValue(new SerializedMethod(prop.GetMethod).ToJson(), out NodeDef getter))
                {
                    o.TryAdd(tName + "/Properties/" + getter.SearchItem.text.Replace(".get_", ".").Split('(').First() + "/Get", getter);
                }
                if (prop.CanWrite && MyDefs.TryGetValue(new SerializedMethod(prop.SetMethod).ToJson(), out NodeDef setter))
                {
                    o.TryAdd(tName + "/Properties/" + setter.SearchItem.text.Replace(".set_", ".").Split('(').First() + "/Set", setter);
                }
            }
        }
        return o;
    }
    // called once on-swap, on the newNode's book
    public override void SwapConnections(SerializedNode oldNode, SerializedNode newNode)
    {
        base.SwapConnections(oldNode, newNode);

        if (oldNode.DataInputs.Length > 0)
        {
            if (oldNode.DataInputs[0].Source != null)
            {
                if (newNode.DataInputs[0].Type.Type.IsAssignableFrom(oldNode.DataInputs[0].Source.Type))
                    oldNode.DataInputs[0].Source.Connect(newNode.DataInputs[0]);
            }
            else
                newNode.DataInputs[0].DefaultObject = oldNode.DataInputs[0].DefaultObject;
        }
    }

    public override void PostCompile(SerializedBowl bowl) // post GetType injection
    {
        // GetType injection only happens to the varyingEvt, so lets copy to templateEvts
        foreach (var varyer in bowl.LastGenerated.GetComponentsInChildren<Transform>(true).Where(t => t.gameObject.name == "varyingEvt"))// find the varyingEvts
        {
            if (varyer.gameObject.name == "varyingEvt")
                varyer.GetChild(0).GetComponent<UltEventHolder>().Event = varyer.GetComponent<UltEventHolder>().Event;
        }
    }

    public override void VerifyNodeUI(UltNoodleNodeView ui)
    {
        try
        {
            var style = ui.Q("node-border").style;
            void SetColor(Color c)
            {
                style.borderBottomColor = c;
                style.borderLeftColor = c;
                style.borderRightColor = c;
                style.borderTopColor = c;
            }
            if (ui.Node.BookTag.StartsWith("{"))
            {
                var meth = JsonUtility.FromJson<SerializedMethod>(ui.Node.BookTag);

                if (meth.DeclaringType._assemblyTypeName.StartsWith("System"))
                    SetColor(Color.blue * .5f);
                else if (meth.DeclaringType._assemblyTypeName == typeof(Vector3).AssemblyQualifiedName)
                    SetColor(Color.blue * .5f);
                else if ((meth.DeclaringType == typeof(GameObject) || meth.DeclaringType == typeof(Component)) && meth.Method.GetRetType() == typeof(Component) && meth.Method.Name.Contains("GetComponent"))
                    SetColor(ui.Node.DataInputs[0].Source != null ? Color.red * .5f : Color.black * (25/255f)); // they should be using Accessors.GetComponent instead!!!
                else if ((meth.DeclaringType == typeof(Component)) && meth.Method.Name == "get_gameObject" && ui.Node.DataInputs[0].Source != null)
                    SetColor(ui.Node.DataInputs[0].Source != null ? Color.red * .5f : Color.black * (25 / 255f));  // they should be using Accessors.GetGameObject instead!!!
                else if ((meth.DeclaringType == typeof(GameObject)) && meth.Method.Name == "get_transform" && ui.Node.DataInputs[0].Source != null)
                    SetColor(ui.Node.DataInputs[0].Source != null ? Color.red * .5f : Color.black * (25 / 255f)); // they should be using Accessors.GetTransform instead!!!
            }
            else
            {
                if (ui.Node.Name.StartsWith("flow"))
                    SetColor(Color.white * .8f);
            }
        }
        catch (Exception ex) 
        {
            Debug.LogError("[NoodledEvents]: Error Verifying node UI! \n Node Booktag: " + (ui?.Node?.BookTag ?? "null"));
            Debug.LogException(ex);
        }

        if (((!ui?.Node?.BookTag?.StartsWith('{')) ?? true) || (ui?.Node?.FlowInputs?.Length ?? 0) == 0) return;
        try
        {
            MethodBase meth = JsonUtility.FromJson<SerializedMethod>(ui.Node.BookTag).Method;
            bool mustBeReflection = !typeof(UnityEngine.Object).IsAssignableFrom(meth.DeclaringType)
                             || meth.DeclaringType.IsConstructedGenericType  // ex: List<T> vs List<bool>
                             || meth.IsConstructedGenericMethod // like GameObject.GetComponent<T>();
                             || meth.GetParameters().Any(p => p.IsOut || p.ParameterType.IsByRef); // like Physics.Raycast(..., out HitInfo hits);
            if (!mustBeReflection)
            {
                var dataInput = ui.Node.DataInputs[0];
                if (dataInput.Source == null) // no connection; is const.
                    ui.FlowInputs.First().portName = "Exec";
                else ui.FlowInputs.First().portName = EditorPrefs.GetBool("InlineUltswaps") ? "UltSwap Exec" : "Reflection Exec";
            }
            else ui.FlowInputs.First().portName = "Reflection-Only Exec";

            var titleRoot = ui.Q("title");
            
            if (typeof(UnityEngine.Object).IsAssignableFrom(meth.DeclaringType) && titleRoot[0].name != "Icon")
            {
                var icon = EditorGUIUtility.ObjectContent(null, meth.DeclaringType)?.image;
                if (icon != null) 
                {
                    var img = new VisualElement();
                    img.style.backgroundImage = (StyleBackground)icon;
                    var t = ui.Q("title");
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
            Debug.LogError("[NoodledEvents]: Error Verifying node UI! \n Node Booktag: " + (ui?.Node?.BookTag ?? "null"));
            Debug.LogException(ex);
        }
    }
}
#endif
