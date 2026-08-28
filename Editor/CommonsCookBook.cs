#if UNITY_EDITOR
using NoodledEvents;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using TMPro;
using UltEvents;
using UnityEngine;
using UnityEngine.UIElements;
using static NoodledEvents.CookBook.NodeDef;


public class CommonsCookBook : CookBook
{
    public override void CollectDefs(Action<IEnumerable<NodeDef>, float> progressCallback, Action completedCallback)
    {
        List<NodeDef> allDefs = new();

        #region FLOW
        // flow.if
        allDefs.Add(new NodeDef(this, "flow.if",
            inputs: () => new[] { new Pin("Exec"), new Pin("condition", typeof(bool)) },
            outputs: () => new[] { new Pin("true"), new Pin("false"), new Pin("post-if") },
            bookTag: "if"));

        // flow.redirect
        allDefs.Add(new NodeDef(this, "flow.redirect",
            inputs: () => new[] { new Pin("") },
            outputs: () => new[] { new Pin("") },
            bookTag: "flow_redirect"));

        // data.redirect
        allDefs.Add(new NodeDef(this, "data.redirect",
            inputs: () => new[] { new Pin("", typeof(object)) },
            outputs: () => new[] { new Pin("", typeof(object)) },
            bookTag: "data_redirect"));
        #endregion

        #region FLOAT MATH
        allDefs.Add(new NodeDef(this, "math.add_floats",
            inputs: () => new[] { new Pin("Exec"), new Pin("a", typeof(float)), new Pin("b", typeof(float)) },
            outputs: () => new[] { new Pin("done"), new Pin("a+b", typeof(float)) },
            bookTag: "add_floats"));

        allDefs.Add(new NodeDef(this, "math.sub_floats",
            inputs: () => new[] { new Pin("Exec"), new Pin("a", typeof(float)), new Pin("b", typeof(float)) },
            outputs: () => new[] { new Pin("done"), new Pin("a-b", typeof(float)) },
            bookTag: "sub_floats"));

        allDefs.Add(new NodeDef(this, "math.mul_floats",
            inputs: () => new[] { new Pin("Exec"), new Pin("a", typeof(float)), new Pin("b", typeof(float)) },
            outputs: () => new[] { new Pin("done"), new Pin("a*b", typeof(float)) },
            bookTag: "mul_floats"));

        allDefs.Add(new NodeDef(this, "math.div_floats",
            inputs: () => new[] { new Pin("Exec"), new Pin("a", typeof(float)), new Pin("b", typeof(float)) },
            outputs: () => new[] { new Pin("done"), new Pin("a/b", typeof(float)) },
            bookTag: "div_floats"));

        allDefs.Add(new NodeDef(this, "math.greater_floats",
            inputs: () => new[] { new Pin("Exec"), new Pin("a", typeof(float)), new Pin("b", typeof(float)) },
            outputs: () => new[] { new Pin("done"), new Pin("a > b", typeof(bool)) },
            bookTag: "greater"));

        allDefs.Add(new NodeDef(this, "math.lesser_floats",
            inputs: () => new[] { new Pin("Exec"), new Pin("a", typeof(float)), new Pin("b", typeof(float)) },
            outputs: () => new[] { new Pin("done"), new Pin("a < b", typeof(bool)) },
            bookTag: "lesser"));
        #endregion

        #region INT MATH
        allDefs.Add(new NodeDef(this, "math.add_ints",
            inputs: () => new[] { new Pin("Exec"), new Pin("a", typeof(int)), new Pin("b", typeof(int)) },
            outputs: () => new[] { new Pin("done"), new Pin("a+b", typeof(int)) },
            bookTag: "add_ints"));

        allDefs.Add(new NodeDef(this, "math.sub_ints",
            inputs: () => new[] { new Pin("Exec"), new Pin("a", typeof(int)), new Pin("b", typeof(int)) },
            outputs: () => new[] { new Pin("done"), new Pin("a-b", typeof(int)) },
            bookTag: "sub_ints"));

        allDefs.Add(new NodeDef(this, "math.mul_ints",
            inputs: () => new[] { new Pin("Exec"), new Pin("a", typeof(int)), new Pin("b", typeof(int)) },
            outputs: () => new[] { new Pin("done"), new Pin("a*b", typeof(int)) },
            bookTag: "mul_ints"));

        allDefs.Add(new NodeDef(this, "math.div_ints",
            inputs: () => new[] { new Pin("Exec"), new Pin("a", typeof(int)), new Pin("b", typeof(int)) },
            outputs: () => new[] { new Pin("done"), new Pin("a/b", typeof(int)) },
            bookTag: "div_ints"));

        allDefs.Add(new NodeDef(this, "math.greater_ints",
            inputs: () => new[] { new Pin("Exec"), new Pin("a", typeof(int)), new Pin("b", typeof(int)) },
            outputs: () => new[] { new Pin("done"), new Pin("a > b", typeof(bool)) },
            bookTag: "greater_ints"));

        allDefs.Add(new NodeDef(this, "math.lesser_ints",
            inputs: () => new[] { new Pin("Exec"), new Pin("a", typeof(int)), new Pin("b", typeof(int)) },
            outputs: () => new[] { new Pin("done"), new Pin("a < b", typeof(bool)) },
            bookTag: "lesser_ints"));
        #endregion

        #region VARIABLES

        foreach (var storager in PendingConnection.CompStoragers)
        {
            string typeName = storager.Key == typeof(object) ? "SystemObject" : storager.Key.GetFriendlyName();

            // scene storagers
            allDefs.Add(new NodeDef(this, $"vars.set_scene_{typeName}_var",
                inputs: () => new[] { new Pin("Exec"), new Pin("name", typeof(string), @const: true), new Pin("value", storager.Key) },
                outputs: () => new[] { new Pin("done") },
                bookTag: $"set_scene_{typeName}_var"));
            allDefs.Add(new NodeDef(this, $"vars.get_scene_{typeName}_var",
                inputs: () => new[] { new Pin("Exec"), new Pin("name", typeof(string), @const: true) },
                outputs: () => new[] { new Pin("done"), new Pin("value", storager.Key) },
                bookTag: $"get_scene_{typeName}_var"));
            if (storager.Key != typeof(object))
                allDefs.Add(new NodeDef(this, $"vars.get_or_init_scene_{typeName}_var",
                    inputs: () => new[] { new Pin("Exec"), new Pin("name", typeof(string), @const: true), new Pin("default/init value", storager.Key, @const: true) },
                    outputs: () => new[] { new Pin("done"), new Pin("value", storager.Key) },
                    bookTag: $"get_or_init_scene_{typeName}_var"));
            // gobj storagers
            allDefs.Add(new NodeDef(this, $"vars.set_gobj_{typeName}_var",
                inputs: () => new[] { new Pin("Exec"), new Pin("name", typeof(string), @const: true), new Pin("value", storager.Key), new Pin("gobj", typeof(GameObject), true) },
                outputs: () => new[] { new Pin("done") },
                bookTag: $"set_gobj_{typeName}_var"));
            allDefs.Add(new NodeDef(this, $"vars.get_gobj_{typeName}_var",
                inputs: () => new[] { new Pin("Exec"), new Pin("name", typeof(string), @const: true), new Pin("gobj", typeof(GameObject), true) },
                outputs: () => new[] { new Pin("done"), new Pin("value", storager.Key) },
                bookTag: $"get_gobj_{typeName}_var"));

            if (storager.Key != typeof(object))
                allDefs.Add(new NodeDef(this, $"vars.get_or_init_gobj_{typeName}_var",
                    inputs: () => new[] { new Pin("Exec"), new Pin("name", typeof(string), @const: true), new Pin("gobj", typeof(GameObject), true), new Pin("default/init value", storager.Key, @const: true) },
                    outputs: () => new[] { new Pin("done"), new Pin("value", storager.Key) },
                    bookTag: $"get_or_init_gobj_{typeName}_var"));
        }

        // Global Sys.Object vars
        allDefs.Add(new NodeDef(this, "vars.set_global_SystemObject_var",
            inputs: () => new[] { new Pin("Exec"), new Pin("Var Name", typeof(string), @const: true), new Pin("System.Object", typeof(object)) },
            outputs: () => new[] { new Pin("done") },
            bookTag: "set_global_SystemObject_var"
            ));
        allDefs.Add(new NodeDef(this, "vars.get_global_SystemObject_var",
                inputs: () => new[] { new Pin("Exec"), new Pin("Var Name", typeof(string), @const: true) },
                outputs: () => new[] { new Pin("done"), new Pin("System.Object", typeof(object)) },
                bookTag: "get_global_SystemObject_var"));

        // Saved Sys.String vars
        allDefs.Add(new NodeDef(this, "vars.set_saved_string_var",
            inputs: () => new[] { new Pin("Exec"), new Pin("Var Name", typeof(string), @const: true), new Pin("save data", typeof(string)) },
            outputs: () => new[] { new Pin("done") },
            bookTag: "set_saved_string_var"
            ));
        allDefs.Add(new NodeDef(this, "vars.get_saved_string_var",
                inputs: () => new[] { new Pin("Exec"), new Pin("Var Name", typeof(string), @const: true) },
                outputs: () => new[] { new Pin("done"), new Pin("save data", typeof(string)) },
                bookTag: "get_saved_string_var"));
        #endregion

        #region ASYNC
        // Async doesnt really need its own region but it looks cleaner if every catagory has a region
        allDefs.Add(new NodeDef(this, "async.Wait",
            inputs: () => new[] { new Pin("Start"), new Pin("seconds", typeof(float)),
            new Pin("embedded", typeof(bool), true)},
            outputs: () => new[] { new Pin("On Started"), new Pin("After \"seconds\"") },
            bookTag: "wait"));
        #endregion

        progressCallback.Invoke(allDefs, 1);
        completedCallback.Invoke();
    }

