#if UNITY_EDITOR
using NoodledEvents;
using SLZ.Marrow;
using SLZ.Marrow.Pool;
using SLZ.Marrow.Utilities;
using SLZ.VRMK;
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
    public static NodeDef IfDef;
    public static NodeDef WaitDef;
    public override void CollectDefs(Action<IEnumerable<NodeDef>, float> progressCallback, Action completedCallback)
    {
        List<NodeDef> allDefs = new();

        #region FLOW
        // flow.if
        allDefs.Add(IfDef = new NodeDef(this, "flow.if",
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

            // bowl storagers
            allDefs.Add(new NodeDef(this, $"vars.set_bowl_{typeName}_var",
                inputs: () => new[] { new Pin("Exec"), new Pin("name", typeof(string), @const: true), new Pin("value", storager.Key) },
                outputs: () => new[] { new Pin("done") },
                bookTag: $"set_bowl_{typeName}_var"));
            allDefs.Add(new NodeDef(this, $"vars.get_bowl_{typeName}_var",
                inputs: () => new[] { new Pin("Exec"), new Pin("name", typeof(string), @const: true) },
                outputs: () => new[] { new Pin("done"), new Pin("value", storager.Key) },
                bookTag: $"get_bowl_{typeName}_var"));
            if (storager.Key != typeof(object))
                allDefs.Add(new NodeDef(this, $"vars.get_or_init_bowl_{typeName}_var",
                    inputs: () => new[] { new Pin("Exec"), new Pin("name", typeof(string), @const: true), new Pin("default/init value", storager.Key, @const: true) },
                    outputs: () => new[] { new Pin("done"), new Pin("value", storager.Key) },
                    bookTag: $"get_or_init_bowl_{typeName}_var"));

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

            // scene storagers
            allDefs.Add(new NodeDef(this, $"vars.set_scene_{typeName}_var",
                inputs: () => new[] { new Pin("Exec"), new Pin("name", typeof(string), @const: true), new Pin("value", storager.Key), new Pin("Global", typeof(bool), @const: true) },
                outputs: () => new[] { new Pin("done") },
                bookTag: $"set_scene_{typeName}_var"));
            allDefs.Add(new NodeDef(this, $"vars.get_scene_{typeName}_var",
                inputs: () => new[] { new Pin("Exec"), new Pin("name", typeof(string), @const: true), new Pin("Global", typeof(bool), @const: true) },
                outputs: () => new[] { new Pin("done"), new Pin("value", storager.Key) },
                bookTag: $"get_scene_{typeName}_var"));
            if (storager.Key != typeof(object))
                allDefs.Add(new NodeDef(this, $"vars.get_or_init_scene_{typeName}_var",
                    inputs: () => new[] { new Pin("Exec"), new Pin("name", typeof(string), @const: true), new Pin("default/init value", storager.Key, @const: true), new Pin("Global", typeof(bool), @const:true) },
                    outputs: () => new[] { new Pin("done"), new Pin("value", storager.Key) },
                    bookTag: $"get_or_init_scene_{typeName}_var"));
        }

        // Saved Sys.String vars
        allDefs.Add(new NodeDef(this, "vars.has_saved_string_var",
            inputs: () => new[] { new Pin("Exec"), new Pin("Var Name", typeof(string)) },
            outputs: () => new[] { new Pin("done"), new Pin("Has", typeof(bool)) },
            bookTag: "has_saved_string_var"
            )); 
        allDefs.Add(new NodeDef(this, "vars.set_saved_string_var",
            inputs: () => new[] { new Pin("Exec"), new Pin("Var Name", typeof(string)), new Pin("save data", typeof(string)) },
            outputs: () => new[] { new Pin("done") },
            bookTag: "set_saved_string_var"
            ));
        allDefs.Add(new NodeDef(this, "vars.get_saved_string_var",
                inputs: () => new[] { new Pin("Exec"), new Pin("Var Name", typeof(string)) },
                outputs: () => new[] { new Pin("done"), new Pin("save data", typeof(string)) },
                bookTag: "get_saved_string_var"));
        allDefs.Add(new NodeDef(this, "vars.get_or_init_saved_string_var",
               inputs: () => new[] { new Pin("Exec"), new Pin("Var Name", typeof(string)), new Pin("Default/Init Value", typeof(string)) },
               outputs: () => new[] { new Pin("done"), new Pin("save data", typeof(string)) },
               bookTag: "get_or_init_saved_string_var"));
        #endregion

        #region ASYNC
        // Async doesnt really need its own region but it looks cleaner if every catagory has a region
        allDefs.Add(WaitDef = new NodeDef(this, "async.Wait",
            inputs: () => new[] { new Pin("Start"), new Pin("seconds", typeof(float)),
            new Pin("embedded", typeof(bool), true)},
            outputs: () => new[] { new Pin("On Started"), new Pin("After \"seconds\"") },
            bookTag: "wait"));
        #endregion

        #region MARROW
        allDefs.Add(new NodeDef(this, "player.LocalRigManager",
            inputs: () => new[] { new Pin("Exec"), },
            outputs: () => new[] { new Pin("Got"), new Pin("LocalPlayer Rig", typeof(RigManager)) },
            bookTag: "local_rig_manager"));
        allDefs.Add(new NodeDef(this, "player.GetControllerRig",
            inputs: () => new[] { new Pin("Exec"), new Pin("Player/Rig", typeof(RigManager)) },
            outputs: () => new[] { new Pin("Got"), new Pin("Controller Rig", typeof(ControllerRig)) },
            bookTag: "get_controller_rig"));
        allDefs.Add(new NodeDef(this, "player.GetHealth",
            inputs: () => new[] { new Pin("Exec"), new Pin("Player/Rig", typeof(RigManager)) },
            outputs: () => new[] { new Pin("Got"), new Pin("Health", typeof(Player_Health)) },
            bookTag: "get_health"));
        allDefs.Add(new NodeDef(this, "player.GetGrips",
            inputs: () => new[] { new Pin("Exec"), new Pin("Player/Rig", typeof(RigManager)) },
            outputs: () => new[] { new Pin("Got"), new Pin("Grips", typeof(Grip[])) },
            bookTag: "get_grips"));
        allDefs.Add(new NodeDef(this, "player.GetInventorySlots",
            inputs: () => new[] { new Pin("Exec"), new Pin("Player/Rig", typeof(RigManager)) },
            outputs: () => new[] { new Pin("Got"), new Pin("Inventory", typeof(InventorySlotReceiver[])) },
            bookTag: "get_inventory"));
        allDefs.Add(new NodeDef(this, "player.GetLeftHand",
            inputs: () => new[] { new Pin("Exec"), new Pin("Player/Rig", typeof(RigManager)) },
            outputs: () => new[] { new Pin("Got"), new Pin("Left Hand", typeof(Hand)) },
            bookTag: "get_LeftHand"));
        allDefs.Add(new NodeDef(this, "player.GetRightHand",
            inputs: () => new[] { new Pin("Exec"), new Pin("Player/Rig", typeof(RigManager)) },
            outputs: () => new[] { new Pin("Got"), new Pin("Right Hand", typeof(Hand)) },
            bookTag: "get_RightHand"));
        allDefs.Add(new NodeDef(this, "player.GetSkeletonRigidbody",
            inputs: () => new[] { new Pin("Exec"), new Pin("Player/Rig", typeof(RigManager)), new Pin("Skeleton Rigidbody", typeof(RigRigidBodies), @const:true) },
            outputs: () => new[] { new Pin("Got"), new Pin("mr. body", typeof(Rigidbody)) },
            bookTag: "get_rig_rigidbody"));

        #endregion

        progressCallback.Invoke(allDefs, 1);
        completedCallback.Invoke();
    }
    
    enum RigRigidBodies
    {
        Head,
        Neck,
        Chest,
        ShoulderLf,
        ElbowLf,
        BodyLogGrip,
        Hand_left,
        ShoulderRt,
        ElbowRt,
        Hand_right,
        Spine,
        Pelvis,
        HipLf,
        KneeLf,
        Foot_left,
        HipRt,
        KneeRt,
        Foot_right,
        Knee,
        Feet,
        DeciHead,
        DeciChest,
        BreastLf,
        BreastRt,
        DeciShoulderLf,
        UpperarmLf,
        DeciElbowLf,
        ForearmLf,
        DeciHandLf,
        SoftHandLf,
        DeciShoulderRt,
        UpperarmRt,
        DeciElbowRt,
        ForearmRt,
        DeciHandRt,
        SoftHandRt,
        DeciSpine,
        DeciPelvis,
        ButtLf,
        ButtRt,
        DeciHipLf,
        ThighLf,
        DeciHipRt,
        ThighRt,
    }
    readonly string[] rbPaths = new string[] 
    {
        "PhysicsRig/Head",
        "PhysicsRig/Neck",
        "PhysicsRig/Chest",
        "PhysicsRig/ShoulderLf",
        "PhysicsRig/ElbowLf",
        "PhysicsRig/ElbowLf/BodyLogSlot/BodyLog/spheregrip",
        "PhysicsRig/Hand (left)",
        "PhysicsRig/ShoulderRt",
        "PhysicsRig/ElbowRt",
        "PhysicsRig/Hand (right)",
        "PhysicsRig/Spine",
        "PhysicsRig/Pelvis",
        "PhysicsRig/HipLf",
        "PhysicsRig/KneeLf",
        "PhysicsRig/Foot (left)",
        "PhysicsRig/HipRt",
        "PhysicsRig/KneeRt",
        "PhysicsRig/Foot (right)",
        "PhysicsRig/Knee",
        "PhysicsRig/Feet",
        "PhysicsRig/DeciHead",
        "PhysicsRig/DeciChest",
        "PhysicsRig/DeciChest/BreastLf",
        "PhysicsRig/DeciChest/BreastRt",
        "PhysicsRig/DeciShoulderLf",
        "PhysicsRig/DeciShoulderLf/UpperarmLf",
        "PhysicsRig/DeciElbowLf",
        "PhysicsRig/DeciElbowLf/ForearmLf",
        "PhysicsRig/DeciHandLf",
        "PhysicsRig/DeciHandLf/SoftHandLf",
        "PhysicsRig/DeciShoulderRt",
        "PhysicsRig/DeciShoulderRt/UpperarmRt",
        "PhysicsRig/DeciElbowRt",
        "PhysicsRig/DeciElbowRt/ForearmRt",
        "PhysicsRig/DeciHandRt",
        "PhysicsRig/DeciHandRt/SoftHandRt",
        "PhysicsRig/DeciSpine",
        "PhysicsRig/DeciPelvis",
        "PhysicsRig/DeciPelvis/ButtLf",
        "PhysicsRig/DeciPelvis/ButtRt",
        "PhysicsRig/DeciHipLf",
        "PhysicsRig/DeciHipLf/ThighLf",
        "PhysicsRig/DeciHipRt",
        "PhysicsRig/DeciHipRt/ThighRt"
    };

    public override void CompileNode(UltEventBase evt, SerializedNode node, Transform dataRoot)
    {
        base.CompileNode(evt, node, dataRoot); 
        
        void SetSceneOrGobjVar(GameObject gobjRoot)
        {
            // Type Agnostic set var code

            // NAME IS CONST ONLY
            if (node.DataInputs[0].Source != null) node.DataInputs[0].Connect(null);
            string nameChoice = node.DataInputs[0].DefaultStringValue;
            var setPin = node.DataInputs.FirstOrDefault(ni => ni.Name == "value");

            // scene vars are made to be retargetted!
            (Type holdT, (MethodInfo get, MethodInfo set) methods) storagerData = PendingConnection.CompStoragers[setPin.Type];

            Component varStore;
            if (gobjRoot != null)
            {
                string varName = $"gobj_{setPin.Type.Type.GetFriendlyName()}_var_" + nameChoice;
                GameObject varHolder = gobjRoot.transform.Find(varName)?.gameObject;
                varHolder ??= gobjRoot.transform.StoreComp(storagerData.holdT, varName).gameObject;
                varStore = varHolder.GetComponent(storagerData.holdT);
            }
            else
            {
                string varName = $"SCENE_{setPin.Type.Type.GetFriendlyName()}_var_" + nameChoice;
                varStore = node.Bowl.LastGenerated.transform.Find(varName + "/templateVar")?.gameObject.GetComponent(storagerData.holdT);
                varStore ??= node.Bowl.LastGenerated.transform.StoreTransform(varName).StoreComp(storagerData.holdT, "templateVar");
            }
            //int ensureCall = evt.PersistentCallsList.AddPCallInt(typeof(GameObject), "SetActive", varStore.transform.parent.gameObject, typeof(bool));
            //evt.PersistentCallsList[ensureCall].PersistentArguments[0].Bool = true;
            var setCall = new PersistentCall(storagerData.methods.set, varStore);
            evt.PersistentCallsList.Add(setCall);
            setPin.QuickCompile(evt, setCall, 0, dataRoot);

            node.CompileNext(evt, dataRoot);
            return;
        }
        void GetSceneOrGobjVar(GameObject gobjRoot)
        {
            // Type Agnostic Get var code

            // NAME IS CONST ONLY
            if (node.DataInputs[0].Source != null) node.DataInputs[0].Connect(null);
            string nameChoice = node.DataInputs[0].DefaultStringValue;
            object defaultValue = node.DataInputs.FirstOrDefault(ni => ni.Name == "default/init value")?.GetDefault();

            // scene vars are made to be retargetted!
            (Type holdT, (MethodInfo get, MethodInfo set) methods) storagerData = PendingConnection.CompStoragers[node.DataOutputs[0].Type];

            Component varStore;
            if (gobjRoot != null)
            {
                string varName = $"gobj_{node.DataOutputs[0].Type.Type.GetFriendlyName()}_var_" + nameChoice;
                GameObject varHolder = gobjRoot.transform.Find(varName)?.gameObject;
                varHolder ??= gobjRoot.transform.StoreComp(storagerData.holdT, varName).gameObject;
                varStore = varHolder.GetComponent(storagerData.holdT);
                if (defaultValue != null)
                {
                    // this is a get_or_init node, which should reset var to default value on-enable too
                    storagerData.methods.set.Invoke(varStore, new object[] { defaultValue });
                    var resetComp = node.Bowl.LastGenerated.GetComponent<LifeCycleEvents>();
                    if (resetComp == null) resetComp = node.Bowl.LastGenerated.AddComponent<LifeCycleEvents>();
                    var resetPcall = new PersistentCall(storagerData.methods.set, varStore);
                    resetPcall.PersistentArguments[0].Value = defaultValue;
                    resetComp.EnableEvent.PersistentCallsList.Add(resetPcall);
                }
            }
            else
            {
                string varName = $"SCENE_{node.DataOutputs[0].Type.Type.GetFriendlyName()}_var_" + nameChoice;
                varStore = node.Bowl.LastGenerated.transform.Find(varName + "/templateVar")?.gameObject.GetComponent(storagerData.holdT);
                varStore ??= node.Bowl.LastGenerated.transform.StoreTransform(varName).StoreComp(storagerData.holdT, "templateVar");
                storagerData.methods.set.Invoke(varStore, new object[] { defaultValue });
                int ensureCall = evt.PersistentCallsList.AddPCallInt(typeof(GameObject), "SetActive", varStore.transform.parent.gameObject, typeof(bool));
                evt.PersistentCallsList[ensureCall].PersistentArguments[0].Bool = true;
            }
            var getCall = new PersistentCall(storagerData.methods.get, varStore);
            evt.PersistentCallsList.Add(getCall);
            node.DataOutputs[0].CompCall = getCall;
            node.DataOutputs[0].CompEvt = evt;

            node.CompileNext(evt, dataRoot);
            return;
        }
        
        switch (node.BookTag)
        {
            case "get_rig_rigidbody":
                {
                    var objPath = evt.PersistentCallsList.AddPCall(typeof(ObjectPathExtensions), "ObjectPath", typeof(Component));
                    node.DataInputs[0].QuickCompile(evt, objPath, 0, dataRoot);
                    var strFormat = evt.PersistentCallsList.AddPCall(typeof(string), "Format", typeof(string), typeof(object));
                    strFormat.PersistentArguments[0].String = "{0}/" + rbPaths[node.DataInputs[1].DefaultIntValue];
                    strFormat.PersistentArguments[1].ToRetVal(evt.PersistentCallsList.IndexOf(objPath), typeof(object));
                    var getGobj = evt.PersistentCallsList.AddPCall(typeof(GameObject), "Find", typeof(string));
                    getGobj.PersistentArguments[0].ToRetVal(evt.PersistentCallsList.IndexOf(strFormat), typeof(string));
                    var getComp = evt.PersistentCallsList.AddPCall(typeof(Accessors), nameof(Accessors.GetComponent), typeof(UnityEngine.Object), typeof(string));
                    getComp.PersistentArguments[0].ToRetVal(evt.PersistentCallsList.IndexOf(getGobj), typeof(UnityEngine.Object));
                    getComp.PersistentArguments[1].String = "Rigidbody";
                    node.DataOutputs[0].CompEvt = evt;
                    node.DataOutputs[0].CompCall = getComp;
                }
                node.CompileNext(evt, dataRoot);
                break;
            case "get_RightHand":
                {
                    int getPathCall = evt.PersistentCallsList.AddPCallInt(typeof(ObjectPathExtensions), "ObjectPath", typeof(Component));
                    node.DataInputs[0].QuickCompile(evt, getPathCall, 0, dataRoot);
                    int strFormCall = evt.PersistentCallsList.AddPCallInt(typeof(string), "Format", typeof(string), typeof(object));
                    evt.PersistentCallsList[strFormCall].PersistentArguments[0].String = "/{0}/PhysicsRig/Hand (right)";
                    evt.PersistentCallsList[strFormCall].PersistentArguments[1].ToRetVal(getPathCall, typeof(object));
                    int findCall = evt.PersistentCallsList.AddPCallInt(typeof(Transform), "Find", node.Bowl.transform, typeof(string));
                    evt.PersistentCallsList[findCall].PersistentArguments[0].ToRetVal(strFormCall, typeof(string));
                    int getCompCall = evt.PersistentCallsList.AddPCallInt(typeof(Accessors), "GetComponent", node.Bowl.transform, typeof(UnityEngine.Object), typeof(string));
                    evt.PersistentCallsList[getCompCall].PersistentArguments[0].ToRetVal(findCall, typeof(UnityEngine.Object));
                    evt.PersistentCallsList[getCompCall].PersistentArguments[1].String = "Hand";
                    node.DataOutputs[0].CompEvt = evt;
                    node.DataOutputs[0].CompCall = evt.PersistentCallsList[getCompCall];
                }
                node.CompileNext(evt, dataRoot);
                break;
            case "get_LeftHand":
                {
                    int getPathCall = evt.PersistentCallsList.AddPCallInt(typeof(ObjectPathExtensions), "ObjectPath", typeof(Component));
                    node.DataInputs[0].QuickCompile(evt, getPathCall, 0, dataRoot);
                    int strFormCall = evt.PersistentCallsList.AddPCallInt(typeof(string), "Format", typeof(string), typeof(object));
                    evt.PersistentCallsList[strFormCall].PersistentArguments[0].String = "/{0}/PhysicsRig/Hand (left)";
                    evt.PersistentCallsList[strFormCall].PersistentArguments[1].ToRetVal(getPathCall, typeof(object));
                    int findCall = evt.PersistentCallsList.AddPCallInt(typeof(Transform), "Find", node.Bowl.transform, typeof(string));
                    evt.PersistentCallsList[findCall].PersistentArguments[0].ToRetVal(strFormCall, typeof(string));
                    int getCompCall = evt.PersistentCallsList.AddPCallInt(typeof(Accessors), "GetComponent", node.Bowl.transform, typeof(UnityEngine.Object), typeof(string));
                    evt.PersistentCallsList[getCompCall].PersistentArguments[0].ToRetVal(findCall, typeof(UnityEngine.Object));
                    evt.PersistentCallsList[getCompCall].PersistentArguments[1].String = "Hand";
                    node.DataOutputs[0].CompEvt = evt;
                    node.DataOutputs[0].CompCall = evt.PersistentCallsList[getCompCall];
                }
                node.CompileNext(evt, dataRoot);
                break;
            case "get_inventory":
                {
                    int gobj = evt.PersistentCallsList.AddPCallInt(typeof(Accessors), "GetGameObject", typeof(Component));
                    node.DataInputs[0].QuickCompile(evt, gobj, 0, dataRoot);
                    int getGripType = evt.PersistentCallsList.FindOrAddGetTyper<InventorySlotReceiver>();
                    int getGripMethod = evt.PersistentCallsList.FindOrAddGetMethodInfo(typeof(GameObject).GetMethod("GetComponentsInChildren", UltEventUtils.AnyAccessBindings, null, new Type[] { typeof(Type), typeof(bool) }, null));
                    int getCompsCall = evt.PersistentCallsList.AddRunDbgMethod2(getGripMethod, gobj, false, evt, dataRoot, new object[] { getGripType, new PersistentArgument().FSetType(PersistentArgumentType.Bool).FSetInt(1) });
                    node.DataOutputs[0].CompEvt = evt;
                    node.DataOutputs[0].CompCall = evt.PersistentCallsList[getCompsCall];
                }
                node.CompileNext(evt, dataRoot);
                break;
            case "get_grips":
                {
                    int gobj = evt.PersistentCallsList.AddPCallInt(typeof(Accessors), "GetGameObject", typeof(Component));
                    node.DataInputs[0].QuickCompile(evt, gobj, 0, dataRoot);
                    int getGripType = evt.PersistentCallsList.FindOrAddGetTyper<Grip>();
                    int getGripMethod = evt.PersistentCallsList.FindOrAddGetMethodInfo(typeof(GameObject).GetMethod("GetComponentsInChildren", UltEventUtils.AnyAccessBindings, null, new Type[] { typeof(Type), typeof(bool) }, null));
                    int getCompsCall = evt.PersistentCallsList.AddRunDbgMethod2(getGripMethod, gobj, false, evt,dataRoot, new object[] { getGripType, new PersistentArgument().FSetType(PersistentArgumentType.Bool).FSetInt(1) });
                    node.DataOutputs[0].CompEvt = evt;
                    node.DataOutputs[0].CompCall = evt.PersistentCallsList[getCompsCall];
                }
                node.CompileNext(evt, dataRoot);
                break;
            case "get_health":
                {
                    int getCompCall = evt.PersistentCallsList.AddPCallInt(typeof(Accessors), "GetComponent", node.Bowl.transform, typeof(UnityEngine.Object), typeof(string));
                    node.DataInputs[0].QuickCompile(evt, getCompCall, 0, dataRoot);
                    evt.PersistentCallsList[getCompCall].PersistentArguments[1].String = "Player_Health";
                    node.DataOutputs[0].CompEvt = evt;
                    node.DataOutputs[0].CompCall = evt.PersistentCallsList[getCompCall];
                }
                node.CompileNext(evt, dataRoot);
                break;
            case "get_controller_rig":
                {
                    int getPathCall = evt.PersistentCallsList.AddPCallInt(typeof(ObjectPathExtensions), "ObjectPath", typeof(Component));
                    node.DataInputs[0].QuickCompile(evt, getPathCall, 0, dataRoot);
                    int strFormCall = evt.PersistentCallsList.AddPCallInt(typeof(string), "Format", typeof(string), typeof(object));
                    evt.PersistentCallsList[strFormCall].PersistentArguments[0].String = "/{0}/VRControllerRig";
                    evt.PersistentCallsList[strFormCall].PersistentArguments[1].ToRetVal(getPathCall, typeof(object));
                    int findCall = evt.PersistentCallsList.AddPCallInt(typeof(Transform), "Find", node.Bowl.transform, typeof(string));
                    evt.PersistentCallsList[findCall].PersistentArguments[0].ToRetVal(strFormCall, typeof(string));
                    int getCompCall = evt.PersistentCallsList.AddPCallInt(typeof(Accessors), "GetComponent", node.Bowl.transform, typeof(UnityEngine.Object), typeof(string));
                    evt.PersistentCallsList[getCompCall].PersistentArguments[0].ToRetVal(findCall, typeof(UnityEngine.Object));
                    evt.PersistentCallsList[getCompCall].PersistentArguments[1].String = "ControllerRig";
                    node.DataOutputs[0].CompEvt = evt;
                    node.DataOutputs[0].CompCall = evt.PersistentCallsList[getCompCall];
                }
                node.CompileNext(evt, dataRoot);
                break;
            case "local_rig_manager":
                {
                    int findCall = evt.PersistentCallsList.AddPCallInt(typeof(Transform), "Find", node.Bowl.transform, typeof(string));
                    evt.PersistentCallsList[findCall].PersistentArguments[0].String = "/RigManager(bonelab) [0]";
                    int getCompCall = evt.PersistentCallsList.AddPCallInt(typeof(Accessors), "GetComponent", node.Bowl.transform, typeof(UnityEngine.Object), typeof(string));
                    evt.PersistentCallsList[getCompCall].PersistentArguments[0].ToRetVal(findCall, typeof(UnityEngine.Object));
                    evt.PersistentCallsList[getCompCall].PersistentArguments[1].String = "RigManager";
                    node.DataOutputs[0].CompEvt = evt;
                    node.DataOutputs[0].CompCall = evt.PersistentCallsList[getCompCall];
                }
                node.CompileNext(evt, dataRoot);
                break;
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
                        // is embedded - place at root if dataroot disabled

                        var asyncEvt = (dataRoot.gameObject.activeSelf ? dataRoot : node.Bowl.LastGenerated.transform).StoreComp<DelayedUltEventHolder>("Embedded Async Event");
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
                    cloneCall.PersistentArguments[0].FSetString(typeof(UnityEngine.Object).AssemblyQualifiedName).FSetType(PersistentArgumentType.Object).FSetObject(slowDataRoot.gameObject);
                    cloneCall.PersistentArguments[1].FSetString(typeof(UnityEngine.Transform).AssemblyQualifiedName).FSetType(PersistentArgumentType.Object);
                    evt.PersistentCallsList.Add(cloneCall);

                    // cleanup
                    var delCall = new PersistentCall(typeof(UnityEngine.Object).GetMethod("DestroyImmediate", new Type[] { typeof(UnityEngine.Object) }), null);
                    delCall.PersistentArguments[0].FSetType(PersistentArgumentType.Object).FSetObject(slowDataRoot.gameObject);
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

                    int invokeIdx = evt.PersistentCallsList.AddPCallInt(typeof(UltEventHolder), "InvokeIf", truEvt, typeof(bool));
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

                    var flipIdx = evt.PersistentCallsList.AddPCall(typeof(object), "Equals", typeof(bool), typeof(bool));
                    node.DataInputs[0].QuickCompile(evt, evt.PersistentCallsList[evt.PersistentCallsList.IndexOf(flipIdx)], 0, logicT.transform);
                    evt.PersistentCallsList[evt.PersistentCallsList.IndexOf(flipIdx)].PersistentArguments[1].FSetType(PersistentArgumentType.Bool).FSetString(typeof(bool).AssemblyQualifiedName).FSetInt(0);
                    
                    int invkeIdx = evt.PersistentCallsList.AddPCallInt(typeof(UltEventHolder), "InvokeIf", falseEvt, typeof(bool));
                    evt.PersistentCallsList[invkeIdx].PersistentArguments[0].ToRetVal(evt.PersistentCallsList.IndexOf(flipIdx), typeof(bool));

                    var next = node.FlowOutputs[1];
                    next.Target.Node.Book.CompileNode(falseEvt.Event, next.Target.Node, logicT.transform);
                }
                if (node.FlowOutputs.Length > 2 && node.FlowOutputs[2].Target != null)
                {
                    // has post-if logic
                    var next = node.FlowOutputs[2];
                    next.Target.Node.Book.CompileNode(evt, next.Target.Node, dataRoot.transform);
                }
                return;
            case "add_floats":
                {
                    int aIdx = evt.PersistentCallsList.AddPCallInt(typeof(Operators), "Add", typeof(float), typeof(float));
                    var pcall = evt.PersistentCallsList[aIdx]; int latestIdx() => evt.PersistentCallsList.IndexOf(pcall);
                    node.DataInputs[0].QuickCompile(evt, latestIdx(), 0, dataRoot);
                    node.DataInputs[1].QuickCompile(evt, latestIdx(), 1, dataRoot);
                    node.DataOutputs[0].CompEvt = evt;
                    node.DataOutputs[0].CompCall = pcall;
                    node.CompileNext(evt, dataRoot);
                }
                return;
            case "mul_floats":
                {
                    int aIdx = evt.PersistentCallsList.AddPCallInt(typeof(Operators), "Multiply", typeof(float), typeof(float));
                    var pcall = evt.PersistentCallsList[aIdx]; int latestIdx() => evt.PersistentCallsList.IndexOf(pcall);
                    node.DataInputs[0].QuickCompile(evt, latestIdx(), 0, dataRoot);
                    node.DataInputs[1].QuickCompile(evt, latestIdx(), 1, dataRoot);
                    node.DataOutputs[0].CompEvt = evt;
                    node.DataOutputs[0].CompCall = pcall;
                    node.CompileNext(evt, dataRoot);
                }
                return;
            case "div_floats":
                {
                    int aIdx = evt.PersistentCallsList.AddPCallInt(typeof(Operators), "Divide", typeof(float), typeof(float));
                    var pcall = evt.PersistentCallsList[aIdx]; int latestIdx() => evt.PersistentCallsList.IndexOf(pcall);
                    node.DataInputs[0].QuickCompile(evt, latestIdx(), 0, dataRoot);
                    node.DataInputs[1].QuickCompile(evt, latestIdx(), 1, dataRoot);
                    node.DataOutputs[0].CompEvt = evt;
                    node.DataOutputs[0].CompCall = pcall;
                    node.CompileNext(evt, dataRoot);
                }
                return;
            case "sub_floats":
                {
                    int aIdx = evt.PersistentCallsList.AddPCallInt(typeof(Operators), "Subtract", typeof(float), typeof(float));
                    var pcall = evt.PersistentCallsList[aIdx]; int latestIdx() => evt.PersistentCallsList.IndexOf(pcall);
                    node.DataInputs[0].QuickCompile(evt, latestIdx(), 0, dataRoot);
                    node.DataInputs[1].QuickCompile(evt, latestIdx(), 1, dataRoot);
                    node.DataOutputs[0].CompEvt = evt;
                    node.DataOutputs[0].CompCall = pcall;
                    node.CompileNext(evt, dataRoot);
                }
                return;
            case "greater":
                {
                    int aIdx = evt.PersistentCallsList.AddPCallInt(typeof(Operators), "GreaterThan", typeof(float), typeof(float));
                    var pcall = evt.PersistentCallsList[aIdx]; int latestIdx() => evt.PersistentCallsList.IndexOf(pcall);
                    node.DataInputs[0].QuickCompile(evt, latestIdx(), 0, dataRoot);
                    node.DataInputs[1].QuickCompile(evt, latestIdx(), 1, dataRoot);
                    node.DataOutputs[0].CompEvt = evt;
                    node.DataOutputs[0].CompCall = pcall;
                    node.CompileNext(evt, dataRoot);
                }
                return;
            case "lesser":
                {
                    int aIdx = evt.PersistentCallsList.AddPCallInt(typeof(Operators), "LessThan", typeof(float), typeof(float));
                    var pcall = evt.PersistentCallsList[aIdx]; int latestIdx() => evt.PersistentCallsList.IndexOf(pcall);
                    node.DataInputs[0].QuickCompile(evt, latestIdx(), 0, dataRoot);
                    node.DataInputs[1].QuickCompile(evt, latestIdx(), 1, dataRoot);
                    node.DataOutputs[0].CompEvt = evt;
                    node.DataOutputs[0].CompCall = pcall;
                    node.CompileNext(evt, dataRoot);
                }
                return;
            case "add_ints":
                {
                    int aIdx = evt.PersistentCallsList.AddPCallInt(typeof(Operators), "Add", typeof(int), typeof(int));
                    var pcall = evt.PersistentCallsList[aIdx]; int latestIdx() => evt.PersistentCallsList.IndexOf(pcall);
                    node.DataInputs[0].QuickCompile(evt, latestIdx(), 0, dataRoot);
                    node.DataInputs[1].QuickCompile(evt, latestIdx(), 1, dataRoot);
                    node.DataOutputs[0].CompEvt = evt;
                    node.DataOutputs[0].CompCall = pcall;
                    node.CompileNext(evt, dataRoot);
                }
                return;
            case "mul_ints":
                {
                    int aIdx = evt.PersistentCallsList.AddPCallInt(typeof(Operators), "Multiply", typeof(int), typeof(int));
                    var pcall = evt.PersistentCallsList[aIdx]; int latestIdx() => evt.PersistentCallsList.IndexOf(pcall);
                    node.DataInputs[0].QuickCompile(evt, latestIdx(), 0, dataRoot);
                    node.DataInputs[1].QuickCompile(evt, latestIdx(), 1, dataRoot);
                    node.DataOutputs[0].CompEvt = evt;
                    node.DataOutputs[0].CompCall = pcall;
                    node.CompileNext(evt, dataRoot);
                }
                return;
            case "div_ints":
                {
                    int aIdx = evt.PersistentCallsList.AddPCallInt(typeof(Operators), "Divide", typeof(int), typeof(int));
                    var pcall = evt.PersistentCallsList[aIdx]; int latestIdx() => evt.PersistentCallsList.IndexOf(pcall);
                    node.DataInputs[0].QuickCompile(evt, latestIdx(), 0, dataRoot);
                    node.DataInputs[1].QuickCompile(evt, latestIdx(), 1, dataRoot);
                    node.DataOutputs[0].CompEvt = evt;
                    node.DataOutputs[0].CompCall = pcall;
                    node.CompileNext(evt, dataRoot);
                }
                return;
            case "sub_ints":
                {
                    int aIdx = evt.PersistentCallsList.AddPCallInt(typeof(Operators), "Subtract", typeof(int), typeof(int));
                    var pcall = evt.PersistentCallsList[aIdx]; int latestIdx() => evt.PersistentCallsList.IndexOf(pcall);
                    node.DataInputs[0].QuickCompile(evt, latestIdx(), 0, dataRoot);
                    node.DataInputs[1].QuickCompile(evt, latestIdx(), 1, dataRoot);
                    node.DataOutputs[0].CompEvt = evt;
                    node.DataOutputs[0].CompCall = pcall;
                    node.CompileNext(evt, dataRoot);
                }
                return;
            case "greater_ints":
                {
                    int aIdx = evt.PersistentCallsList.AddPCallInt(typeof(Operators), "GreaterThan", typeof(int), typeof(int));
                    var pcall = evt.PersistentCallsList[aIdx]; int latestIdx() => evt.PersistentCallsList.IndexOf(pcall);
                    node.DataInputs[0].QuickCompile(evt, latestIdx(), 0, dataRoot);
                    node.DataInputs[1].QuickCompile(evt, latestIdx(), 1, dataRoot);
                    node.DataOutputs[0].CompEvt = evt;
                    node.DataOutputs[0].CompCall = pcall;
                    node.CompileNext(evt, dataRoot);
                }
                return;
            case "lesser_ints":
                {
                    int aIdx = evt.PersistentCallsList.AddPCallInt(typeof(Operators), "LessThan", typeof(int), typeof(int));
                    var pcall = evt.PersistentCallsList[aIdx]; int latestIdx() => evt.PersistentCallsList.IndexOf(pcall);
                    node.DataInputs[0].QuickCompile(evt, latestIdx(), 0, dataRoot);
                    node.DataInputs[1].QuickCompile(evt, latestIdx(), 1, dataRoot);
                    node.DataOutputs[0].CompEvt = evt;
                    node.DataOutputs[0].CompCall = pcall;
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
                    // autoconvert?
                    throw new NotSupportedException("set_global_SystemObject_var is no longer supported");
                }
            case "get_global_SystemObject_var":
                {
                    // autoconvert?
                    throw new NotSupportedException("get_global_SystemObject_var is no longer supported");
                }
            case "has_saved_string_var":
                {
                    evt.PersistentCallsList.Add(MakeCall("SLZ.Bonelab.SaveData.DataManager, Assembly-CSharp, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null.get_ActiveSave"));
                    int activeSave = evt.PersistentCallsList.Count - 1;
                    int saveT = evt.PersistentCallsList.FindOrAddGetTyper("SLZ.Bonelab.SaveData.Save, Assembly-CSharp");
                    int progT = evt.PersistentCallsList.FindOrAddGetTyper("SLZ.Bonelab.SaveData.PlayerProgression, Assembly-CSharp");
                    int getProgMeth = evt.PersistentCallsList.FindOrAddGetMethodInfo(saveT, "get_Progression", new Type[] { }, new Type[] { });
                    int progression = evt.PersistentCallsList.AddRunMethod(getProgMeth, activeSave);
                    int getLevelState = evt.PersistentCallsList.FindOrAddGetMethodInfo(progT, "get_LevelState", new Type[] { }, new Type[] { });
                    int levelState = evt.PersistentCallsList.AddRunMethod(getLevelState, progression);
                    int savedDict = evt.PersistentCallsList.AddRunMethod(typeof(Dictionary<string, Dictionary<string, object>>).GetMethod("get_Item", (BindingFlags)60), levelState, new PersistentArgument(typeof(string)) { String = "G114" });
                    // we now have the data dict
                    int run = evt.PersistentCallsList.AddRunMethod(typeof(Dictionary<string, object>).GetMethod("ContainsKey", (BindingFlags)60), savedDict, node.DataInputs[0]);
                    node.DataOutputs[0].CompEvt = evt;
                    node.DataOutputs[0].CompCall = evt.PersistentCallsList[run];
                }
                node.CompileNext(evt, dataRoot);
                break;
            case "set_saved_string_var":
                {
                    
                    evt.PersistentCallsList.Add(MakeCall("SLZ.Bonelab.SaveData.DataManager, Assembly-CSharp, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null.get_ActiveSave"));
                    int activeSave = evt.PersistentCallsList.Count - 1;
                    int saveT = evt.PersistentCallsList.FindOrAddGetTyper("SLZ.Bonelab.SaveData.Save, Assembly-CSharp");
                    int progT = evt.PersistentCallsList.FindOrAddGetTyper("SLZ.Bonelab.SaveData.PlayerProgression, Assembly-CSharp");
                    int getProgMeth = evt.PersistentCallsList.FindOrAddGetMethodInfo(saveT, "get_Progression", new Type[] { }, new Type[] { });
                    int progression = evt.PersistentCallsList.AddRunMethod(getProgMeth, activeSave);
                    int getLevelState = evt.PersistentCallsList.FindOrAddGetMethodInfo(progT, "get_LevelState", new Type[] { }, new Type[] { });
                    int levelState = evt.PersistentCallsList.AddRunMethod(getLevelState, progression);
                    int savedDict = evt.PersistentCallsList.AddRunMethod(typeof(Dictionary<string, Dictionary<string, object>>).GetMethod("get_Item", (BindingFlags)60), levelState, new PersistentArgument(typeof(string)) { String = "G114" });
                    // we now have the data dict


                    evt.PersistentCallsList.AddRunMethod(typeof(Dictionary<string, object>).GetMethod("set_Item"), savedDict, node.DataInputs[0], node.DataInputs[1]);


                    int saveFlag = evt.PersistentCallsList.FindOrAddGetTyper("SLZ.Marrow.SaveData.SaveFlags, SLZ.Marrow");

                    var getEnum = MakeCall<Enum>("Parse", new Type[] { typeof(Type), typeof(string) });
                    getEnum.PersistentArguments[0].ToRetVal(saveFlag, typeof(Type));
                    getEnum.PersistentArguments[1].FSetType(PersistentArgumentType.String).FSetString("Complete");
                    evt.PersistentCallsList.Add(getEnum);

                    var saveIt = MakeCall("SLZ.Bonelab.SaveData.DataManager, Assembly-CSharp, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null.TrySaveActiveSave");
                    saveIt.FSetArguments(new PersistentArgument().FSetType(PersistentArgumentType.ReturnValue).FSetInt(evt.PersistentCallsList.IndexOf(getEnum)).FSetString("SLZ.Marrow.SaveData.SaveFlags, SLZ.Marrow"));
                    evt.PersistentCallsList.Add(saveIt);

                    // compile next node.
                    node.CompileNext(evt, dataRoot);
                }
                break;
            case "get_saved_string_var":
            case "get_or_init_saved_string_var":
                {
                    evt.PersistentCallsList.Add(MakeCall("SLZ.Bonelab.SaveData.DataManager, Assembly-CSharp, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null.get_ActiveSave"));
                    int activeSave = evt.PersistentCallsList.Count - 1;
                    int saveT = evt.PersistentCallsList.FindOrAddGetTyper("SLZ.Bonelab.SaveData.Save, Assembly-CSharp");
                    int progT = evt.PersistentCallsList.FindOrAddGetTyper("SLZ.Bonelab.SaveData.PlayerProgression, Assembly-CSharp");
                    int getProgMeth = evt.PersistentCallsList.FindOrAddGetMethodInfo(saveT, "get_Progression", new Type[] { }, new Type[] { });
                    int progression = evt.PersistentCallsList.AddRunMethod(getProgMeth, activeSave);
                    int getLevelState = evt.PersistentCallsList.FindOrAddGetMethodInfo(progT, "get_LevelState", new Type[] { }, new Type[] { });
                    int levelState = evt.PersistentCallsList.AddRunMethod(getLevelState, progression);
                    int savedDict = evt.PersistentCallsList.AddRunMethod(typeof(Dictionary<string, Dictionary<string, object>>).GetMethod("get_Item", (BindingFlags)60), levelState, new PersistentArgument(typeof(string)) { String = "G114" });
                    // we now have the data dict

                    if (node.DataInputs.Length == 2)
                    {
                        int has = evt.PersistentCallsList.AddRunMethod(typeof(Dictionary<string, object>).GetMethod("ContainsKey"), savedDict, node.DataInputs[0]);
                        var flip = evt.PersistentCallsList.AddPCall(typeof(object), "Equals", typeof(object), typeof(object));
                        flip.PersistentArguments[0].ToRetVal(has, typeof(object));
                        flip.PersistentArguments[1].FSetType(PersistentArgumentType.Bool);

                        var ensurementEvt = dataRoot.StoreComp<UltEventHolder>("saved_var_init");
                        var dictStore = ensurementEvt.gameObject.AddComponent<SystemObjectHolder>();
                        evt.PersistentCallsList.AddPCall(typeof(SystemObjectHolder), "set_HeldValue", dictStore, typeof(object)).PersistentArguments[0].ToRetVal(savedDict, typeof(object));
                        evt.PersistentCallsList.AddPCall(typeof(UltEventHolder), "InvokeIf", ensurementEvt, typeof(bool)).PersistentArguments[0].ToRetVal(evt.PersistentCallsList.IndexOf(flip), typeof(bool));

                        {
                            var ensurEvt = ensurementEvt.Event.PersistentCallsList;
                            var getDictStor = ensurEvt.AddPCall(typeof(SystemObjectHolder), "get_HeldValue", dictStore);
                            int initter = ensurEvt.AddRunMethod(typeof(Dictionary<string, object>).GetMethod("set_Item"), ensurEvt.IndexOf(getDictStor), node.DataInputs[0], node.DataInputs[1]);
                        }
                    }

                    int getter = evt.PersistentCallsList.AddRunMethod(typeof(Dictionary<string, object>).GetMethod("get_Item"), savedDict, node.DataInputs[0]);

                    evt.PersistentCallsList.AddDebugLog(getter);

                    node.DataOutputs[0].CompEvt = evt;
                    node.DataOutputs[0].CompCall = evt.PersistentCallsList[getter];

                    node.CompileNext(evt, dataRoot);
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
                if (node.BookTag.EndsWith("_var")) {
                    if (node.BookTag.Contains("_scene_") && node.BookTag.EndsWith("_var"))
                    {
                        if (node.BookTag.StartsWith("get_"))
                            GetSceneOrGobjVar(null);
                        else SetSceneOrGobjVar(null);
                        return;
                    }
                    else if (node.BookTag.Contains("_gobj_"))
                    {
                        GameObject targVarHolder;
                        if (node.BookTag.StartsWith("get_"))
                        {
                            targVarHolder = (GameObject)node.DataInputs[1].DefaultObject;
                            if (targVarHolder == null) throw new Exception("No gameobject supplied to Gameobject var!");
                            GetSceneOrGobjVar(targVarHolder);
                        }
                        else
                        {
                            targVarHolder = (GameObject)node.DataInputs[2].DefaultObject;
                            if (targVarHolder == null) throw new Exception("No gameobject supplied to Gameobject var!");
                            SetSceneOrGobjVar(targVarHolder);
                        }
                        return;
                    }
                    else if (node.BookTag.Contains("_bowl_"))
                    {
                        GameObject bowlVars = node.Bowl.LastGenerated.transform.FindOrCreateStore<Transform>("bowl_vars", true).gameObject;
                        if (node.BookTag.StartsWith("get_"))
                            GetSceneOrGobjVar(bowlVars);
                        else
                            SetSceneOrGobjVar(bowlVars);
                        return;
                    }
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
        var sceneNodes = bowl.EntryNode.GetDescendants().Where(d => d.Book == this && (d.Name.StartsWith("vars.set_scene_") || d.Name.StartsWith("vars.get_scene_") || d.Name.StartsWith("vars.get_or_init_scene_"))).Distinct();
        var evtsToRetarget = sceneNodes.SelectMany(sn => sn.CollectCompiledEvts());
        // shitttttt gunk droid
        // we dont know what components hold these evts,
        // just that they're under evt_generated
        // we'll compose a Dictionary<UltEventBase, MonoBehaviour> to map them to comps
        Dictionary<UltEventBase, Component> mappings = new() { { bowl.Event, bowl.EventHolder } };
        foreach (var c in bowl.LastGenerated.GetComponentsInChildren<MonoBehaviour>(true))
            foreach (var f in c.GetType().GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
                if (typeof(UltEventBase).IsAssignableFrom(f.FieldType))
                {
                    UltEventBase foundEvt = f.GetValue(c) as UltEventBase;
                    if (foundEvt == null) continue;
                    if (evtsToRetarget.Contains(foundEvt))
                        mappings[foundEvt] = c;
                }

        foreach (var n in sceneNodes)
        {
            // okay! we need to ensure the scene var exists.
            Type t; // get the type
            {
                if (n.Name.StartsWith("vars.set_scene_"))
                    t = n.DataInputs[1].Type;
                else if (n.Name.StartsWith("vars.get_"))
                    t = n.DataOutputs[0].Type;
                else throw new Exception("Unrecognized scene var node: " + n.Name);
            }
            // and get get/set data
            (Type holderT, (MethodInfo get, MethodInfo set) methods) storData = CookBook.PendingConnection.CompStoragers[t];

            bool isGlobal = n.DataInputs.Any(di => di.Name == "Global" && di.DefaultBoolValue);
            string varName = n.DataInputs[0].DefaultStringValue;
            string varGobjName = $"{(isGlobal ? "GLOBAL" : "SCENE")}_{t.GetFriendlyName()}_var_" + varName;

            Component tempStore = bowl.LastGenerated.transform.Find(varGobjName + "/templateVar")?.GetComponent(storData.holderT);
            if (tempStore.transform.parent.childCount > 1) continue; // already setup!
            tempStore.gameObject.SetActive(true);

            // scene call setup:
            var initter = tempStore.transform.parent.transform.StoreComp<LifeCycleEvents>("Init");
            initter.gameObject.AddComponent<LifeCycleEvtEditorRunner>();
            initter.gameObject.SetActive(true);
            var initEvt = initter.EnableEvent.PersistentCallsList;

            int findExisting = initEvt.AddPCallInt(typeof(GameObject), "Find", typeof(string));
            initEvt[findExisting].PersistentArguments[0].String = $"{varGobjName}_INSTANTIATED";
            initEvt.AddDebugLog("tried to find " + $"{varGobjName}");
            initEvt.AddDebugLog(findExisting);

            var foundHolder = initter.transform.StoreComp<ObjectHolder>("RealVar");
            int setFound1 = initEvt.AddPCallInt(typeof(ObjectHolder), "set_HeldValue", foundHolder, typeof(UnityEngine.Object));
            initEvt[setFound1].PersistentArguments[0].ToRetVal(findExisting, typeof(UnityEngine.Object));

            // is not null?
            int notExists = initEvt.AddPCallInt(typeof(object), "Equals", typeof(object), typeof(object));
            initEvt[notExists].PersistentArguments[0].ToRetVal(findExisting, typeof(UnityEngine.Object));
            initEvt[notExists].PersistentArguments[1].ToNull(typeof(UnityEngine.Object));

            initEvt.AddDebugLog("checking if the var doesn't exist:");
            initEvt.AddDebugLog(notExists);

            var varPlacer = initter.gameObject.AddComponent<UltEventHolder>();
            int trigPlacer = initEvt.AddPCallInt(typeof(UltEventHolder), "InvokeIf", varPlacer, typeof(bool));
            initEvt[trigPlacer].PersistentArguments[0].ToRetVal(notExists, typeof(bool));

            // have varPlacer setup the var.
            var placerEvt = varPlacer.Event.PersistentCallsList;

            placerEvt.AddDebugLog("placer evt started");

            int makeRealVar = placerEvt.AddPCallInt(typeof(UnityEngine.Object), "Instantiate", typeof(UnityEngine.Object), typeof(Transform));
            placerEvt[makeRealVar].PersistentArguments[0].Object = tempStore.gameObject;
            placerEvt[makeRealVar].PersistentArguments[1].ToNull(typeof(Transform));

            int fixName = placerEvt.AddPCallInt(typeof(UnityEngine.Object), "SetName", typeof(UnityEngine.Object), typeof(string));
            placerEvt[fixName].PersistentArguments[0].ToRetVal(makeRealVar, typeof(UnityEngine.Object));
            placerEvt[fixName].PersistentArguments[1].FSetString(varGobjName + "_INSTANTIATED");

            int setFound2 = placerEvt.AddPCallInt(typeof(ObjectHolder), "set_HeldValue", foundHolder, typeof(UnityEngine.Object));
            placerEvt[setFound2].PersistentArguments[0].ToRetVal(makeRealVar, typeof(UnityEngine.Object));

            placerEvt.AddDebugLog("made & set the new guy: ");
            placerEvt.AddDebugLog(makeRealVar);

            if (isGlobal)
            {
                int noDie = placerEvt.AddPCallInt(typeof(UnityEngine.Object), "DontDestroyOnLoad", typeof(UnityEngine.Object));
                placerEvt[noDie].PersistentArguments[0].ToRetVal(makeRealVar, typeof(UnityEngine.Object));
            }

            // var is placed, now ultswap
            int getFound = initEvt.AddPCallInt(typeof(ObjectHolder), "get_HeldValue", foundHolder);
            initEvt.AddDebugLog(getFound);

            int realVar = initEvt.AddPCallInt(typeof(Accessors), nameof(Accessors.GetComponent), typeof(UnityEngine.Object), typeof(string));
            initEvt[realVar].PersistentArguments[0].ToRetVal(getFound, typeof(UnityEngine.Object));
            initEvt[realVar].PersistentArguments[1].String = storData.holderT.Name;
            initEvt.AddDebugLog("found targ: ");
            initEvt.AddDebugLog(realVar);

            int setFound3 = initEvt.AddPCallInt(typeof(ObjectHolder), "set_HeldValue", foundHolder, typeof(UnityEngine.Object)); // gotta make RealVar hold the real var
            initEvt[setFound3].PersistentArguments[0].ToRetVal(realVar, typeof(UnityEngine.Object));

            var fkV = initter.transform.StoreComp<ObjectHolder>("FakeVar");
            fkV.HeldValue = tempStore;

            // to ultswap, first we need the string ID's of both
            int realID;
            {
                int mkJson = initEvt.AddPCallInt(typeof(JsonUtility), "ToJson", typeof(object));
                initEvt[mkJson].PersistentArguments[0].ToObjVal(foundHolder, typeof(object));
                int cutStart = initEvt.AddPCallInt(typeof(Accessors), nameof(Accessors.Replace), typeof(string), typeof(string), typeof(string));
                initEvt[cutStart].PersistentArguments[0].ToRetVal(mkJson, typeof(string));
                initEvt[cutStart].PersistentArguments[1].String = "{\"heldValue\":{";
                initEvt[cutStart].PersistentArguments[2].String = string.Empty;
                int cutEnd = initEvt.AddPCallInt(typeof(Accessors), nameof(Accessors.Replace), typeof(string), typeof(string), typeof(string));
                initEvt[cutEnd].PersistentArguments[0].ToRetVal(cutStart, typeof(string));
                initEvt[cutEnd].PersistentArguments[1].String = "}}";
                initEvt[cutEnd].PersistentArguments[2].String = string.Empty;

                realID = cutEnd;
            }
            initEvt.AddDebugLog("found real id:");
            initEvt.AddDebugLog(realID);
            int fakeID;
            {
                int mkJson = initEvt.AddPCallInt(typeof(JsonUtility), "ToJson", typeof(object));
                initEvt[mkJson].PersistentArguments[0].ToObjVal(fkV, typeof(object));
                int cutStart = initEvt.AddPCallInt(typeof(Accessors), nameof(Accessors.Replace), typeof(string), typeof(string), typeof(string));
                initEvt[cutStart].PersistentArguments[0].ToRetVal(mkJson, typeof(string));
                initEvt[cutStart].PersistentArguments[1].String = "{\"heldValue\":{";
                initEvt[cutStart].PersistentArguments[2].String = string.Empty;
                int cutEnd = initEvt.AddPCallInt(typeof(Accessors), nameof(Accessors.Replace), typeof(string), typeof(string), typeof(string));
                initEvt[cutEnd].PersistentArguments[0].ToRetVal(cutStart, typeof(string));
                initEvt[cutEnd].PersistentArguments[1].String = "}}";
                initEvt[cutEnd].PersistentArguments[2].String = string.Empty;

                fakeID = cutEnd;
            }
            initEvt.AddDebugLog("found fake id:");
            initEvt.AddDebugLog(fakeID);

            foreach (var kvp in mappings)
            {
                if (!kvp.Key.PersistentCallsList.Any(p => p.FGetTarget() == tempStore))
                    continue;
                int mkJson = initEvt.AddPCallInt(typeof(JsonUtility), "ToJson", typeof(object));
                initEvt[mkJson].PersistentArguments[0].ToObjVal(kvp.Value, typeof(object));
                initEvt.AddDebugLog(mkJson);
                int swappout = initEvt.AddPCallInt(typeof(Accessors), nameof(Accessors.Replace), typeof(string), typeof(string), typeof(string));
                initEvt[swappout].PersistentArguments[0].ToRetVal(mkJson, typeof(string));
                initEvt[swappout].PersistentArguments[1].ToRetVal(fakeID, typeof(string));
                initEvt[swappout].PersistentArguments[2].ToRetVal(realID, typeof(string));
                initEvt.AddDebugLog(swappout);
                int overWrite = initEvt.AddPCallInt(typeof(JsonUtility), "FromJsonOverwrite", typeof(string), typeof(object));
                initEvt[overWrite].PersistentArguments[0].ToRetVal(swappout, typeof(string));
                initEvt[overWrite].PersistentArguments[1].ToObjVal(kvp.Value, typeof(object));
            }

            // ...

            // ultswapping done, die :)
            int dieCall1 = initEvt.AddPCallInt(typeof(UnityEngine.Object), "DestroyImmediate", typeof(UnityEngine.Object));
            initEvt[dieCall1].PersistentArguments[0].Object = tempStore.gameObject;
            int dieCall2 = initEvt.AddPCallInt(typeof(UnityEngine.Object), "DestroyImmediate", typeof(UnityEngine.Object));
            initEvt[dieCall2].PersistentArguments[0].Object = initter.gameObject;
        }



        return;
    }
    [SerializeField] GameObject VarEnsurer;

    public override void VerifyNodeUI(UltNoodleNodeView nodeUI)
    {
        if (nodeUI == null) return;
        try
        {
            if (nodeUI?.Node?.Name?.StartsWith("vars.") ?? false)
                foreach (var di in nodeUI.DataInputs)
                {
                    if (di == null) continue;
                    if (di.name == "name" || di.name == "default/init value")
                        di.SetEnabled(false);
                }
            if (nodeUI?.Node?.BookTag == "get_rig_rigidbody")
                nodeUI.GetPortForDataInput(nodeUI.Node.DataInputs[1]).SetEnabled(false);
                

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