    public const string dictStoreTypeStr = "UnityEngine.Rendering.LensFlareCommonSRP, Unity.RenderPipelines.Core.Runtime, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null";
    public const string dictStoreFieldStr = "m_Padlock";
    public override void CompileNode(UltEventBase evt, SerializedNode node, Transform dataRoot)
    {
        base.CompileNode(evt, node, dataRoot);
        
        void SetSceneVar(GameObject gobjRoot)
        {
            // Type Agnostic set var code

            // CONST ONLY
            if (node.DataInputs[0].Source != null) node.DataInputs[0].Connect(null); // disconnect var_name vary cables

            // scene vars are made to be retargetted!
            var storagerData = PendingConnection.CompStoragers[node.DataInputs[1].Type];
            string varName = $"{(gobjRoot ? "gobj_" : "TEMP_scene_")}{node.DataInputs[1].Type.Type.GetFriendlyName()}_var_" + node.DataInputs[0].DefaultStringValue;

            Component tempVarRef = (gobjRoot?.transform ?? dataRoot).Find(varName)?.GetComponent(storagerData.Item1);
            if (tempVarRef == null)
            {
                tempVarRef = (gobjRoot?.transform ?? dataRoot).StoreComp(storagerData.Item1, varName);
                if (storagerData.Item2.PropertyType.IsValueType)
                    storagerData.Item2.SetValue(tempVarRef, Activator.CreateInstance(storagerData.Item2.PropertyType));
                else storagerData.Item2.SetValue(tempVarRef, null);
            }


            var setCall = new PersistentCall(storagerData.Item2.SetMethod, tempVarRef);
            if (node.DataInputs[1].Source != null) new PendingConnection(node.DataInputs[1].Source, evt, setCall, 0).Connect(dataRoot); // retval
            else // const (todo: add more types)
            {
                if (node.DataInputs[1].Type.Type == typeof(float))
                    setCall.PersistentArguments[0].Float = node.DataInputs[1].DefaultFloatValue;
                else if (node.DataInputs[1].Type.Type == typeof(UnityEngine.Object))
                    setCall.PersistentArguments[0].Object = node.DataInputs[1].DefaultObject;
                else if (node.DataInputs[1].Type.Type == typeof(int))
                    setCall.PersistentArguments[0].Int = node.DataInputs[1].DefaultIntValue;
                else if (node.DataInputs[1].Type.Type == typeof(string))
                    setCall.PersistentArguments[0].String = node.DataInputs[1].DefaultStringValue;
                else if (node.DataInputs[1].Type.Type == typeof(bool))
                    setCall.PersistentArguments[0].Bool = node.DataInputs[1].DefaultBoolValue;
                else if (node.DataInputs[1].Type.Type == typeof(Vector3))
                    setCall.PersistentArguments[0].Vector3 = node.DataInputs[1].DefaultVector3Value;
                //else
            }
            evt.PersistentCallsList.Add(setCall);

            var nextNode = node.FlowOutputs[0].Target?.Node;
            if (nextNode != null)
                nextNode.Book.CompileNode(evt, nextNode, dataRoot);
            return;
        }
        void GetSceneVar(GameObject gobjRoot)
        {
            // Type Agnostic Get var code

            // CONST ONLY
            if (node.DataInputs[0].Source != null) node.DataInputs[0].Connect(null); // disconnect var_name vary cables

            // scene vars are made to be retargetted!
            var storagerData = PendingConnection.CompStoragers[node.DataOutputs[0].Type];
            string varName = $"{(gobjRoot ? "gobj_" : "TEMP_scene_")}{node.DataOutputs[0].Type.Type.GetFriendlyName()}_var_" + node.DataInputs[0].DefaultStringValue;

            Component tempVarRef = (gobjRoot?.transform ?? dataRoot).Find(varName)?.GetComponent(storagerData.Item1);
            if (tempVarRef == null)
            {
                tempVarRef = (gobjRoot?.transform ?? dataRoot).StoreComp(storagerData.Item1, varName);
                if (node.Name.StartsWith("vars.get_or_init_gobj_"))
                {
                    storagerData.Item2.SetValue(tempVarRef, node.DataInputs[2].GetDefault());
                }
                else
                {
                    // get before init??? we have to use type defaults then :/
                    if (storagerData.Item2.PropertyType.IsValueType)
                        storagerData.Item2.SetValue(tempVarRef, Activator.CreateInstance(storagerData.Item2.PropertyType));
                    else storagerData.Item2.SetValue(tempVarRef, null);
                }
            }

            var getCall = new PersistentCall(storagerData.Item2.GetMethod, tempVarRef);
            evt.PersistentCallsList.Add(getCall);
            node.DataOutputs[0].CompCall = getCall;
            node.DataOutputs[0].CompEvt = evt;

            var nextNode = node.FlowOutputs[0].Target?.Node;
            if (nextNode != null)
                nextNode.Book.CompileNode(evt, nextNode, dataRoot);
            return;
        }
        void math_ints_op(string op_name, Type outType)
        {
            var SqlInt32 = typeof(System.Data.SqlTypes.SqlInt32);
            var SqlInt32Implicit = SqlInt32.GetMethod("op_Implicit", new Type[] { typeof(int) });
            var SqlInt32Operation = SqlInt32.GetMethod(op_name);

            var impCallA = new PersistentCall(SqlInt32Implicit, null);
            if (node.DataInputs[0].Source != null) new PendingConnection(node.DataInputs[0].Source, evt, impCallA, 0).Connect(dataRoot);
            else impCallA.PersistentArguments[0].Int = node.DataInputs[0].DefaultIntValue;
            var impCallA_idx = evt.PersistentCallsList.Count;
            evt.PersistentCallsList.Add(impCallA);

            var impCallB = new PersistentCall(SqlInt32Implicit, null);
            if (node.DataInputs[1].Source != null) new PendingConnection(node.DataInputs[1].Source, evt, impCallB, 0).Connect(dataRoot);
            else impCallB.PersistentArguments[0].Int = node.DataInputs[1].DefaultIntValue;
            var impCallB_idx = evt.PersistentCallsList.Count;
            evt.PersistentCallsList.Add(impCallB);

            var opCall = new PersistentCall(SqlInt32Operation, null);
            opCall.PersistentArguments[0].ToRetVal(impCallA_idx, SqlInt32);
            opCall.PersistentArguments[1].ToRetVal(impCallB_idx, SqlInt32);
            var opCall_idx = evt.PersistentCallsList.Count;
            evt.PersistentCallsList.Add(opCall);

            // string.Concat(object arg0) is stripped, using string.Concat(object arg0, object arg1)
            var stringConcatCall = new PersistentCall(typeof(string).GetMethod("Concat", new Type[] { typeof(object), typeof(object) }), null);
            stringConcatCall.PersistentArguments[0].ToRetVal(opCall_idx, typeof(object));
            stringConcatCall.PersistentArguments[1].ToObjVal(null, typeof(object)); // check if generates valid ult
            var concatCall_idx = evt.PersistentCallsList.Count;
            evt.PersistentCallsList.Add(stringConcatCall);

            var intConvertCall = new PersistentCall(outType.GetMethod("Parse", new Type[] { typeof(string) }), null);
            intConvertCall.PersistentArguments[0].ToRetVal(concatCall_idx, typeof(string));
            var intConvertCall_idx = evt.PersistentCallsList.Count;
            evt.PersistentCallsList.Add(intConvertCall);

            node.DataOutputs[0].CompEvt = evt;
            node.DataOutputs[0].CompCall = intConvertCall;
        }
        switch (node.BookTag)
        {
            case "wait":
                // first, we need to figure what data needs transfer
                // i mean do we? PendingConnection handles this shit
                /*
                List<NoodleDataOutput> transfz = new List<NoodleDataOutput>();
                bool IsBeforeWait(SerializedNode node)
                {
                    // if next node is Wait, ret true
                    foreach (var flow in node.FlowOutputs)
                    {
                        if (flow.Target != null && flow.Target.Node == node)
                            return true;
                    }
                    // else, run above again for next nodes
                    // if next node finds it, ret true
                    // else false
                    foreach (var flow in node.FlowOutputs)
                    {
                        if (flow.Target != null && IsBeforeWait(flow.Target.Node))
                            return true;
                    }
                    return false;
                }
                foreach (var descendent in node.GatherDescendants())
                    foreach (var postWaitInput in descendent.DataInputs)
                        if (postWaitInput.Source != null && IsBeforeWait(postWaitInput.Source.Node))
                            transfz.Add(postWaitInput.Source);

                transfz.Distinct();*/

                // just make the evts and proceed under the root.


                var immediateNext = node.FlowOutputs[0].Target?.Node;
                if (immediateNext != null)
                    immediateNext.Book.CompileNode(evt, immediateNext, dataRoot);

                var slowNext = node.FlowOutputs[1].Target?.Node;
                if (slowNext != null)
                {
                    // embedded mode:
                    if (node.DataInputs.Length == 2 && node.DataInputs[1].DefaultBoolValue)
                    {
                        // is embedded - place at root

                        var asyncEvt = node.Bowl.LastGenerated.transform.StoreComp<DelayedUltEventHolder>("Embedded Async Event");
                        asyncEvt.gameObject.SetActive(true);

                        if (node.DataInputs[0].Source == null) asyncEvt.Delay = node.DataInputs[0].DefaultFloatValue;
                        else
                        {
                            var setTimer = new PersistentCall(typeof(DelayedUltEventHolder).GetProperty("Delay").SetMethod, asyncEvt);
                            new PendingConnection(node.DataInputs[0].Source, evt, setTimer, 0).Connect(dataRoot);
                            evt.PersistentCallsList.Add(setTimer);
                        }

                        var startDelay2 = new PersistentCall(typeof(DelayedUltEventHolder).GetMethod("Invoke", new Type[] { }), asyncEvt);
                        evt.PersistentCallsList.Add(startDelay2);

                        slowNext.Book.CompileNode(asyncEvt.Event, slowNext, asyncEvt.transform);
                        return;
                    }

                    Transform ats = dataRoot.Find("async templates");
                    if (!ats) ats = dataRoot.StoreTransform("async templates");


                    // okay so like this is supposed to be async
                    // new, copied on run dataroot:
                    var slowDataRoot = ats.StoreComp<LifeCycleEvents>("Async DataRoot");
                    slowDataRoot.gameObject.SetActive(true); // so OnEnabled runs when cloned
                    slowDataRoot.EnableEvent.EnsurePCallList();
                    slowDataRoot.gameObject.AddComponent<LifeCycleEvtEditorRunner>();

                    var delayedEvt = slowDataRoot.gameObject.AddComponent<DelayedUltEventHolder>();
                    delayedEvt.Event.EnsurePCallList();

                    var startDelay = new PersistentCall(typeof(DelayedUltEventHolder).GetMethod("Invoke", new Type[] { }), delayedEvt);
                    slowDataRoot.EnableEvent.PersistentCallsList.Add(startDelay);

                    slowNext.Book.CompileNode(delayedEvt.Event, slowNext, slowDataRoot.transform);

                    // okay now we just need to insert cloning pcalls to original evt!
                    // since PendingConnection naturally put compstoragers under slowDataRoot.transform :3

                    // delay pin in functionality
                    if (node.DataInputs[0].Source == null) delayedEvt.Delay = node.DataInputs[0].DefaultFloatValue;
                    else
                    {
                        var setTimer = new PersistentCall(typeof(DelayedUltEventHolder).GetProperty("Delay").SetMethod, delayedEvt);
                        new PendingConnection(node.DataInputs[0].Source, evt, setTimer, 0).Connect(dataRoot);
                        evt.PersistentCallsList.Add(setTimer);
                    }

                    // cloning bs
                    var cloneCall = new PersistentCall(typeof(UnityEngine.Object).GetMethod("Instantiate", new Type[] { typeof(UnityEngine.Object), typeof(Transform) }), null);
                    cloneCall.PersistentArguments[0].FSetString(typeof(UnityEngine.Object).AssemblyQualifiedName).FSetType(PersistentArgumentType.Object).Object = slowDataRoot.gameObject;
                    cloneCall.PersistentArguments[1].FSetString(typeof(UnityEngine.Transform).AssemblyQualifiedName).FSetType(PersistentArgumentType.Object);
                    evt.PersistentCallsList.Add(cloneCall);

                    // cleanup
                    var delCall = new PersistentCall(typeof(UnityEngine.Object).GetMethod("DestroyImmediate", new Type[] { typeof(UnityEngine.Object) }), null);
                    delCall.PersistentArguments[0].FSetType(PersistentArgumentType.Object).Object = slowDataRoot.gameObject;
                    delayedEvt.Event.PersistentCallsList.Add(delCall);

                    // i can't believe how easy this one was
                }
                return;
            case "if":

                // oh if it's const just generate in the same event
                if (node.DataInputs[0].Source == null)
                {
                    // when hardcoded act hardcoded
                    var next = node.FlowOutputs[node.DataInputs[0].DefaultBoolValue ? 0 : 1];
                    if (next.Target != null)
                        next.Target.Node.Book.CompileNode(evt, next.Target.Node, dataRoot);

                    var postIf = node.FlowOutputs[2];
                    if(postIf.Target != null)
                        postIf.Target.Node.Book.CompileNode(evt, postIf.Target.Node, dataRoot);
                    return;
                }
                Transform logicT = null;
                if (node.FlowOutputs[0].Target != null)
                {
                    // has onTrue logic
                    logicT = dataRoot.StoreTransform("if " + node.DataInputs[0].Source.Node.Name);
                    logicT.gameObject.SetActive(true);
                    var truEvt = logicT.gameObject.AddComponent<UltEventHolder>();

                    int invokeIdx = evt.PersistentCallsList.AddPCall(typeof(UltEventHolder), "InvokeIf", truEvt, typeof(bool));
                    node.DataInputs[0].QuickCompile(evt, evt.PersistentCallsList[invokeIdx], 0, logicT.transform);

                    var next = node.FlowOutputs[0];
                    next.Target.Node.Book.CompileNode(truEvt.Event, next.Target.Node, logicT.transform);
                }
                if (node.FlowOutputs[1].Target != null)
                {
                    // has onFalse logic
                    logicT ??= dataRoot.StoreTransform("if " + node.DataInputs[0].Source.Node.Name);
                    logicT.gameObject.SetActive(true);
                    var falseEvt = logicT.gameObject.AddComponent<UltEventHolder>();

                    int flipIdx = evt.PersistentCallsList.AddPCall(typeof(object), "Equals", typeof(bool), typeof(bool));
                    node.DataInputs[0].QuickCompile(evt, evt.PersistentCallsList[flipIdx], 0, logicT.transform);
                    evt.PersistentCallsList[flipIdx].PersistentArguments[1].FSetType(PersistentArgumentType.Bool).FSetString(typeof(bool).AssemblyQualifiedName).FSetInt(0);
                    
                    int invkeIdx = evt.PersistentCallsList.AddPCall(typeof(UltEventHolder), "InvokeIf", falseEvt, typeof(bool));
                    evt.PersistentCallsList[invkeIdx].PersistentArguments[0].ToRetVal(flipIdx, typeof(bool));

                    var next = node.FlowOutputs[1];
                    next.Target.Node.Book.CompileNode(falseEvt.Event, next.Target.Node, logicT.transform);
                }

                return;
            case "add_floats":
                {
                    int aIdx = evt.PersistentCallsList.AddPCall(typeof(Operators), "Add", typeof(float), typeof(float));
                    node.DataInputs[0].QuickCompile(evt, aIdx, 0, dataRoot);
                    node.DataInputs[1].QuickCompile(evt, aIdx, 1, dataRoot);
                    node.DataOutputs[0].CompEvt = evt;
                    node.DataOutputs[0].CompCall = evt.PersistentCallsList[aIdx];
                    node.CompileNext(evt, dataRoot);
                }
                return;
            case "mul_floats":
                {
                    int aIdx = evt.PersistentCallsList.AddPCall(typeof(Operators), "Multiply", typeof(float), typeof(float));
                    node.DataInputs[0].QuickCompile(evt, aIdx, 0, dataRoot);
                    node.DataInputs[1].QuickCompile(evt, aIdx, 1, dataRoot);
                    node.DataOutputs[0].CompEvt = evt;
                    node.DataOutputs[0].CompCall = evt.PersistentCallsList[aIdx];
                    node.CompileNext(evt, dataRoot);
                }
                return;
            case "div_floats":
                {
                    int aIdx = evt.PersistentCallsList.AddPCall(typeof(Operators), "Divide", typeof(float), typeof(float));
                    node.DataInputs[0].QuickCompile(evt, aIdx, 0, dataRoot);
                    node.DataInputs[1].QuickCompile(evt, aIdx, 1, dataRoot);
                    node.DataOutputs[0].CompEvt = evt;
                    node.DataOutputs[0].CompCall = evt.PersistentCallsList[aIdx];
                    node.CompileNext(evt, dataRoot);
                }
                return;
            case "sub_floats":
                {
                    int aIdx = evt.PersistentCallsList.AddPCall(typeof(Operators), "Subtract", typeof(float), typeof(float));
                    node.DataInputs[0].QuickCompile(evt, aIdx, 0, dataRoot);
                    node.DataInputs[1].QuickCompile(evt, aIdx, 1, dataRoot);
                    node.DataOutputs[0].CompEvt = evt;
                    node.DataOutputs[0].CompCall = evt.PersistentCallsList[aIdx];
                    node.CompileNext(evt, dataRoot);
                }
                return;
            case "greater":
                {
                    int aIdx = evt.PersistentCallsList.AddPCall(typeof(Operators), "GreaterThan", typeof(float), typeof(float));
                    node.DataInputs[0].QuickCompile(evt, aIdx, 0, dataRoot);
                    node.DataInputs[1].QuickCompile(evt, aIdx, 1, dataRoot);
                    node.DataOutputs[0].CompEvt = evt;
                    node.DataOutputs[0].CompCall = evt.PersistentCallsList[aIdx];
                    node.CompileNext(evt, dataRoot);
                }
                return;
            case "lesser":
                {
                    int aIdx = evt.PersistentCallsList.AddPCall(typeof(Operators), "LessThan", typeof(float), typeof(float));
                    node.DataInputs[0].QuickCompile(evt, aIdx, 0, dataRoot);
                    node.DataInputs[1].QuickCompile(evt, aIdx, 1, dataRoot);
                    node.DataOutputs[0].CompEvt = evt;
                    node.DataOutputs[0].CompCall = evt.PersistentCallsList[aIdx];
                    node.CompileNext(evt, dataRoot);
                }
                return;
            case "add_ints":
                {
                    int aIdx = evt.PersistentCallsList.AddPCall(typeof(Operators), "Add", typeof(int), typeof(int));
                    node.DataInputs[0].QuickCompile(evt, aIdx, 0, dataRoot);
                    node.DataInputs[1].QuickCompile(evt, aIdx, 1, dataRoot);
                    node.DataOutputs[0].CompEvt = evt;
                    node.DataOutputs[0].CompCall = evt.PersistentCallsList[aIdx];
                    node.CompileNext(evt, dataRoot);
                }
                return;
            case "mul_ints":
                {
                    int aIdx = evt.PersistentCallsList.AddPCall(typeof(Operators), "Multiply", typeof(int), typeof(int));
                    node.DataInputs[0].QuickCompile(evt, aIdx, 0, dataRoot);
                    node.DataInputs[1].QuickCompile(evt, aIdx, 1, dataRoot);
                    node.DataOutputs[0].CompEvt = evt;
                    node.DataOutputs[0].CompCall = evt.PersistentCallsList[aIdx];
                    node.CompileNext(evt, dataRoot);
                }
                return;
            case "div_ints":
                {
                    int aIdx = evt.PersistentCallsList.AddPCall(typeof(Operators), "Divide", typeof(int), typeof(int));
                    node.DataInputs[0].QuickCompile(evt, aIdx, 0, dataRoot);
                    node.DataInputs[1].QuickCompile(evt, aIdx, 1, dataRoot);
                    node.DataOutputs[0].CompEvt = evt;
                    node.DataOutputs[0].CompCall = evt.PersistentCallsList[aIdx];
                    node.CompileNext(evt, dataRoot);
                }
                return;
            case "sub_ints":
                {
                    int aIdx = evt.PersistentCallsList.AddPCall(typeof(Operators), "Subtract", typeof(int), typeof(int));
                    node.DataInputs[0].QuickCompile(evt, aIdx, 0, dataRoot);
                    node.DataInputs[1].QuickCompile(evt, aIdx, 1, dataRoot);
                    node.DataOutputs[0].CompEvt = evt;
                    node.DataOutputs[0].CompCall = evt.PersistentCallsList[aIdx];
                    node.CompileNext(evt, dataRoot);
                }
                return;
            case "greater_ints":
                {
                    int aIdx = evt.PersistentCallsList.AddPCall(typeof(Operators), "GreaterThan", typeof(int), typeof(int));
                    node.DataInputs[0].QuickCompile(evt, aIdx, 0, dataRoot);
                    node.DataInputs[1].QuickCompile(evt, aIdx, 1, dataRoot);
                    node.DataOutputs[0].CompEvt = evt;
                    node.DataOutputs[0].CompCall = evt.PersistentCallsList[aIdx];
                    node.CompileNext(evt, dataRoot);
                }
                return;
            case "lesser_ints":
                {
                    int aIdx = evt.PersistentCallsList.AddPCall(typeof(Operators), "LessThan", typeof(int), typeof(int));
                    node.DataInputs[0].QuickCompile(evt, aIdx, 0, dataRoot);
                    node.DataInputs[1].QuickCompile(evt, aIdx, 1, dataRoot);
                    node.DataOutputs[0].CompEvt = evt;
                    node.DataOutputs[0].CompCall = evt.PersistentCallsList[aIdx];
                    node.CompileNext(evt, dataRoot);
                }
                return;
            case "set_float_var": // old name support
            case "set_bowl_float_var":
                {
                    // CONST ONLY
                    if (node.DataInputs[0].Source != null) node.DataInputs[0].Connect(null);

                    Transform counter = dataRoot.Find("float_var_" + node.DataInputs[0].DefaultStringValue);
                    counter ??= dataRoot.StoreTransform("float_var_" + node.DataInputs[0].DefaultStringValue);

                    MethodInfo v3Mult = typeof(Vector3).GetMethod("op_Multiply", UltEventUtils.AnyAccessBindings, null, new Type[] { typeof(Vector3), typeof(float) }, null);
                    var makeA = new PersistentCall(v3Mult, null);
                    makeA.PersistentArguments[0].Vector3 = new Vector3(0, 1, 0);
                    if (node.DataInputs[1].Source != null) new PendingConnection(node.DataInputs[1].Source, evt, makeA, 1).Connect(dataRoot);
                    else makeA.PersistentArguments[1].Float = node.DataInputs[1].DefaultFloatValue;
                    evt.PersistentCallsList.Add(makeA);

                    MethodInfo setLocalPos = typeof(Transform).GetMethod("set_localPosition", UltEventUtils.AnyAccessBindings);
                    var setVarPos = new PersistentCall(setLocalPos, counter);
                    setVarPos.PersistentArguments[0].ToRetVal(evt.PersistentCallsList.Count - 1, typeof(Vector3));
                    evt.PersistentCallsList.Add(setVarPos);

                    var nextNode = node.FlowOutputs[0].Target?.Node;
                    if (nextNode != null)
                        nextNode.Book.CompileNode(evt, nextNode, dataRoot);
                    return;
                }
            case "get_float_var": // old name support
            case "get_bowl_float_var":
                {
                    // CONST ONLY
                    if (node.DataInputs[0].Source != null) node.DataInputs[0].Connect(null);

                    Transform counter = dataRoot.Find("float_var_" + node.DataInputs[0].DefaultStringValue);
                    counter ??= dataRoot.StoreTransform("float_var_" + node.DataInputs[0].DefaultStringValue);

                    MethodInfo getLocalPos = typeof(Transform).GetMethod("get_localPosition", UltEventUtils.AnyAccessBindings);
                    var setVarPos = new PersistentCall(getLocalPos, counter);
                    evt.PersistentCallsList.Add(setVarPos);

                    // dot extract float
                    var dotter = new PersistentCall(typeof(Vector3).GetMethod("Dot"), null);
                    dotter.PersistentArguments[0].ToRetVal(evt.PersistentCallsList.Count - 1, typeof(Vector3));
                    dotter.PersistentArguments[1].FSetType(PersistentArgumentType.Vector3);
                    dotter.PersistentArguments[1].Vector3 = Vector3.up;
                    evt.PersistentCallsList.Add(dotter);

                    node.DataOutputs[0].CompCall = dotter;
                    node.DataOutputs[0].CompEvt = evt;

                    var nextNode = node.FlowOutputs[0].Target?.Node;
                    if (nextNode != null)
                        nextNode.Book.CompileNode(evt, nextNode, dataRoot);
                    return;
                }
            case "fetch_delegate":
                throw new NotImplementedException("Error! Delegates are no longer supported for security reasons.");
            case "set_global_SystemObject_var":
                {
                    // get dict
                    evt.PersistentCallsList.AddEnsureDict(node);
                    int gotDict = evt.PersistentCallsList.AddGetDict();

                    MethodInfo setMethod = typeof(Dictionary<string, object>).GetMethod("set_Item", (BindingFlags)60);
                    var nameArg = new PersistentArgument(typeof(string)); nameArg.String = node.DataInputs[0].DefaultStringValue;
                    if (node.DataInputs[1].Source == null)
                    {
                        var constVal = node.DataInputs[1].GetDefault();
                        var arg = new PersistentArgument(constVal.GetType());
                        arg.Value = constVal;
                        evt.PersistentCallsList.AddRunMethod(setMethod, gotDict, nameArg, arg);
                    }
                    else
                    {
                        if (node.DataInputs[1].Source.CompEvt != evt) throw new Exception("Can't transfer data for global vars! (todo)");
                        if (node.DataInputs[1].Source.UseCompAsParam) throw new Exception("Can't use event params for global vars! (todo)");
                        evt.PersistentCallsList.AddRunMethod(setMethod, gotDict, nameArg, evt.PersistentCallsList.IndexOf(node.DataInputs[1].Source.CompCall));
                    }

                    evt.PersistentCallsList.AddDebugLog(gotDict, true);

                    // compile next node.
                    var evtNext3 = node.FlowOutputs[0].Target?.Node;
                    if (evtNext3 != null)
                        evtNext3.Book.CompileNode(evt, evtNext3, dataRoot);
                }
                break;
            case "get_global_SystemObject_var":
                {
                    // get dict
                    evt.PersistentCallsList.AddEnsureDict(node);
                    int gotDict = evt.PersistentCallsList.AddGetDict();

                    MethodInfo getMethod = typeof(Dictionary<string, object>).GetMethod("get_Item", (BindingFlags)60);
                    var nameArg = new PersistentArgument(typeof(string)); nameArg.String = node.DataInputs[0].DefaultStringValue;
                    int gotValue = evt.PersistentCallsList.AddRunMethod(getMethod, gotDict, nameArg);

                    node.DataOutputs[0].CompCall = evt.PersistentCallsList[gotValue];
                    node.DataOutputs[0].CompEvt = evt;

                    // compile next node.
                    var evtNext3 = node.FlowOutputs[0].Target?.Node;
                    if (evtNext3 != null)
                        evtNext3.Book.CompileNode(evt, evtNext3, dataRoot);
                }
                break;
            case "set_saved_string_var":
                {
                    // kys
                    evt.PersistentCallsList.Add(MakeCall("SLZ.Bonelab.SaveData.DataManager, Assembly-CSharp, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null.get_ActiveSave"));
                    int activeSave = evt.PersistentCallsList.Count - 1;
                    int saveT = evt.PersistentCallsList.FindOrAddGetTyper("SLZ.Bonelab.SaveData.Save, Assembly-CSharp");
                    int progT = evt.PersistentCallsList.FindOrAddGetTyper("SLZ.Bonelab.SaveData.PlayerProgression, Assembly-CSharp");
                    int getProgMeth = evt.PersistentCallsList.FindOrAddGetMethodInfo(saveT, "get_Progression", new Type[] { }, new Type[] { });
                    int progression = evt.PersistentCallsList.AddRunMethod(getProgMeth, activeSave);
                    int getLevelState = evt.PersistentCallsList.FindOrAddGetMethodInfo(progT, "get_LevelState", new Type[] { }, new Type[] { });
                    int levelState = evt.PersistentCallsList.AddRunMethod(getLevelState, progression);
                    int savedDict = evt.PersistentCallsList.AddRunMethod(typeof(Dictionary<string, Dictionary<string, System.Object>>).GetMethod("get_Item", (BindingFlags)60), levelState, new PersistentArgument(typeof(string)) { String = "G114" });
                    // we now have the data dict

                    if (node.DataInputs[1].Source == null)
                        evt.PersistentCallsList.AddRunMethod(typeof(Dictionary<string, System.Object>).GetMethod("set_Item"), savedDict, new PersistentArgument(typeof(string)) { String = node.DataInputs[0].DefaultStringValue }, new PersistentArgument(typeof(string)) { String = node.DataInputs[1].DefaultStringValue });
                    else
                    {
                        if (node.DataInputs[1].Source.CompEvt != evt) throw new Exception("Can't transfer data for saved vars! (todo)");
                        if (node.DataInputs[1].Source.UseCompAsParam) throw new Exception("Can't use event params for saved vars! (todo)");
                        evt.PersistentCallsList.AddRunMethod(typeof(Dictionary<string, System.Object>).GetMethod("set_Item"), savedDict, new PersistentArgument(typeof(string)) { String = node.DataInputs[0].DefaultStringValue }, evt.PersistentCallsList.IndexOf(node.DataInputs[1].Source.CompCall));
                    }


                    int saveFlag = evt.PersistentCallsList.FindOrAddGetTyper("SLZ.Marrow.SaveData.SaveFlags, SLZ.Marrow");

                    var getEnum = MakeCall<Enum>("Parse", new Type[] { typeof(Type), typeof(string) });
                    getEnum.PersistentArguments[0].ToRetVal(saveFlag, typeof(Type));
                    getEnum.PersistentArguments[1].FSetType(PersistentArgumentType.String).FSetString("Complete");
                    evt.PersistentCallsList.Add(getEnum);

                    var saveIt = MakeCall("SLZ.Bonelab.SaveData.DataManager, Assembly-CSharp, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null.TrySaveActiveSave");
                    saveIt.FSetArguments(new PersistentArgument().FSetType(PersistentArgumentType.ReturnValue).FSetInt(evt.PersistentCallsList.IndexOf(getEnum)).FSetString("SLZ.Marrow.SaveData.SaveFlags, SLZ.Marrow"));
                    evt.PersistentCallsList.Add(saveIt);

                    // compile next node.
                    var evtNext3 = node.FlowOutputs[0].Target?.Node;
                    if (evtNext3 != null)
                        evtNext3.Book.CompileNode(evt, evtNext3, dataRoot);
                }
                break;
            case "get_saved_string_var":
                {
                    // kys
                    evt.PersistentCallsList.Add(MakeCall("SLZ.Bonelab.SaveData.DataManager, Assembly-CSharp, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null.get_ActiveSave"));
                    int activeSave = evt.PersistentCallsList.Count - 1;
                    int saveT = evt.PersistentCallsList.FindOrAddGetTyper("SLZ.Bonelab.SaveData.Save, Assembly-CSharp");
                    int progT = evt.PersistentCallsList.FindOrAddGetTyper("SLZ.Bonelab.SaveData.PlayerProgression, Assembly-CSharp");
                    int getProgMeth = evt.PersistentCallsList.FindOrAddGetMethodInfo(saveT, "get_Progression", new Type[] { }, new Type[] { });
                    int progression = evt.PersistentCallsList.AddRunMethod(getProgMeth, activeSave);
                    int getLevelState = evt.PersistentCallsList.FindOrAddGetMethodInfo(progT, "get_LevelState", new Type[] { }, new Type[] { });
                    int levelState = evt.PersistentCallsList.AddRunMethod(getLevelState, progression);
                    int savedDict = evt.PersistentCallsList.AddRunMethod(typeof(Dictionary<string, Dictionary<string, System.Object>>).GetMethod("get_Item", (BindingFlags)60), levelState, new PersistentArgument(typeof(string)) { String = "G114" });
                    // we now have the data dict

                    int getter = evt.PersistentCallsList.AddRunMethod(typeof(Dictionary<string, System.Object>).GetMethod("get_Item"), savedDict, new PersistentArgument(typeof(string)) { String = node.DataInputs[0].DefaultStringValue });

                    evt.PersistentCallsList.AddDebugLog(getter);

                    node.DataOutputs[0].CompEvt = evt;
                    node.DataOutputs[0].CompCall = evt.PersistentCallsList[getter]; //todo

                    // compile next node.
                    var evtNext3 = node.FlowOutputs[0].Target?.Node;
                    if (evtNext3 != null)
                        evtNext3.Book.CompileNode(evt, evtNext3, dataRoot);
                }
                break;
            case "flow_redirect": // basically a no-op, just continue
                {
                    var nextNode = node.FlowOutputs.FirstOrDefault()?.Target?.Node;
                    if (nextNode != null)
                        nextNode.Book.CompileNode(evt, nextNode, dataRoot);
                }
                break;
            default:
                if (node.BookTag.Contains("_scene_") && node.BookTag.EndsWith("_var"))
                {
                    if (node.BookTag.StartsWith("get_"))
                        GetSceneVar(null);
                    else SetSceneVar(null);
                    return;
                }
                else if (node.BookTag.Contains("_gobj_") && node.BookTag.EndsWith("_var"))
                {
                    if (node.BookTag.StartsWith("get_"))
                        GetSceneVar((GameObject)node.DataInputs[1].DefaultObject);
                    else SetSceneVar((GameObject)node.DataInputs[2].DefaultObject);
                    return;
                }
                else if (node.BookTag.StartsWith("delegate"))
                    throw new NotImplementedException("Error! Delegates are no longer supported for security reasons.");
                return;
        }
    }

    public override void PostCompile(SerializedBowl bowl)
    {
        handleSceneVars(bowl);
    }
    private void handleSceneVars(SerializedBowl bowl)
    {
        // First, figure var gameobjs
        List<(GameObject, Type)> vars = new();
        foreach (var node in bowl.NodeDatas)
            if (node.Book == this && ((node.BookTag.StartsWith("get_scene_") || node.BookTag.StartsWith("set_scene_")) && node.BookTag.EndsWith("_var")))
            {
                // find the compstorager transf
                for (int i = 0; i < bowl.LastGenerated.transform.childCount; i++)
                {
                    GameObject c = bowl.LastGenerated.transform.GetChild(i).gameObject;
                    if (c.name.StartsWith("TEMP_scene_") && c.gameObject.name.EndsWith("_var_" + node.DataInputs[0].DefaultStringValue))
                    {
                        vars.Add((c, node.BookTag.StartsWith("set") ? node.DataInputs[1].Type : node.DataOutputs[0].Type));
                        break;
                    }
                }
            }
        vars = vars.Distinct().ToList();

        // early exit if none
        if (vars.Count == 0) return;

        // we have vars and need to do a ton of bs
        // move entry event to LastGenerated, so it can possibly be retargetted
        var movedEntryEvt = bowl.LastGenerated.transform.StoreComp<UltEventHolder>("Moved Entry Event");
        movedEntryEvt.Event.EnsurePCallList();
        movedEntryEvt.Event.CopyFrom(bowl.Event);

        bowl.Event.Clear(); // god

        // I FORGOR ABT PARAMS
        // we need to transfer params to the moved entry evt :(
        foreach (var pcall in movedEntryEvt.Event.PersistentCallsList.ToArray())
            for (int i = 0; i < pcall.PersistentArguments.Length; i++)
            {
                PersistentArgument argument = pcall.PersistentArguments[i];
                if (argument.Type == PersistentArgumentType.Parameter)
                {
                    new PendingConnection(bowl.EntryNode.DataOutputs[argument.FGetInt()], movedEntryEvt.Event, pcall, i).Connect(bowl.LastGenerated.transform);
                    // so this is awkward
                    // PendingConnection.Connect() is expected to run before a pcall is in the list, not after
                    var getr = movedEntryEvt.Event.PersistentCallsList[movedEntryEvt.Event.PersistentCallsList.Count - 1];
                    movedEntryEvt.Event.PersistentCallsList.Remove(getr);
                    movedEntryEvt.Event.PersistentCallsList.SafeInsert(movedEntryEvt.Event.PersistentCallsList.IndexOf(pcall), getr);
                    pcall.PersistentArguments[i].FSetInt(movedEntryEvt.Event.PersistentCallsList.IndexOf(pcall) - 1);
                }
            }


        var varEnsurementRoot = bowl.LastGenerated.transform.StoreTransform("Scene Var Ensurement");

        foreach ((GameObject, Type) varData in vars)
        {
            string varName = varData.Item1.name.Substring(5); // the scene_var name
            var varStoragerData = PendingConnection.CompStoragers[varData.Item2]; // this tells us what compstorager the scene_var uses
            var reffedTempStorager = varData.Item1.GetComponent(varStoragerData.Item1);

            // omfg im an NOT setting all this shii up manually
            // spawn et prefab with ensurement and targ compstorager fetching (made with noodled evts!!!! the tool is helping the tool develop lol)
            GameObject ensurer = GameObject.Instantiate(VarEnsurer, varEnsurementRoot);
            ensurer.SetActive(true);
            ensurer.name = varName.Split('_').Last() + " Ensurer";
            ensurer.transform.parent = varEnsurementRoot;
            ensurer.AddComponent<LifeCycleEvtEditorRunner>();

            // give ensurer the targ var comp store name
            ensurer.transform.GetChild(0).gameObject.name = varName;

            // place the compstorager on the scene_var template
            Component storger = ensurer.transform.GetChild(0).gameObject.AddComponent(varStoragerData.Item1);
            // we need to figure the default value for this scene var
            // crawl down the bowl untill a vars.get_or_init happens
            bool SearchForDef(SerializedNode curNode)
            {
                if (curNode.Book == this && curNode.Name.StartsWith("vars.get_or_init_scene_") && varName.EndsWith(curNode.DataInputs[0].DefaultStringValue))
                {
                    // found it!
                    varStoragerData.Item2.SetValue(storger, curNode.DataInputs[1].GetDefault());
                    return true;
                }
                else
                    foreach (var o in curNode.FlowOutputs)
                        if (o.Target != null && SearchForDef(o.Target.Node))
                            return true;
                return false;
            }
            if (!SearchForDef(bowl.EntryNode))
            {
                // didnt find initter, use default value
                // get before init??? we have to use type defaults then :/
                if (varStoragerData.Item2.PropertyType.IsValueType)
                    varStoragerData.Item2.SetValue(storger, Activator.CreateInstance(varStoragerData.Item2.PropertyType));
                else varStoragerData.Item2.SetValue(storger, null);
            }
            if (storger is TextMeshPro tmp)
            {
                tmp.enabled = false;
                tmp.GetComponent<Renderer>().enabled = false;
            }

            // give the ensurer the targ compstorager type
            ensurer.transform.GetChild(2).GetChild(2).GetComponent<UltEventHolder>().Event.PersistentCallsList[0].PersistentArguments[0].String = varStoragerData.Item1.AssemblyQualifiedName;
            ensurer.transform.GetChild(2).GetChild(2).GetChild(0).GetComponent<UltEventHolder>().Event.PersistentCallsList[0].PersistentArguments[0].String = varStoragerData.Item1.AssemblyQualifiedName;
            // god

            // okay, now that we've got the targ scene_var_storager in VarEnsurer.retval,
            // we just need to add some ultevent code to:
            // 1. Retarget evts that use this scene_var
            // 2. destroy this VarEnsurer instance
            // RAHHHHH

            var postEnsurementEvt = ensurer.transform.GetChild(2).GetChild(1).GetComponent<LifeCycleEvents>().EnableEvent;
            Type XRComp = GetExtType("XRInteractorAffordanceStateProvider", XRAssembly);
            var CompStoragerXRRef = ensurer.transform.GetChild(2).GetChild(4).GetComponent(XRComp);

            List<(Component, UltEventBase)> evtsThatUseVar = new();
            foreach (Component comp in bowl.EventHolder.gameObject.GetComponentsInChildren(typeof(Component), true)) // scan all comps for Ult fields :(
                foreach (var field in comp.GetType().GetFields(UltEventUtils.AnyAccessBindings))
                    if (typeof(UltEventBase).IsAssignableFrom(field.FieldType))
                    {
                        UltEventBase evt = field.GetValue(comp) as UltEventBase;
                        if (evt == null || evt.PersistentCallsList == null || !evt.PersistentCallsList.Any(pcall => pcall.Target == reffedTempStorager))
                            continue;
                        evtsThatUseVar.Add((comp, evt));
                    }

            // set the tempreffer's targ, to TempRef
            var tempRefRef = ensurer.transform.GetChild(3).GetComponent(XRComp);
            MethodInfo toJson = typeof(JsonUtility).GetMethod("ToJson", new Type[] { typeof(object) });
            MethodInfo regReplace = typeof(System.Text.RegularExpressions.Regex).GetMethod("Replace", new Type[] { typeof(string), typeof(string), typeof(string) });
            XRComp.GetField("m_InteractorSource", UltEventUtils.AnyAccessBindings).SetValue(tempRefRef, reffedTempStorager);
            {
                // post Ensurement, we'll get TempRef as a SerializedReference
                var jsoTemper = new PersistentCall(toJson, null);
                jsoTemper.PersistentArguments[0].FSetType(PersistentArgumentType.Object).Object = tempRefRef;
                postEnsurementEvt.PersistentCallsList.Add(jsoTemper);
                // now cut the pre-ref
                var prerefCut = new PersistentCall(regReplace, null);
                prerefCut.PersistentArguments[0].ToRetVal(postEnsurementEvt.PersistentCallsList.Count - 1, typeof(string));
                prerefCut.PersistentArguments[1].String = "^(.*\"m_InteractorSource\":)";
                prerefCut.PersistentArguments[2].String = "";
                postEnsurementEvt.PersistentCallsList.Add(prerefCut);
                // now cut the post-ref
                var postrefCut = new PersistentCall(regReplace, null);
                postrefCut.PersistentArguments[0].ToRetVal(postEnsurementEvt.PersistentCallsList.Count - 1, typeof(string));
                postrefCut.PersistentArguments[1].String = ",\"m_I(.)*";
                postrefCut.PersistentArguments[2].String = "";
                postEnsurementEvt.PersistentCallsList.Add(postrefCut);
            }

            // now, foreach event that refs this var, we'll retarget them from the above SerializedRef to the below SerializedRef
            //omfg ultevents suck
            {
                // jsonify the XRComp that's reffing our ensured targ scene compstorager
                var jsoTemper = new PersistentCall(toJson, null);
                jsoTemper.PersistentArguments[0].FSetType(PersistentArgumentType.Object).Object = ensurer.transform.GetChild(2).GetChild(3).GetComponent(XRComp);
                postEnsurementEvt.PersistentCallsList.Add(jsoTemper);
                // now cut the pre-ref
                var prerefCut = new PersistentCall(regReplace, null);
                prerefCut.PersistentArguments[0].ToRetVal(postEnsurementEvt.PersistentCallsList.Count - 1, typeof(string));
                prerefCut.PersistentArguments[1].String = "^(.*\"m_InteractorSource\":)";
                prerefCut.PersistentArguments[2].String = "";
                postEnsurementEvt.PersistentCallsList.Add(prerefCut);
                // now cut the post-ref
                var postrefCut = new PersistentCall(regReplace, null);
                postrefCut.PersistentArguments[0].ToRetVal(postEnsurementEvt.PersistentCallsList.Count - 1, typeof(string));
                postrefCut.PersistentArguments[1].String = ",\"m_I(.)*";
                postrefCut.PersistentArguments[2].String = "";
                postEnsurementEvt.PersistentCallsList.Add(postrefCut);
            }
            int tempRefIdx = postEnsurementEvt.PersistentCallsList.Count - 4;
            int sceneRefIdx = postEnsurementEvt.PersistentCallsList.Count - 1;

            /*var dbg = new PersistentCall(typeof(Debug).GetMethod("Log", new Type[] { typeof(object) }), null);
            dbg.PersistentArguments[0].ToRetVal(tempRefIdx, typeof(object));
            postEnsurementEvt.PersistentCallsList.Add(dbg);

            var dbg2 = new PersistentCall(typeof(Debug).GetMethod("Log", new Type[] { typeof(object) }), null);
            dbg2.PersistentArguments[0].ToRetVal(sceneRefIdx, typeof(object));
            postEnsurementEvt.PersistentCallsList.Add(dbg2);*/

            foreach (var evt in evtsThatUseVar)
            {
                // this event has pcalls where Target=reffedTempStorager
                // in postEnsurementEvt, we need to toJson evt, RegReplace

                var jsoTemper = new PersistentCall(toJson, null);
                jsoTemper.PersistentArguments[0].FSetType(PersistentArgumentType.Object).Object = evt.Item1;
                postEnsurementEvt.PersistentCallsList.Add(jsoTemper);
                // replace tempRef with sceneRef
                var temp2Scene = new PersistentCall(regReplace, null);
                temp2Scene.PersistentArguments[0].ToRetVal(postEnsurementEvt.PersistentCallsList.Count - 1, typeof(string));
                temp2Scene.PersistentArguments[1].ToRetVal(tempRefIdx, typeof(string));
                temp2Scene.PersistentArguments[2].ToRetVal(sceneRefIdx, typeof(string));
                postEnsurementEvt.PersistentCallsList.Add(temp2Scene);
                //fromjson overwrite
                var jsoOver = new PersistentCall(typeof(JsonUtility).GetMethod("FromJsonOverwrite"), null);
                jsoOver.PersistentArguments[0].ToRetVal(postEnsurementEvt.PersistentCallsList.Count - 1, typeof(string));
                jsoOver.PersistentArguments[1].FSetType(PersistentArgumentType.Object).Object = evt.Item1;
                postEnsurementEvt.PersistentCallsList.Add(jsoOver);
            }
            // temp is done for; Kill.
            var tdelCall = new PersistentCall(typeof(UnityEngine.Object).GetMethod("DestroyImmediate", new Type[] { typeof(UnityEngine.Object) }), null);
            tdelCall.PersistentArguments[0].FSetType(PersistentArgumentType.Object).Object = reffedTempStorager.gameObject;
            postEnsurementEvt.PersistentCallsList.Add(tdelCall);
            // finally, kill off this so it's done
            var delCall = new PersistentCall(typeof(UnityEngine.Object).GetMethod("DestroyImmediate", new Type[] { typeof(UnityEngine.Object) }), null);
            delCall.PersistentArguments[0].FSetType(PersistentArgumentType.Object).Object = ensurer;
            postEnsurementEvt.PersistentCallsList.Add(delCall);
        }
        // make entry event enable varEnsurementRoot, causing the ensurers to ensure & die
        var sact = new PersistentCall(typeof(GameObject).GetMethod("SetActive"), varEnsurementRoot.gameObject);
        sact.PersistentArguments[0].Bool = true;
        bowl.Event.PersistentCallsList.Add(sact);
        bowl.Event.PersistentCallsList.Add(new PersistentCall(typeof(UltEventHolder).GetMethod("Invoke", new Type[] { }), movedEntryEvt));
    }
    [SerializeField] GameObject VarEnsurer;

    public override void VerifyNodeUI(UltNoodleNodeView nodeUI)
    {
        if (nodeUI == null) return;
        try
        {
            if (nodeUI?.Node?.Name?.StartsWith("vars.") ?? false)
            {
                nodeUI.DataInputs?.First()?.SetEnabled(false);
            }

            var style = nodeUI.Q("node-border").style;
            void SetColor(Color c)
            {
                style.borderBottomColor = c;
                style.borderLeftColor = c;
                style.borderRightColor = c;
                style.borderTopColor = c;
            }

            if (nodeUI.Node.Name.StartsWith("flow"))
                SetColor(Color.white * .8f);
            else if (nodeUI.Node.Name.StartsWith("math"))
                SetColor(Color.blue * .5f);
        }
        catch (Exception ex)
        {
            Debug.LogError("[NoodledEvents]: Error Verifying node UI! \n Node Booktag: " + (nodeUI?.Node?.BookTag ?? "null"));
            Debug.LogException(ex);
        }
    }
}
#endif
