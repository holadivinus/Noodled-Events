#if UNITY_EDITOR
using Cysharp.Threading.Tasks.Triggers;
using LabFusion.Marrow.Integration;
using SLZ.Marrow;
using SLZ.Marrow.Utilities;
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices.WindowsRuntime;
using UltEvents;
using UltEvents.Editor;
using Unity.VisualScripting;
using UnityEngine;
using System.Linq;
using System.Text.RegularExpressions;
using SLZ.Bonelab;

namespace NoodledEvents
{
    public class FusionCookBook : CookBook
    {
        public override void CollectDefs(Action<IEnumerable<NodeDef>, float> progressCallback, Action completedCallback)
        {
            List<NodeDef> defs = new();

            defs.Add(new NodeDef(this, "fusion.IsInstalled",
                () => new NodeDef.Pin[] { new("Check") },
                () => new NodeDef.Pin[] { new("Checked"), new("Has Fusion", typeof(bool)) }
                ));

            defs.Add(new NodeDef(this, "fusion.GetBowlOwner",
                () => new NodeDef.Pin[] { new("Get") },
                () => new NodeDef.Pin[] { new("Got"), new("Player Rig", typeof(RigManager)), new("Player ID", typeof(int)), new("Is LocalPlayer", typeof(bool)) }
                ));
            defs.Add(new NodeDef(this, "fusion.RequestTakeBowlOwnership",
                () => new NodeDef.Pin[] { new("Ask") },
                () => new NodeDef.Pin[] { new("Request Sent") }
                ));
            
            defs.Add(new NodeDef(this, "fusion.IsInServer",
                () => new NodeDef.Pin[] { new("Get") },
                () => new NodeDef.Pin[] { new("Got"), new("In Server", typeof(bool)) }
                ));

            defs.Add(new NodeDef(this, "fusion.IsHost",
                () => new NodeDef.Pin[] { new("Get") },
                () => new NodeDef.Pin[] { new("Got"), new("Is Host", typeof(bool)) }
                ));

            defs.Add(new NodeDef(this, "fusion.IsLoadedOnHost",
                () => new NodeDef.Pin[] { new("Get") },
                () => new NodeDef.Pin[] { new("Got"), new("Is Loaded by Host", typeof(bool)) }
                ));

            defs.Add(new NodeDef(this, "fusion.IsLoadedOnPlayer",
                () => new NodeDef.Pin[] { new("Get"), new("Player Rig", typeof(RigManager)) },
                () => new NodeDef.Pin[] { new("Got"), new("Is Loaded by Player", typeof(bool)) }
                ));
            defs.Add(new NodeDef(this, "fusion.IsLoadedOnPlayerID",
                () => new NodeDef.Pin[] { new("Get"), new("Player ID", typeof(int)) },
                () => new NodeDef.Pin[] { new("Got"), new("Is Loaded by Player", typeof(bool)) }
                ));
            defs.Add(new NodeDef(this, "fusion.IsLoadedOnEveryone",
                () => new NodeDef.Pin[] { new("Get") },
                () => new NodeDef.Pin[] { new("Got"), new("Is Loaded by All", typeof(bool)) }
                ));
            defs.Add(new NodeDef(this, "fusion.MoveExecutionToHost",
                () => new NodeDef.Pin[] { new("") },
                () => new NodeDef.Pin[] { new("") }
                ));
            defs.Add(new NodeDef(this, "fusion.MoveExecutionToPlayer",
                () => new NodeDef.Pin[] { new(""), new("Player Rig", typeof(RigManager)) },
                () => new NodeDef.Pin[] { new("") }
                ));
            defs.Add(new NodeDef(this, "fusion.MoveExecutionToPlayerID",
                () => new NodeDef.Pin[] { new(""), new("Player ID", typeof(int)) },
                () => new NodeDef.Pin[] { new("") }
                ));
            defs.Add(new NodeDef(this, "fusion.MoveExecutionToEveryone",
                () => new NodeDef.Pin[] { new("") },
                () => new NodeDef.Pin[] { new("") }
                ));
            defs.Add(new NodeDef(this, "fusion.MoveExecutionToOthers",
                () => new NodeDef.Pin[] { new("") },
                () => new NodeDef.Pin[] { new("") }
                ));
            defs.Add(new NodeDef(this, "fusion.GetPlayerCount",
                () => new NodeDef.Pin[] { new("Get") },
                () => new NodeDef.Pin[] { new("Got"), new("Player Count", typeof(int)) }
                ));
            defs.Add(new NodeDef(this, "fusion.GetRigs",
                () => new NodeDef.Pin[] { new("Get") },
                () => new NodeDef.Pin[] { new("Got"), new("Players", typeof(RigManager[])) }
                ));
            defs.Add(new NodeDef(this, "fusion.GetIDs",
                () => new NodeDef.Pin[] { new("Get")},
                () => new NodeDef.Pin[] { new("Got"), new("PlayerIDs", typeof(int[])) }
                ));
            defs.Add(new NodeDef(this, "fusion.GetRigPlayerID",
                () => new NodeDef.Pin[] { new("Get"), new("Rig", typeof(RigManager)) },
                () => new NodeDef.Pin[] { new("Got"), new("ID", typeof(int)) }
                ));
            defs.Add(new NodeDef(this, "fusion.GetPlayerIDRig",
                () => new NodeDef.Pin[] { new("Get"), new("ID", typeof(int)) },
                () => new NodeDef.Pin[] { new("Got"), new("Rig", typeof(RigManager)) }
                ));
            defs.Add(new NodeDef(this, "fusion.GetPlayerIDUsername",
                () => new NodeDef.Pin[] { new("Get"), new("ID", typeof(int)) },
                () => new NodeDef.Pin[] { new("Got"), new("name", typeof(string)) }
                ));
            defs.Add(new NodeDef(this, "fusion.GetPlayerUsername",
                () => new NodeDef.Pin[] { new("Get"), new("ID", typeof(RigManager)) },
                () => new NodeDef.Pin[] { new("Got"), new("name", typeof(string)) }
                ));
            defs.Add(new NodeDef(this, "fusion.GetServerName",
                () => new NodeDef.Pin[] { new("Get"), },
                () => new NodeDef.Pin[] { new("Got"), new("name", typeof(string)) }
                ));
            


            progressCallback.Invoke(defs, 1);
            completedCallback.Invoke();
        }
        public override void CompileNode(UltEventBase evt, SerializedNode node, Transform dataRoot)
        {
            base.CompileNode(evt, node, dataRoot);
            UltEventBase e = evt;

            Transform FDR() // fusion dataroot
            {
                var existing = node.Bowl.LastGenerated.transform.Find("fusion");
                if (existing) return existing;
                return node.Bowl.LastGenerated.transform.StoreTransform("fusion", enabled:true);
            }
            RPCBool GetIsLoadedOnHost()
            {
                var o = FDR().FindOrCreateStore<RPCBool>("HostHasLoaded", out bool isNew);
                if (isNew)
                {
                    var onLoad = o.gameObject.AddComponent<LifeCycleEvents>().EnableEvent.PersistentCallsList;
                    var onLoadIsHost = onLoad.AddPCall(typeof(ServerEvents), nameof(ServerEvents.IsHost), FDR().FindOrCreateStore<ServerEvents>());
                    var onLoadOnHost = o.gameObject.AddComponent<UltEventHolder>();
                    onLoad.AddPCall(typeof(UltEventHolder), nameof(UltEventHolder.InvokeIf), onLoadOnHost, typeof(bool))
                        .PersistentArguments[0].ToRetVal(onLoad.IndexOf(onLoadIsHost), typeof(bool));
                    onLoadOnHost.Event.PersistentCallsList.AddPCall(typeof(RPCBool), nameof(RPCBool.SetValue), o, typeof(bool))
                        .PersistentArguments[0].Bool = true;

                    // also reset flag on despawn
                    var onDisable = o.gameObject.GetComponent<LifeCycleEvents>().DisableEvent.PersistentCallsList;
                    var isHost2 = onDisable.AddPCall(typeof(ServerEvents), nameof(ServerEvents.IsHost), FDR().FindOrCreateStore<ServerEvents>());

                    var onDisableHostOnly = o.gameObject.AddComponent<UltEventHolder>();
                    onDisable.AddPCall(typeof(UltEventHolder), nameof(UltEventHolder.InvokeIf), onDisableHostOnly, typeof(bool))
                        .PersistentArguments[0].ToRetVal(onDisable.IndexOf(isHost2), typeof(bool));

                    onDisableHostOnly.AddPCall(typeof(RPCBool), nameof(RPCBool.SetValue), o, typeof(bool));
                }
                return o;
            }
            UltEventHolder GetOnPlayerLeave()
            {
                var plrE = FDR().FindOrCreateStore<ServerEvents>();
                if (plrE.onServerLeftHolder == null)
                    plrE.onServerLeftHolder = plrE.gameObject.AddComponent<UltEventHolder>();
                return plrE.onServerLeftHolder;
            }
            RPCString GetLoadees() // synced list of id's that've loaded this
            {
                var loadeeLand = FDR().FindOrCreateStore<RPCString>("LoadsTracker", out bool isNew);
                if (isNew)
                {
                    var reportsInt = loadeeLand.AddComponent<RPCInt>();
                    var listStr = loadeeLand;

                    // trigger reports by each client on-load
                    var lces = loadeeLand.gameObject.AddComponent<LifeCycleEvents>();
                    var loadEvt = lces.EnableEvent.PersistentCallsList;

                    var plrEvts = FDR().FindOrCreateStore<PlayerEvents>();
                    var localPlrID = loadEvt.AddPCall(typeof(PlayerEvents), nameof(PlayerEvents.GetLocalPlayerID), plrEvts);

                    loadEvt.AddPCall(typeof(RPCInt), nameof(RPCInt.SetValue), reportsInt, typeof(int))
                        .PersistentArguments[0].ToRetVal(loadEvt.IndexOf(localPlrID), typeof(int));

                    // manage reports as "listStr" by host
                    var onLoadReport = reportsInt.gameObject.AddComponent<UltEventHolder>();
                    reportsInt.onVariableChangedHolder = onLoadReport;

                    var isHost = onLoadReport.Event.PersistentCallsList.AddPCall(typeof(ServerEvents), nameof(ServerEvents.IsHost), FDR().FindOrCreateStore<ServerEvents>());

                    var onLoadReportOnHost = reportsInt.gameObject.AddComponent<UltEventHolder>();
                    onLoadReport.Event.PersistentCallsList.AddPCall(typeof(UltEventHolder), nameof(UltEventHolder.InvokeIf), onLoadReportOnHost, typeof(bool))
                        .PersistentArguments[0].ToRetVal(onLoadReport.Event.Idx(isHost), typeof(bool));

                    var newReport = onLoadReportOnHost.AddPCall(typeof(RPCInt), nameof(RPCInt.GetLatestValue), reportsInt);
                    var oldReports = onLoadReportOnHost.AddPCall(typeof(RPCString), nameof(RPCString.GetLatestValue), listStr);
                    

                    var plrIdStr = onLoadReportOnHost.AddPCall(typeof(string), nameof(string.Format), typeof(string), typeof(object));
                    plrIdStr.PersistentArguments[0].String = "[{0}]";
                    plrIdStr.PersistentArguments[1].ToRetVal(onLoadReportOnHost.Idx(newReport), typeof(object));

                    var oldReportsDistint = onLoadReportOnHost.AddPCall(typeof(Accessors), nameof(Accessors.Replace), typeof(string), typeof(string), typeof(string));
                    oldReportsDistint.PersistentArguments[0].ToRetVal(onLoadReportOnHost.Idx(oldReports), typeof(string));
                    oldReportsDistint.PersistentArguments[1].ToRetVal(onLoadReportOnHost.Idx(plrIdStr), typeof(string));

                    var finalReport = onLoadReportOnHost.AddPCall(typeof(string), nameof(string.Concat), typeof(string), typeof(string));
                    finalReport.PersistentArguments[0].ToRetVal(onLoadReportOnHost.Idx(oldReportsDistint), typeof(string));
                    finalReport.PersistentArguments[1].ToRetVal(onLoadReportOnHost.Idx(plrIdStr), typeof(string));

                    onLoadReportOnHost.Event.PersistentCallsList.AddPCall(typeof(RPCString), nameof(RPCString.SetValue), listStr, typeof(string))
                        .PersistentArguments[0].ToRetVal(onLoadReportOnHost.Event.Idx(finalReport), typeof(string));

                    // remove player ids that leave
                    UltEventHolder plrLeave = GetOnPlayerLeave();
                    var isPlrLeftOnHost = plrLeave.Event.PersistentCallsList.AddPCall(typeof(ServerEvents), nameof(ServerEvents.IsHost), FDR().FindOrCreateStore<ServerEvents>());

                    var plrLeftOnHost = loadeeLand.gameObject.AddComponent<UltEventHolder>();
                    plrLeave.Event.PersistentCallsList.AddPCall(typeof(UltEventHolder), nameof(UltEventHolder.InvokeIf), plrLeftOnHost, typeof(bool))
                        .PersistentArguments[0].ToRetVal(plrLeave.Event.Idx(isPlrLeftOnHost), typeof(bool));

                    var whoLeft = plrLeftOnHost.AddPCall(typeof(PlayerEvents), nameof(PlayerEvents.GetLatestPlayerID), FDR().FindOrCreateStore<PlayerEvents>());
                    var whoLeftStr = plrLeftOnHost.AddPCall(typeof(string), nameof(string.Format), typeof(string), typeof(object));
                    whoLeftStr.PersistentArguments[0].String = "[{0}]";
                    whoLeftStr.PersistentArguments[1].ToRetVal(plrLeftOnHost.Idx(whoLeft), typeof(object));

                    var curList = plrLeftOnHost.AddPCall(typeof(RPCString), nameof(RPCString.GetLatestValue), listStr);
                    
                    var finList = plrLeftOnHost.AddPCall(typeof(Accessors), nameof(Accessors.Replace), typeof(string), typeof(string), typeof(string));
                    finList.PersistentArguments[0].ToRetVal(plrLeftOnHost.Idx(curList), typeof(string));
                    finList.PersistentArguments[1].ToRetVal(plrLeftOnHost.Idx(whoLeftStr), typeof(string));
                    
                    var finalUpdate = plrLeftOnHost.AddPCall(typeof(RPCString), nameof(RPCString.SetValue), listStr, typeof(string));
                    finalUpdate.PersistentArguments[0].ToRetVal(plrLeftOnHost.Idx(finList), typeof(string));

                    // also reset load flag & loadlist on despawn
                    var onDisable = lces.DisableEvent.PersistentCallsList;
                    var isHost2 = onDisable.AddPCall(typeof(ServerEvents), nameof(ServerEvents.IsHost), FDR().FindOrCreateStore<ServerEvents>());

                    var onDisableHostOnly = reportsInt.gameObject.AddComponent<UltEventHolder>();
                    onDisable.AddPCall(typeof(UltEventHolder), nameof(UltEventHolder.InvokeIf), onDisableHostOnly, typeof(bool))
                        .PersistentArguments[0].ToRetVal(onDisable.IndexOf(isHost2), typeof(bool));

                    onDisableHostOnly.AddPCall(typeof(RPCString), nameof(RPCString.SetValue), listStr, typeof(string));
                }
                return loadeeLand;
            }
            PersistentCall AddID2Plr(object idGet, UltEventBase evt = null, List<PersistentCall> list = null)
            {
                if (list == null) list = evt.PersistentCallsList;
                if (evt == null) evt = e;

                // if its a remote player it'll be here:
                var targRemoteName = list.AddPCall(typeof(string), nameof(string.Format), typeof(string), typeof(object));
                targRemoteName.PersistentArguments[0].String = "[RigManager (Networked)] (ID {0})";
                if (idGet is NoodleDataInput @in)
                    @in.QuickCompile(evt, targRemoteName, 1, dataRoot);
                else if (idGet is PersistentCall pcall)
                    targRemoteName.PersistentArguments[1].ToRetVal(list.IndexOf(pcall), typeof(object));
                else if (idGet is int pcallIdx)
                    targRemoteName.PersistentArguments[1].ToRetVal(pcallIdx, typeof(object));

                // if it's a local player it'll be at the normal pos
                var locPlrId = list.AddPCall(typeof(PlayerEvents), nameof(PlayerEvents.GetLocalPlayerID), FDR().FindOrCreateStore<PlayerEvents>());
                
                var isLocalPlr = list.AddPCall(typeof(object), nameof(object.Equals), typeof(object), typeof(object));
                isLocalPlr.PersistentArguments[0].ToRetVal(list.IndexOf(locPlrId), typeof(object));
                if (idGet is NoodleDataInput @in2)
                    @in2.QuickCompile(evt, isLocalPlr, 1, dataRoot);
                else if (idGet is PersistentCall pcall)
                    isLocalPlr.PersistentArguments[1].ToRetVal(list.IndexOf(pcall), typeof(object));
                else if (idGet is int pcallIdx)
                    isLocalPlr.PersistentArguments[1].ToRetVal(pcallIdx, typeof(object));

                var targPath = list.AddPCall(typeof(Operators), nameof(Operators.Ternary), typeof(bool), typeof(object), typeof(object));
                targPath.PersistentArguments[0].ToRetVal(list.IndexOf(isLocalPlr), typeof(bool));
                targPath.PersistentArguments[1].FSetType(PersistentArgumentType.String).FSetString("RigManager(bonelab) [0]");
                targPath.PersistentArguments[2].ToRetVal(list.IndexOf(targRemoteName), typeof(object));

                var find = evt.PersistentCallsList.AddPCall(typeof(GameObject), "Find", typeof(string));
                find.PersistentArguments[0].ToRetVal(list.IndexOf(targPath), typeof(string));

                var getComp = evt.PersistentCallsList.AddPCall(typeof(Accessors), nameof(Accessors.GetComponent), typeof(UnityEngine.Object), typeof(string));
                getComp.PersistentArguments[0].ToRetVal(list.IndexOf(find), typeof(UnityEngine.Object));
                getComp.PersistentArguments[1].String = "RigManager";

                return getComp;
            }
            PersistentCall AddPlr2ID(object plrGet, List<PersistentCall> list = null)
            {
                if (list == null) list = evt.PersistentCallsList;
                var nameGet = list.AddPCall(typeof(UnityEngine.Object), "GetName", typeof(UnityEngine.Object));
                if (plrGet is NoodleDataInput @in)
                    @in.QuickCompile(evt, nameGet, 0, dataRoot);
                else if (plrGet is PersistentCall pcall)
                    nameGet.PersistentArguments[0].ToRetVal(list.IndexOf(pcall), typeof(UnityEngine.Object));
                else if (plrGet is int pcallIdx)
                    nameGet.PersistentArguments[0].ToRetVal(pcallIdx, typeof(UnityEngine.Object));

                // get id from remote player name
                var clean1 = list.AddPCall(typeof(Accessors), nameof(Accessors.Replace), typeof(string), typeof(string), typeof(string));
                clean1.PersistentArguments[0].ToRetVal(list.IndexOf(nameGet), typeof(string));
                clean1.PersistentArguments[1].String = "[RigManager (Networked)] (ID ";
                var clean2 = list.AddPCall(typeof(Accessors), nameof(Accessors.Replace), typeof(string), typeof(string), typeof(string));
                clean2.PersistentArguments[0].ToRetVal(list.IndexOf(clean1), typeof(string));
                clean2.PersistentArguments[1].String = ")";
                var remoteID = list.AddPCall(typeof(int), nameof(int.Parse), typeof(string));
                remoteID.PersistentArguments[0].ToRetVal(list.IndexOf(clean2), typeof(string));

                var localID = list.AddPCall(typeof(PlayerEvents), nameof(PlayerEvents.GetLocalPlayerID), FDR().FindOrCreateStore<PlayerEvents>());

                var shouldBeLocalID = list.AddPCall(typeof(object), nameof(object.Equals), typeof(object), typeof(object));
                shouldBeLocalID.PersistentArguments[0].ToRetVal(list.IndexOf(nameGet), typeof(string));
                shouldBeLocalID.PersistentArguments[1].FSetType(PersistentArgumentType.String).FSetString("RigManager(bonelab) [0]");

                var finID = list.AddPCall(typeof(Operators), nameof(Operators.Ternary), typeof(bool), typeof(object), typeof(object));
                finID.PersistentArguments[0].ToRetVal(list.IndexOf(shouldBeLocalID), typeof(bool));
                finID.PersistentArguments[1].ToRetVal(list.IndexOf(localID), typeof(object));
                finID.PersistentArguments[2].ToRetVal(list.IndexOf(remoteID), typeof(object));

                return finID;
            }
            string packetSeperator = "6MIZA";
            string gObjCompSeperator = "ZqSjY";
            PersistentCall StringifyDataOutputs(List<NoodleDataOutput> data, object targetPlr)
            {
                StringListHolder argsBuildup = FDR().FindOrCreateStore<StringListHolder>("move_execution_datas");
                evt.PersistentCallsList.AddPCall(typeof(StringListHolder), nameof(StringListHolder.Clear), argsBuildup);

                var evtSender = evt.PersistentCallsList.AddPCall(typeof(PlayerEvents), nameof(PlayerEvents.GetLocalPlayerID), FDR().FindOrCreateStore<PlayerEvents>());
                var packetHead = evt.PersistentCallsList.AddPCall(typeof(string), nameof(string.Format), typeof(string), typeof(object), typeof(object));
                packetHead.PersistentArguments[0].String = "{0}->{1}";
                packetHead.PersistentArguments[1].ToRetVal(evt.Idx(evtSender), typeof(object));
                if (targetPlr is int i)
                    packetHead.PersistentArguments[2].ToRetVal(i, typeof(object));
                else if (targetPlr is PersistentCall pcall)
                    packetHead.PersistentArguments[2].ToRetVal(evt.Idx(pcall), typeof(object));
                else if (targetPlr is NoodleDataInput @do)
                    @do.QuickCompile(evt, packetHead, 2, dataRoot);
                else if (targetPlr is PersistentArgument parg)
                    packetHead.PersistentArguments[2] = parg.FSetString(typeof(object).AssemblyQualifiedName);

                evt.PersistentCallsList.AddPCall(typeof(StringListHolder), nameof(StringListHolder.Add), argsBuildup, typeof(string))
                    .PersistentArguments[0].ToRetVal(evt.Idx(packetHead), typeof(string));

                foreach (var @do in data)
                {
                    if (@do.Type == typeof(Component))
                    {
                        var pathTo = evt.PersistentCallsList.AddPCall(typeof(ObjectPathExtensions), nameof(ObjectPathExtensions.ObjectPath), typeof(Component));
                        @do.QuickCompile(evt, pathTo, 0, dataRoot);
                        var objToString = evt.PersistentCallsList.AddPCall(typeof(UnityEngine.Object), "ToString", typeof(UnityEngine.Object));
                        @do.QuickCompile(evt, objToString, 0, dataRoot);
                        var split = evt.PersistentCallsList.AddPCall(typeof(Accessors), nameof(Accessors.Split), typeof(string), typeof(string));
                        split.PersistentArguments[0].ToRetVal(evt.Idx(objToString), typeof(string));
                        split.PersistentArguments[1].String = ".";
                        var counter = FDR().FindOrCreateStore<StringListHolder>("array_length_getter");
                        evt.PersistentCallsList.AddPCall(typeof(StringListHolder), nameof(StringListHolder.SetFromArray), counter, typeof(string[]))
                            .PersistentArguments[0].ToRetVal(evt.Idx(split), typeof(string[]));
                        var splitCount = evt.PersistentCallsList.AddPCall(typeof(StringListHolder), nameof(StringListHolder.Count), counter);
                        var lastIdx = evt.PersistentCallsList.AddPCall(typeof(Operators), nameof(Operators.Subtract), typeof(int), typeof(int));
                        lastIdx.PersistentArguments[0].ToRetVal(evt.Idx(splitCount), typeof(int));
                        lastIdx.PersistentArguments[1].Int = 1;
                        var typeNameBad = evt.PersistentCallsList.AddPCall(typeof(StringListHolder), nameof(StringListHolder.Get), counter, typeof(int));
                        typeNameBad.PersistentArguments[0].ToRetVal(evt.Idx(lastIdx), typeof(int));
                        var finalTypeName = evt.PersistentCallsList.AddPCall(typeof(Accessors), nameof(Accessors.Replace), typeof(string), typeof(string), typeof(string));
                        finalTypeName.PersistentArguments[0].ToRetVal(evt.Idx(typeNameBad), typeof(string));
                        finalTypeName.PersistentArguments[1].String = ")";
                        
                        var o = evt.PersistentCallsList.AddPCall(typeof(string), nameof(string.Format), typeof(string), typeof(object), typeof(object));
                        o.PersistentArguments[0].String = "{0}"+ gObjCompSeperator + "{1}";
                        o.PersistentArguments[1].ToRetVal(evt.Idx(pathTo), typeof(object));
                        o.PersistentArguments[2].ToRetVal(evt.Idx(finalTypeName), typeof(object));

                        // Final Output: Game/Object/Path, ZqSjY, ComponentName
                        evt.PersistentCallsList.AddPCall(typeof(StringListHolder), nameof(StringListHolder.Add), argsBuildup, typeof(string))
                            .PersistentArguments[0].ToRetVal(evt.Idx(o), typeof(string));
                        continue;
                    }
                    if (@do.Type == typeof(GameObject))
                    {
                        var pathTo = evt.PersistentCallsList.AddPCall(typeof(ObjectPathExtensions), nameof(ObjectPathExtensions.ObjectPath), typeof(GameObject));
                        @do.QuickCompile(evt, pathTo, 0, dataRoot);
                        // Final Output: Game/Object/Path
                        evt.PersistentCallsList.AddPCall(typeof(StringListHolder), nameof(StringListHolder.Add), argsBuildup, typeof(string))
                            .PersistentArguments[0].ToRetVal(evt.Idx(pathTo), typeof(string));
                        continue;
                    }
                    if (@do.Type == typeof(bool))
                    {
                        var pick = evt.PersistentCallsList.AddPCall(typeof(Operators), nameof(Operators.Ternary), typeof(bool), typeof(object), typeof(object));
                        @do.QuickCompile(evt, pick, 0, dataRoot);
                        pick.PersistentArguments[1].FSetType(PersistentArgumentType.String).FSetString("1");
                        pick.PersistentArguments[2].FSetType(PersistentArgumentType.String).FSetString("0");
                        // Final Output: 0 or 1
                        evt.PersistentCallsList.AddPCall(typeof(StringListHolder), nameof(StringListHolder.Add), argsBuildup, typeof(string))
                            .PersistentArguments[0].ToRetVal(evt.Idx(pick), typeof(string));
                        continue;
                    }
                    if 
                    (
                        @do.Type == typeof(int) 
                     || @do.Type == typeof(float) 
                     || @do.Type == typeof(Vector3) 
                     || @do.Type == typeof(Quaternion) 
                    )
                    {
                        var format = evt.PersistentCallsList.AddPCall(typeof(string), nameof(string.Format), typeof(string), typeof(object));
                        format.PersistentArguments[0].String = "{0}";
                        @do.QuickCompile(evt, format, 1, dataRoot);
                        evt.PersistentCallsList.AddPCall(typeof(StringListHolder), nameof(StringListHolder.Add), argsBuildup, typeof(string))
                            .PersistentArguments[0].ToRetVal(evt.Idx(format), typeof(string));
                        continue;
                    }
                    if (@do.Type == typeof(string))
                    {
                        var lol = evt.PersistentCallsList.AddPCall(typeof(StringListHolder), nameof(StringListHolder.Add), argsBuildup, typeof(string));
                        @do.QuickCompile(evt, lol, 0, dataRoot);
                        continue;
                    }
                    throw new NotImplementedException("Error setting up a fusion-net datatransfer: Type " + @do.Type.Type.GetFriendlyName() + " is not supported!");
                }
                var dataArr = evt.PersistentCallsList.AddPCall(typeof(StringListHolder), nameof(StringListHolder.ToArray), argsBuildup);
                var finalStringify = evt.PersistentCallsList.AddPCall(typeof(string), nameof(string.Join), typeof(string), typeof(object[]));
                finalStringify.PersistentArguments[0].String = packetSeperator;
                finalStringify.PersistentArguments[1].ToRetVal(evt.Idx(dataArr), typeof(object[]));

                evt.PersistentCallsList.AddDebugLog("Created Packed:");
                evt.PersistentCallsList.AddDebugLog(finalStringify);

                return finalStringify;
            }
            List<PersistentCall> DestringifyData(PersistentCall data, List<NoodleDataOutput> src, UltEventHolder evt)
            {
                List<PersistentCall> o = new();

                var split = evt.AddPCall(typeof(Accessors), nameof(Accessors.Split), typeof(string), typeof(string));
                split.PersistentArguments[0].ToRetVal(evt.Idx(data), typeof(string));
                split.PersistentArguments[1].String = packetSeperator;

                PersistentCall fixPath(PersistentCall path)
                {
                    var packetHead = evt.AddPCall(typeof(Accessors), nameof(Accessors.GetArrayElement), typeof(Array), typeof(int));
                    packetHead.PersistentArguments[0].ToRetVal(evt.Idx(split), typeof(Array));
                    var packetParams = evt.AddPCall(typeof(Accessors), nameof(Accessors.Split), typeof(string), typeof(string));
                    packetParams.PersistentArguments[0].ToRetVal(evt.Idx(packetHead), typeof(string));
                    packetParams.PersistentArguments[1].String = "->";

                    var senderIDStr = evt.AddPCall(typeof(Accessors), nameof(Accessors.GetArrayElement), typeof(Array), typeof(int));
                    senderIDStr.PersistentArguments[0].ToRetVal(evt.Idx(packetParams), typeof(Array));
                    var senderID = evt.AddPCall(typeof(int), nameof(int.Parse), typeof(string));
                    senderID.PersistentArguments[0].ToRetVal(evt.Idx(senderIDStr), typeof(string));

                    //var targetIDStr = evt.AddPCall(typeof(Accessors), nameof(Accessors.GetArrayElement), typeof(Array), typeof(int));
                    //targetIDStr.PersistentArguments[0].ToRetVal(evt.Idx(packetParams), typeof(Array));
                    //targetIDStr.PersistentArguments[1].Int = 1;
                    
                    // make path for if start is sender player rig
                    var pathSplit = evt.AddPCall(typeof(Accessors), nameof(Accessors.Split), typeof(string), typeof(string));
                    pathSplit.PersistentArguments[0].ToRetVal(evt.Idx(path), typeof(string));
                    pathSplit.PersistentArguments[1].String = "/";

                    var pathStart = evt.AddPCall(typeof(Accessors), nameof(Accessors.GetArrayElement), typeof(Array), typeof(int));
                    pathStart.PersistentArguments[0].ToRetVal(evt.Idx(pathSplit), typeof(Array));

                    var isSenderRoot = evt.AddPCall(typeof(object), nameof(object.Equals), typeof(object), typeof(object));
                    isSenderRoot.PersistentArguments[0].ToRetVal(evt.Idx(pathStart), typeof(object));
                    isSenderRoot.PersistentArguments[1].FSetType(PersistentArgumentType.String).FSetString("RigManager(bonelab) [0]");

                    var localifiedSenderRoot = evt.AddPCall(typeof(string), nameof(string.Format), typeof(string), typeof(object));
                    localifiedSenderRoot.PersistentArguments[0].String = "[RigManager (Networked)] (ID {0})";
                    localifiedSenderRoot.PersistentArguments[1].ToRetVal(evt.Idx(senderIDStr), typeof(object));

                    var localPlrID = evt.AddPCall(typeof(PlayerEvents), nameof(PlayerEvents.GetLocalPlayerID), FDR().FindOrCreateStore<PlayerEvents>());
                    var sentByLocalPlr = evt.AddPCall(typeof(object), nameof(object.Equals), typeof(object), typeof(object));
                    sentByLocalPlr.PersistentArguments[0].ToRetVal(evt.Idx(localPlrID), typeof(object));
                    sentByLocalPlr.PersistentArguments[1].ToRetVal(evt.Idx(senderID), typeof(object));

                    // make path for if start is my player rig
                    var myRemoteRootName = evt.AddPCall(typeof(string), nameof(string.Format), typeof(string), typeof(object));
                    myRemoteRootName.PersistentArguments[0].String = "[RigManager (Networked)] (ID {0})";
                    myRemoteRootName.PersistentArguments[1].ToRetVal(evt.Idx(localPlrID), typeof(object));

                    var isMyRemoteRoot = evt.AddPCall(typeof(object), nameof(object.Equals), typeof(object), typeof(object));
                    isMyRemoteRoot.PersistentArguments[0].ToRetVal(evt.Idx(pathStart), typeof(object));
                    isMyRemoteRoot.PersistentArguments[1].ToRetVal(evt.Idx(myRemoteRootName), typeof(object));

                    var pathIsMyOrSrcRig = evt.AddPCall(typeof(Operators), nameof(Operators.Or), typeof(bool), typeof(bool));
                    pathIsMyOrSrcRig.PersistentArguments[0].ToRetVal(evt.Idx(isSenderRoot), typeof(bool));
                    pathIsMyOrSrcRig.PersistentArguments[1].ToRetVal(evt.Idx(isMyRemoteRoot), typeof(bool));

                    // now choose the correct first path item
                    var c1 = evt.AddPCall(typeof(Operators), nameof(Operators.Ternary), typeof(bool), typeof(object), typeof(object)); // SentByLocalPlayer ? localPlayer.GetRoot() : sender.GetRoot()
                    c1.PersistentArguments[0].ToRetVal(evt.Idx(sentByLocalPlr), typeof(bool));
                    c1.PersistentArguments[1].FSetType(PersistentArgumentType.String).FSetString("RigManager(bonelab) [0]");
                    c1.PersistentArguments[2].ToRetVal(evt.Idx(localifiedSenderRoot), typeof(object));

                    var c2 = evt.AddPCall(typeof(Operators), nameof(Operators.Ternary), typeof(bool), typeof(object), typeof(object)); // TargIsMyNetRig ? localPlayer.GetRoot() : c1  // if it's not a NetRig, it's "RigManager(bonelab) [0]"
                    c2.PersistentArguments[0].ToRetVal(evt.Idx(isMyRemoteRoot), typeof(bool));
                    c2.PersistentArguments[1].FSetType(PersistentArgumentType.String).FSetString("RigManager(bonelab) [0]");
                    c2.PersistentArguments[2].ToRetVal(evt.Idx(c1), typeof(object));

                    var c3 = evt.AddPCall(typeof(Operators), nameof(Operators.Ternary), typeof(bool), typeof(object), typeof(object)); // pathIsMyOrSrcRig ? c2 : pathStart
                    c3.PersistentArguments[0].ToRetVal(evt.Idx(pathIsMyOrSrcRig), typeof(bool));
                    c3.PersistentArguments[1].ToRetVal(evt.Idx(c2), typeof(bool));
                    c3.PersistentArguments[2].ToRetVal(evt.Idx(pathStart), typeof(bool));

                    var placeLast = evt.AddPCall(typeof(Accessors), nameof(Accessors.SetArrayElement), typeof(Array), typeof(int), typeof(object));
                    placeLast.PersistentArguments[0].ToRetVal(evt.Idx(pathSplit), typeof(Array));
                    placeLast.PersistentArguments[2].ToRetVal(evt.Idx(c3), typeof(Array));

                    var fin = evt.AddPCall(typeof(string), nameof(string.Join), typeof(string), typeof(string[]));
                    fin.PersistentArguments[0].String = "/";
                    fin.PersistentArguments[1].ToRetVal(evt.Idx(pathSplit), typeof(string[]));

                    return fin;
                }

                evt.Event.PersistentCallsList.AddDebugLog("Destring Loop:");
                int i = 0;
                foreach (var @do in src)
                {
                    i++;
                    var curStr = evt.AddPCall(typeof(Accessors), nameof(Accessors.GetArrayElement), typeof(Array), typeof(int));
                    curStr.PersistentArguments[0].ToRetVal(evt.Idx(split), typeof(Array));
                    curStr.PersistentArguments[1].Int = i;
                    evt.Event.PersistentCallsList.AddDebugLog("a");
                    evt.Event.PersistentCallsList.AddDebugLog(curStr);
                    evt.Event.PersistentCallsList.AddDebugLog("b");
                    if (@do.Type == typeof(Component))
                    {
                        var split2 = evt.AddPCall(typeof(Accessors), nameof(Accessors.Split), typeof(string), typeof(string));
                        split2.PersistentArguments[0].ToRetVal(evt.Idx(curStr), typeof(string));
                        split2.PersistentArguments[1].String = gObjCompSeperator;

                        var pathStr = evt.AddPCall(typeof(Accessors), nameof(Accessors.GetArrayElement), typeof(Array), typeof(int));
                        pathStr.PersistentArguments[0].ToRetVal(evt.Idx(split2), typeof(Array));
                        pathStr.PersistentArguments[1].Int = 0;

                        var fixedPath = fixPath(pathStr);

                        var compName = evt.AddPCall(typeof(Accessors), nameof(Accessors.GetArrayElement), typeof(Array), typeof(int));
                        compName.PersistentArguments[0].ToRetVal(evt.Idx(split2), typeof(Array));
                        compName.PersistentArguments[1].Int = 1;

                        var getGobj = evt.AddPCall(typeof(GameObject), nameof(GameObject.Find), typeof(string));
                        getGobj.PersistentArguments[0].ToRetVal(evt.Idx(fixedPath), typeof(string));

                        var getComp = evt.AddPCall(typeof(Accessors), nameof(Accessors.GetComponent), typeof(UnityEngine.Object), typeof(string));
                        getComp.PersistentArguments[0].ToRetVal(evt.Idx(getGobj), typeof(UnityEngine.Object));
                        getComp.PersistentArguments[1].ToRetVal(evt.Idx(compName), typeof(string));

                        o.Add(getComp);
                    }
                    if (@do.Type == typeof(GameObject))
                    {
                        var fixedPath = fixPath(curStr);

                        var getGobj = evt.AddPCall(typeof(GameObject), nameof(GameObject.Find), typeof(string));
                        getGobj.PersistentArguments[0].ToRetVal(evt.Idx(fixedPath), typeof(string));

                        o.Add(getGobj);
                    }
                    if (@do.Type == typeof(bool))
                    {
                        var comp = evt.AddPCall(typeof(object), nameof(object.Equals), typeof(object), typeof(object));
                        comp.PersistentArguments[0].ToRetVal(evt.Idx(curStr), typeof(object));
                        comp.PersistentArguments[1].FSetType(PersistentArgumentType.String).FSetString("1");
                        o.Add(comp);
                    }
                    if (@do.Type == typeof(int))
                    {
                        var parse = evt.AddPCall(typeof(int), nameof(int.Parse), typeof(string));
                        parse.PersistentArguments[0].ToRetVal(evt.Idx(curStr), typeof(string));
                        o.Add(parse);
                    }
                    if (@do.Type == typeof(float))
                    {
                        var parse = evt.AddPCall(typeof(float), nameof(float.Parse), typeof(string));
                        parse.PersistentArguments[0].ToRetVal(evt.Idx(curStr), typeof(string));
                        o.Add(parse);
                    }
                    if (@do.Type == typeof(Vector3))
                    {
                        var clean1 = evt.AddPCall(typeof(Accessors), nameof(Accessors.Replace), typeof(string), typeof(string), typeof(string));
                        clean1.PersistentArguments[0].ToRetVal(evt.Idx(curStr), typeof(string));
                        clean1.PersistentArguments[1].String = "(";
                        var clean2 = evt.AddPCall(typeof(Accessors), nameof(Accessors.Replace), typeof(string), typeof(string), typeof(string));
                        clean2.PersistentArguments[0].ToRetVal(evt.Idx(clean1), typeof(string));
                        clean2.PersistentArguments[1].String = ")";
                        var floatsArr = evt.AddPCall(typeof(Accessors), nameof(Accessors.Split), typeof(string), typeof(string));
                        floatsArr.PersistentArguments[0].ToRetVal(evt.Idx(clean2), typeof(string));
                        floatsArr.PersistentArguments[1].String = ", ";

                        SystemObjectListHolder fl = dataRoot.FindOrCreateStore<SystemObjectListHolder>("V3_builder");
                        evt.AddPCall(typeof(SystemObjectListHolder), nameof(SystemObjectListHolder.Clear), fl);

                        {
                            var getX = evt.AddPCall(typeof(Accessors), nameof(Accessors.GetArrayElement), typeof(Array), typeof(int));
                            getX.PersistentArguments[0].ToRetVal(evt.Idx(floatsArr), typeof(Array));
                            var parseX = evt.AddPCall(typeof(float), nameof(float.Parse), typeof(string));
                            parseX.PersistentArguments[0].ToRetVal(evt.Idx(getX), typeof(string));
                            var storeFloat = evt.AddPCall(typeof(SystemObjectListHolder), nameof(SystemObjectListHolder.Add), fl, typeof(object));
                            storeFloat.PersistentArguments[0].ToRetVal(evt.Idx(parseX), typeof(float));
                        }
                        {
                            var getY = evt.AddPCall(typeof(Accessors), nameof(Accessors.GetArrayElement), typeof(Array), typeof(int));
                            getY.PersistentArguments[0].ToRetVal(evt.Idx(floatsArr), typeof(Array));
                            getY.PersistentArguments[1].Int = 1;
                            var parseY = evt.AddPCall(typeof(float), nameof(float.Parse), typeof(string));
                            parseY.PersistentArguments[0].ToRetVal(evt.Idx(getY), typeof(string));
                            var storeFloat2 = evt.AddPCall(typeof(SystemObjectListHolder), nameof(SystemObjectListHolder.Add), fl, typeof(object));
                            storeFloat2.PersistentArguments[0].ToRetVal(evt.Idx(parseY), typeof(float));
                        }
                        {
                            var getZ = evt.AddPCall(typeof(Accessors), nameof(Accessors.GetArrayElement), typeof(Array), typeof(int));
                            getZ.PersistentArguments[0].ToRetVal(evt.Idx(floatsArr), typeof(Array));
                            getZ.PersistentArguments[1].Int = 2;
                            var parseZ = evt.AddPCall(typeof(float), nameof(float.Parse), typeof(string));
                            parseZ.PersistentArguments[0].ToRetVal(evt.Idx(getZ), typeof(string));
                            var storeFloat3 = evt.AddPCall(typeof(SystemObjectListHolder), nameof(SystemObjectListHolder.Add), fl, typeof(object));
                            storeFloat3.PersistentArguments[0].ToRetVal(evt.Idx(parseZ), typeof(float));
                        }
                        var v3Type = evt.Event.PersistentCallsList.FindOrAddGetTyper<Vector3>();
                        var v3Arr = evt.AddPCall(typeof(SystemObjectListHolder), nameof(SystemObjectListHolder.ToArray), fl);
                        var makeV3 = evt.AddPCall(typeof(Reflectors), nameof(Reflectors.CreateInstance), typeof(Type), typeof(object[]));
                        makeV3.PersistentArguments[0].ToRetVal(v3Type, typeof(Type));
                        makeV3.PersistentArguments[1].ToRetVal(evt.Idx(v3Arr), typeof(object[]));

                        o.Add(makeV3);
                    }
                    if (@do.Type == typeof(Quaternion))
                    {
                        var clean1 = evt.AddPCall(typeof(Accessors), nameof(Accessors.Replace), typeof(string), typeof(string), typeof(string));
                        clean1.PersistentArguments[0].ToRetVal(evt.Idx(curStr), typeof(string));
                        clean1.PersistentArguments[1].String = "(";
                        var clean2 = evt.AddPCall(typeof(Accessors), nameof(Accessors.Replace), typeof(string), typeof(string), typeof(string));
                        clean2.PersistentArguments[0].ToRetVal(evt.Idx(clean1), typeof(string));
                        clean2.PersistentArguments[1].String = ")";
                        var floatsArr = evt.AddPCall(typeof(Accessors), nameof(Accessors.Split), typeof(string), typeof(string));
                        floatsArr.PersistentArguments[0].ToRetVal(evt.Idx(clean2), typeof(string));
                        floatsArr.PersistentArguments[1].String = ", ";

                        SystemObjectListHolder fl = dataRoot.FindOrCreateStore<SystemObjectListHolder>("Q_builder");
                        evt.AddPCall(typeof(SystemObjectListHolder), nameof(SystemObjectListHolder.Clear), fl);

                        {
                            var getX = evt.AddPCall(typeof(Accessors), nameof(Accessors.GetArrayElement), typeof(Array), typeof(int));
                            getX.PersistentArguments[0].ToRetVal(evt.Idx(floatsArr), typeof(Array));
                            var parseX = evt.AddPCall(typeof(float), nameof(float.Parse), typeof(string));
                            parseX.PersistentArguments[0].ToRetVal(evt.Idx(getX), typeof(string));
                            var storeFloat = evt.AddPCall(typeof(SystemObjectListHolder), nameof(SystemObjectListHolder.Add), fl, typeof(object));
                            storeFloat.PersistentArguments[0].ToRetVal(evt.Idx(parseX), typeof(float));
                        }
                        {
                            var getY = evt.AddPCall(typeof(Accessors), nameof(Accessors.GetArrayElement), typeof(Array), typeof(int));
                            getY.PersistentArguments[0].ToRetVal(evt.Idx(floatsArr), typeof(Array));
                            getY.PersistentArguments[1].Int = 1;
                            var parseY = evt.AddPCall(typeof(float), nameof(float.Parse), typeof(string));
                            parseY.PersistentArguments[0].ToRetVal(evt.Idx(getY), typeof(string));
                            var storeFloat2 = evt.AddPCall(typeof(SystemObjectListHolder), nameof(SystemObjectListHolder.Add), fl, typeof(object));
                            storeFloat2.PersistentArguments[0].ToRetVal(evt.Idx(parseY), typeof(float));
                        }
                        {
                            var getZ = evt.AddPCall(typeof(Accessors), nameof(Accessors.GetArrayElement), typeof(Array), typeof(int));
                            getZ.PersistentArguments[0].ToRetVal(evt.Idx(floatsArr), typeof(Array));
                            getZ.PersistentArguments[1].Int = 2;
                            var parseZ = evt.AddPCall(typeof(float), nameof(float.Parse), typeof(string));
                            parseZ.PersistentArguments[0].ToRetVal(evt.Idx(getZ), typeof(string));
                            var storeFloat3 = evt.AddPCall(typeof(SystemObjectListHolder), nameof(SystemObjectListHolder.Add), fl, typeof(object));
                            storeFloat3.PersistentArguments[0].ToRetVal(evt.Idx(parseZ), typeof(float));
                        }
                        {
                            var getW = evt.AddPCall(typeof(Accessors), nameof(Accessors.GetArrayElement), typeof(Array), typeof(int));
                            getW.PersistentArguments[0].ToRetVal(evt.Idx(floatsArr), typeof(Array));
                            getW.PersistentArguments[1].Int = 3;
                            var parseW = evt.AddPCall(typeof(float), nameof(float.Parse), typeof(string));
                            parseW.PersistentArguments[0].ToRetVal(evt.Idx(getW), typeof(string));
                            var storeFloat4 = evt.AddPCall(typeof(SystemObjectListHolder), nameof(SystemObjectListHolder.Add), fl, typeof(object));
                            storeFloat4.PersistentArguments[0].ToRetVal(evt.Idx(parseW), typeof(float));
                        }
                        var qType = evt.Event.PersistentCallsList.FindOrAddGetTyper<Quaternion>();
                        var qArr = evt.AddPCall(typeof(SystemObjectListHolder), nameof(SystemObjectListHolder.ToArray), fl);
                        var makeQ = evt.AddPCall(typeof(Reflectors), nameof(Reflectors.CreateInstance), typeof(Type), typeof(object[]));
                        makeQ.PersistentArguments[0].ToRetVal(qType, typeof(Type));
                        makeQ.PersistentArguments[1].ToRetVal(evt.Idx(qArr), typeof(object[]));

                        o.Add(makeQ);
                    }
                    if (@do.Type == typeof(string))
                        o.Add(curStr);
                }
                return o;
            }

            switch (node.Name)
            {
                case "fusion.IsInstalled":
                    {
                        var srvEvts = FDR().FindOrCreateStore<ServerEvents>();
                        evt.PersistentCallsList.AddPCall(typeof(UnityEngine.Object), "op_Implicit", typeof(UnityEngine.Object)).PersistentArguments[0].FSetObject(srvEvts);
                        node.DataOutputs[0].CompEvt = evt;
                        node.DataOutputs[0].CompCall = evt.PersistentCallsList[evt.PersistentCallsList.Count - 1];
                    }
                    node.CompileNext(evt, dataRoot);
                    break;
                case "fusion.GetBowlOwner":
                    {
                        if (node.DataOutputs[2].Targets.Count != 0)
                        {
                            var isOwner = evt.PersistentCallsList.AddPCall(typeof(OwnershipEvents), nameof(OwnershipEvents.IsOwner), FDR().FindOrCreateStore<OwnershipEvents>());
                            node.DataOutputs[2].CompCall = isOwner;
                            node.DataOutputs[2].CompEvt = evt;
                        }
                        PersistentCall ownerID = null;
                        if (node.DataOutputs[1].Targets.Count != 0 || node.DataOutputs[0].Targets.Count != 0)
                        {
                            ownerID = evt.PersistentCallsList.AddPCall(typeof(OwnershipEvents), nameof(OwnershipEvents.GetOwner), FDR().FindOrCreateStore<OwnershipEvents>());
                            node.DataOutputs[1].CompCall = ownerID;
                            node.DataOutputs[1].CompEvt = evt;
                        }
                        if (node.DataOutputs[0].Targets.Count != 0)
                        {
                            var o = AddID2Plr(ownerID);
                            node.DataOutputs[0].CompCall = o;
                            node.DataOutputs[0].CompEvt = evt;
                        }
                    }
                    node.CompileNext(evt, dataRoot);
                    break; 
                case "fusion.RequestTakeBowlOwnership":
                    {
                        var  pcall = evt.PersistentCallsList.AddPCall(typeof(OwnershipEvents), nameof(OwnershipEvents.TakeOwnership), FDR().FindOrCreateStore<OwnershipEvents>());
                    }
                    node.CompileNext(evt, dataRoot);
                    break;
                case "fusion.IsInServer":
                    {
                        var pcall = evt.PersistentCallsList.AddPCall(typeof(ServerEvents), nameof(ServerEvents.HasServer), FDR().FindOrCreateStore<ServerEvents>());
                        node.DataOutputs[0].CompCall = pcall;
                        node.DataOutputs[0].CompEvt = evt;
                    }
                    node.CompileNext(evt, dataRoot);
                    break;
                case "fusion.IsHost":
                    {
                        var pcall = evt.PersistentCallsList.AddPCall(typeof(ServerEvents), nameof(ServerEvents.IsHost), FDR().FindOrCreateStore<ServerEvents>());
                        node.DataOutputs[0].CompCall = pcall;
                        node.DataOutputs[0].CompEvt = evt;
                    }
                    node.CompileNext(evt, dataRoot);
                    break;
                case "fusion.IsLoadedOnHost":
                    {
                        var isHost = evt.PersistentCallsList.AddPCall(typeof(ServerEvents), nameof(ServerEvents.IsHost), FDR().FindOrCreateStore<ServerEvents>());

                        var yesServer = evt.PersistentCallsList.AddPCall(typeof(ServerEvents), nameof(ServerEvents.HasServer), FDR().FindOrCreateStore<ServerEvents>());
                        var noServer = evt.PersistentCallsList.AddPCall(typeof(Operators), nameof(Operators.Invert), typeof(bool));
                        noServer.PersistentArguments[0].ToRetVal(evt.Idx(yesServer), typeof(bool));

                        var noServOrIsHost = evt.PersistentCallsList.AddPCall(typeof(Operators), nameof(Operators.Or), typeof(bool), typeof(bool));
                        noServOrIsHost.PersistentArguments[0].ToRetVal(evt.Idx(isHost), typeof(bool));
                        noServOrIsHost.PersistentArguments[1].ToRetVal(evt.Idx(noServer), typeof(bool));

                        // this'll be set to true by the host lol
                        var syncBool = GetIsLoadedOnHost();

                        var hostLoadedFlag = evt.PersistentCallsList.AddPCall(typeof(RPCBool), nameof(RPCBool.GetLatestValue), syncBool);
                        var noServOrIsHostOrHostLoadFlag = evt.PersistentCallsList.AddPCall(typeof(Operators), nameof(Operators.Or), typeof(bool), typeof(bool));
                        noServOrIsHostOrHostLoadFlag.PersistentArguments[0].ToRetVal(evt.Idx(noServOrIsHost), typeof(bool));
                        noServOrIsHostOrHostLoadFlag.PersistentArguments[1].ToRetVal(evt.Idx(hostLoadedFlag), typeof(bool));

                        node.DataOutputs[0].CompCall = noServOrIsHostOrHostLoadFlag;
                        node.DataOutputs[0].CompEvt = evt;
                    }
                    node.CompileNext(evt, dataRoot);
                    break;
                case "fusion.IsLoadedOnPlayer":
                case "fusion.IsLoadedOnPlayerID":
                    {
                        object plrIDIn;
                        if (node.DataInputs[0].Type == typeof(RigManager))
                            plrIDIn = AddPlr2ID(node.DataInputs[0]);
                        else plrIDIn = node.DataInputs[0];

                        var plrIDStr = evt.PersistentCallsList.AddPCall(typeof(string), nameof(string.Format), typeof(string), typeof(object));
                        plrIDStr.PersistentArguments[0].String = "[{0}]";
                        if (plrIDIn is PersistentCall pc)
                            plrIDStr.PersistentArguments[1].ToRetVal(evt.Idx(pc), typeof(object));
                        else if (plrIDIn is NoodleDataInput di)
                            di.QuickCompile(evt, plrIDStr, 1, dataRoot);

                        RPCString lods = GetLoadees();
                        var lodees = evt.PersistentCallsList.AddPCall(typeof(RPCString), nameof(RPCString.GetLatestValue), lods);

                        var isInLoadList = evt.PersistentCallsList.AddPCall(typeof(Accessors), nameof(Accessors.Contains), typeof(string), typeof(string));
                        isInLoadList.PersistentArguments[0].ToRetVal(evt.Idx(lodees), typeof(string));
                        isInLoadList.PersistentArguments[1].ToRetVal(evt.Idx(plrIDStr), typeof(string));

                        var localPlrID = evt.PersistentCallsList.AddPCall(typeof(PlayerEvents), nameof(PlayerEvents.GetLocalPlayerID), FDR().FindOrCreateStore<PlayerEvents>());

                        var isLocalPlr = evt.PersistentCallsList.AddPCall(typeof(object), nameof(object.Equals), typeof(object), typeof(object));
                        isLocalPlr.PersistentArguments[0].ToRetVal(evt.Idx(localPlrID), typeof(object));
                        if (plrIDIn is PersistentCall pc2)
                            isLocalPlr.PersistentArguments[1].ToRetVal(evt.Idx(pc2), typeof(object));
                        else if (plrIDIn is NoodleDataInput di)
                            di.QuickCompile(evt, isLocalPlr, 1, dataRoot);

                        var isLoaded = evt.PersistentCallsList.AddPCall(typeof(Operators), nameof(Operators.Or), typeof(bool), typeof(bool));
                        isLoaded.PersistentArguments[0].ToRetVal(evt.Idx(isInLoadList), typeof(bool));
                        isLoaded.PersistentArguments[1].ToRetVal(evt.Idx(isLocalPlr), typeof(bool));

                        node.DataOutputs[0].CompCall = isLoaded;
                        node.DataOutputs[0].CompEvt = evt;
                    }
                    node.CompileNext(evt, dataRoot);
                    break;
                case "fusion.IsLoadedOnEveryone":
                    {
                        RPCString lods = GetLoadees();
                        var lodees = evt.PersistentCallsList.AddPCall(typeof(RPCString), nameof(RPCString.GetLatestValue), lods);
                        var split = evt.PersistentCallsList.AddPCall(typeof(Accessors), nameof(Accessors.Split), typeof(string), typeof(string));
                        split.PersistentArguments[0].ToRetVal(evt.Idx(lodees), typeof(string));
                        split.PersistentArguments[1].String = "[";
                        var counter = lods.transform.FindOrCreateStore<StringListHolder>("plr_counter");
                        evt.PersistentCallsList.AddPCall(typeof(StringListHolder), nameof(StringListHolder.SetFromArray), counter, typeof(string[]))
                            .PersistentArguments[0].ToRetVal(evt.Idx(split), typeof(string[]));
                        var loadedCount = evt.PersistentCallsList.AddPCall(typeof(StringListHolder), nameof(StringListHolder.Count), counter);
                        var plrCount = evt.PersistentCallsList.AddPCall(typeof(ServerEvents), nameof(ServerEvents.GetPlayerCount), FDR().FindOrCreateStore<ServerEvents>());

                        var allLoaded = evt.PersistentCallsList.AddPCall(typeof(object), nameof(object.Equals), typeof(object), typeof(object));
                        allLoaded.PersistentArguments[0].ToRetVal(evt.Idx(loadedCount), typeof(object));
                        allLoaded.PersistentArguments[1].ToRetVal(evt.Idx(plrCount), typeof(object));

                        node.DataOutputs[0].CompCall = allLoaded;
                        node.DataOutputs[0].CompEvt = evt;
                    }
                    node.CompileNext(evt, dataRoot);
                    break;
                case "fusion.MoveExecutionToEveryone":
                case "fusion.MoveExecutionToOthers":
                case "fusion.MoveExecutionToPlayerID":
                case "fusion.MoveExecutionToPlayer":
                case "fusion.MoveExecutionToHost":
                    {
                        object targPlr;
                        bool isTargetted;
                        if (isTargetted = node.Name.StartsWith("fusion.MoveExecutionToPlayer"))
                        {
                            if (node.Name.EndsWith("ID"))
                                targPlr = node.DataInputs[0];
                            else
                                targPlr = AddPlr2ID(node.DataInputs[0]);
                        } 
                        else targPlr = new PersistentArgument(typeof(int)).FSetInt(-1);
                        bool hostOnly = node.Name == "fusion.MoveExecutionToHost";
                        bool othersOnly = node.Name == "fusion.MoveExecutionToOthers";

                        var syncStr = dataRoot.StoreComp<RPCString>("move_exec_to_host");
                        syncStr.gameObject.SetActive(true);
                        var remoteNodes = node.GetDescendants();

                        List<NoodleDataOutput> localNodes = new();
                        foreach (var remoteNode in remoteNodes)
                            foreach (var di in remoteNode.DataInputs)
                                if (di.Source != null && !remoteNodes.Contains(di.Source.Node))
                                    localNodes.Add(di.Source);

                        var packet = StringifyDataOutputs(localNodes, targPlr);

                        evt.PersistentCallsList.AddPCall(typeof(RPCString), nameof(RPCString.SetValue), syncStr, typeof(string))
                            .PersistentArguments[0].ToRetVal(evt.Idx(packet), typeof(string));

                        // data sent!

                        var recievePacketEvt = syncStr.gameObject.AddComponent<UltEventHolder>();
                        syncStr.onVariableChangedHolder = recievePacketEvt;

                        PersistentCall shouldAcceptPacket;
                        var packetLoad1 = recievePacketEvt.AddPCall(typeof(RPCString), nameof(RPCString.GetLatestValue), syncStr);
                        

                        if (!(othersOnly || isTargetted)) 
                        {
                            // ensure packet != ""
                            var isNullString = recievePacketEvt.AddPCall(typeof(string), nameof(string.IsNullOrEmpty), typeof(string));
                            isNullString.PersistentArguments[0].ToRetVal(recievePacketEvt.Idx(packetLoad1), typeof(string));
                            var notNullString = recievePacketEvt.AddPCall(typeof(Operators), nameof(Operators.Invert), typeof(bool));
                            notNullString.PersistentArguments[0].ToRetVal(recievePacketEvt.Idx(isNullString), typeof(bool));

                            if (!hostOnly) // SendToAll
                                shouldAcceptPacket = notNullString;
                            else // HostOnly
                            {
                                var isHost = recievePacketEvt.AddPCall(typeof(ServerEvents), nameof(ServerEvents.IsHost), FDR().FindOrCreateStore<ServerEvents>());
                                shouldAcceptPacket = recievePacketEvt.AddPCall(typeof(Operators), nameof(Operators.And), typeof(bool), typeof(bool)); // isHost && msg != ""
                                shouldAcceptPacket.PersistentArguments[0].ToRetVal(recievePacketEvt.Idx(isHost), typeof(bool));
                                shouldAcceptPacket.PersistentArguments[1].ToRetVal(recievePacketEvt.Idx(notNullString), typeof(bool));
                            }
                        } else // others only / isTargetted
                        {
                            recievePacketEvt.Event.PersistentCallsList.AddDebugLog("loadcheck:");
                            recievePacketEvt.Event.PersistentCallsList.AddDebugLog(recievePacketEvt.Idx(packetLoad1));
                            var cutPacket = recievePacketEvt.AddPCall(typeof(Accessors), nameof(Accessors.Split), typeof(string), typeof(string));
                            cutPacket.PersistentArguments[0].ToRetVal(recievePacketEvt.Idx(packetLoad1), typeof(string));

                            recievePacketEvt.Event.PersistentCallsList.AddDebugLog(recievePacketEvt.Idx(cutPacket), true);

                            var localPlrID = recievePacketEvt.AddPCall(typeof(PlayerEvents), nameof(PlayerEvents.GetLocalPlayerID), FDR().FindOrCreateStore<PlayerEvents>());

                            var localPlrString = recievePacketEvt.AddPCall(typeof(string), nameof(string.Format), typeof(string), typeof(object));
                            localPlrString.PersistentArguments[0].String = "{0}";
                            localPlrString.PersistentArguments[1].ToRetVal(recievePacketEvt.Event.Idx(localPlrID), typeof(object));

                            if (othersOnly)
                            {
                                cutPacket.PersistentArguments[1].String = "->";
                                var getPacketSenderStr = recievePacketEvt.AddPCall(typeof(Accessors), nameof(Accessors.GetArrayElement), typeof(Array), typeof(int));
                                getPacketSenderStr.PersistentArguments[0].ToRetVal(recievePacketEvt.Idx(cutPacket), typeof(Array));

                                var isSender = recievePacketEvt.AddPCall(typeof(object), nameof(object.Equals), typeof(object), typeof(object));
                                isSender.PersistentArguments[0].ToRetVal(recievePacketEvt.Idx(getPacketSenderStr), typeof(object));
                                isSender.PersistentArguments[1].ToRetVal(recievePacketEvt.Idx(localPlrString), typeof(object));
                                var isNotSender = recievePacketEvt.AddPCall(typeof(Operators), nameof(Operators.Invert), typeof(bool));
                                isNotSender.PersistentArguments[0].ToRetVal(recievePacketEvt.Idx(isSender), typeof(bool));

                                // ensure packet != ""
                                var isNullString = recievePacketEvt.AddPCall(typeof(string), nameof(string.IsNullOrEmpty), typeof(string));
                                isNullString.PersistentArguments[0].ToRetVal(recievePacketEvt.Idx(packetLoad1), typeof(string));
                                var notNullString = recievePacketEvt.AddPCall(typeof(Operators), nameof(Operators.Invert), typeof(bool));
                                notNullString.PersistentArguments[0].ToRetVal(recievePacketEvt.Idx(isNullString), typeof(bool));

                                shouldAcceptPacket = recievePacketEvt.AddPCall(typeof(Operators), nameof(Operators.And), typeof(bool), typeof(bool));
                                shouldAcceptPacket.PersistentArguments[0].ToRetVal(recievePacketEvt.Idx(isNotSender), typeof(bool));
                                shouldAcceptPacket.PersistentArguments[1].ToRetVal(recievePacketEvt.Idx(notNullString), typeof(bool));
                            }
                            else
                            {
                                cutPacket.PersistentArguments[1].String = packetSeperator;
                                var getPacketHeadStr = recievePacketEvt.AddPCall(typeof(Accessors), nameof(Accessors.GetArrayElement), typeof(Array), typeof(int));
                                getPacketHeadStr.PersistentArguments[0].ToRetVal(recievePacketEvt.Idx(cutPacket), typeof(Array));
                                var getPacketTargetStr = recievePacketEvt.AddPCall(typeof(Regex), nameof(Regex.Replace), typeof(string), typeof(string), typeof(string));
                                getPacketTargetStr.PersistentArguments[0].ToRetVal(recievePacketEvt.Idx(getPacketHeadStr), typeof(string));
                                getPacketTargetStr.PersistentArguments[1].String = "^.*->";
                                getPacketTargetStr.PersistentArguments[2].String = string.Empty;


                                var isTarget = recievePacketEvt.AddPCall(typeof(object), nameof(object.Equals), typeof(object), typeof(object));
                                isTarget.PersistentArguments[0].ToRetVal(recievePacketEvt.Idx(localPlrString), typeof(object));
                                isTarget.PersistentArguments[1].ToRetVal(recievePacketEvt.Idx(getPacketTargetStr), typeof(object));

                                shouldAcceptPacket = isTarget;
                            }
                        }

                        var movedExecution = syncStr.AddComponent<UltEventHolder>();
                        recievePacketEvt.AddPCall(typeof(UltEventHolder), nameof(UltEventHolder.InvokeIf), movedExecution, typeof(bool))
                            .PersistentArguments[0].ToRetVal(recievePacketEvt.Idx(shouldAcceptPacket), typeof(bool));
                            

                        var packetLoad2 = movedExecution.AddPCall(typeof(RPCString), nameof(RPCString.GetLatestValue), syncStr);

                        // decode packet
                        List<PersistentCall> deserializeds = DestringifyData(packetLoad2, localNodes, movedExecution);

                        // reset strcall
                        movedExecution.AddPCall(typeof(RPCString), nameof(RPCString.SetValue), syncStr, typeof(string))
                            .PersistentArguments[0].String = string.Empty;

                        // make packet sources use the decode instead of a normal compstorage,
                        // since the src is remote
                        List<(UltEventBase, PersistentCall)> originalSrcs = new();
                        for (int i = 0; i < deserializeds.Count; i++)
                            originalSrcs.Add((localNodes[i].LatestCompEvt, localNodes[i].LatestCompCall));
                        for (int i = 0; i < deserializeds.Count; i++)
                        {
                            localNodes[i].AllCompEvts.Remove(originalSrcs[i].Item1);
                            localNodes[i].AllCompCalls.Remove(originalSrcs[i].Item2);

                            localNodes[i].CompEvt = movedExecution.Event;
                            localNodes[i].CompCall = deserializeds[i];
                        }
                        node.CompileNext(movedExecution.Event, dataRoot);
                        for (int i = 0; i < deserializeds.Count; i++)
                        {
                            localNodes[i].AllCompEvts.Remove(movedExecution.Event);
                            localNodes[i].AllCompCalls.Remove(deserializeds[i]);

                            localNodes[i].CompEvt = originalSrcs[i].Item1;
                            localNodes[i].CompCall = originalSrcs[i].Item2;
                        }
                    }
                    
                    break;
                case "fusion.GetPlayerCount":
                    {
                        var pcall = evt.PersistentCallsList.AddPCall(typeof(ServerEvents), nameof(ServerEvents.GetPlayerCount), FDR().FindOrCreateStore<ServerEvents>());
                        node.DataOutputs[0].CompCall = pcall;
                        node.DataOutputs[0].CompEvt = evt;
                    }
                    node.CompileNext(evt, dataRoot);
                    break;
                case "fusion.GetIDs":
                    {
                        var plrCount = evt.PersistentCallsList.AddPCall(typeof(ServerEvents), nameof(ServerEvents.GetPlayerCount), FDR().FindOrCreateStore<ServerEvents>());

                        IntListHolder idCounter = dataRoot.FindOrCreateStore<IntListHolder>("id_counter", true, out bool isNew);
                        var reset = evt.PersistentCallsList.AddPCall(typeof(IntListHolder), nameof(IntListHolder.Clear), idCounter);
                        int intT = evt.PersistentCallsList.FindOrAddGetTyper<int>();
                        var makeIntArr = evt.PersistentCallsList.AddPCall(typeof(Array), nameof(Array.CreateInstance), typeof(Type), typeof(int));
                        makeIntArr.PersistentArguments[0].ToRetVal(intT, typeof(Type));
                        makeIntArr.PersistentArguments[1].ToRetVal(evt.Idx(plrCount), typeof(int));
                        var lengthify = evt.PersistentCallsList.AddPCall(typeof(IntListHolder), nameof(IntListHolder.SetFromArray), idCounter, typeof(int[]));
                        lengthify.PersistentArguments[0].ToRetVal(evt.Idx(makeIntArr), typeof(int[]));

                        if (isNew)
                        {
                            idCounter.forItemEvent = new();
                            idCounter.forItemEvent.PersistentCallsList.AddPCall(typeof(IntListHolder), nameof(IntListHolder.Set), idCounter, typeof(int), typeof(int));
                            idCounter.forItemEvent.PersistentCallsList[0].PersistentArguments[0].FSetType(PersistentArgumentType.Parameter).FSetInt(1).FSetString(typeof(int).AssemblyQualifiedName);
                            idCounter.forItemEvent.PersistentCallsList[0].PersistentArguments[1].FSetType(PersistentArgumentType.Parameter).FSetInt(1).FSetString(typeof(int).AssemblyQualifiedName);
                        }
                        evt.PersistentCallsList.AddPCall(typeof(IntListHolder), nameof(IntListHolder.ForEachEvent), idCounter);

                        var o = evt.PersistentCallsList.AddPCall(typeof(IntListHolder), nameof(IntListHolder.ToArray), idCounter);

                        node.DataOutputs[0].CompCall = o;
                        node.DataOutputs[0].CompEvt = evt;
                    }
                    node.CompileNext(evt, dataRoot);
                    break;
                case "fusion.GetRigs":
                    {
                        var plrCount = evt.PersistentCallsList.AddPCall(typeof(ServerEvents), nameof(ServerEvents.GetPlayerCount), FDR().FindOrCreateStore<ServerEvents>());

                        IntListHolder idCounter = dataRoot.FindOrCreateStore<IntListHolder>("rig_counter", true, out bool isNew);
                        var reset = evt.PersistentCallsList.AddPCall(typeof(IntListHolder), nameof(IntListHolder.Clear), idCounter);
                        int intT = evt.PersistentCallsList.FindOrAddGetTyper<int>();
                        var makeIntArr = evt.PersistentCallsList.AddPCall(typeof(Array), nameof(Array.CreateInstance), typeof(Type), typeof(int));
                        makeIntArr.PersistentArguments[0].ToRetVal(intT, typeof(Type));
                        makeIntArr.PersistentArguments[1].ToRetVal(evt.Idx(plrCount), typeof(int));
                        var lengthify = evt.PersistentCallsList.AddPCall(typeof(IntListHolder), nameof(IntListHolder.SetFromArray), idCounter, typeof(int[]));
                        lengthify.PersistentArguments[0].ToRetVal(evt.Idx(makeIntArr), typeof(int[]));

                        var rigArr = dataRoot.FindOrCreateStore<ObjectListHolder>("rig_counter");
                        evt.PersistentCallsList.AddPCall(typeof(ObjectListHolder), nameof(ObjectListHolder.Clear), rigArr);

                        if (isNew)
                        {
                            idCounter.forItemEvent = new();
                            var i = idCounter.forItemEvent.PersistentCallsList.AddPCall(typeof(Operators), nameof(Operators.Add), typeof(int), typeof(int));
                            i.PersistentArguments[0].FSetType(PersistentArgumentType.Parameter).FSetInt(1).FSetString(typeof(int).AssemblyQualifiedName);
                            var rig = AddID2Plr(i, idCounter.forItemEvent, idCounter.forItemEvent.PersistentCallsList);
                            var addit = idCounter.forItemEvent.PersistentCallsList.AddPCall(typeof(ObjectListHolder), nameof(ObjectListHolder.Add), rigArr, typeof(UnityEngine.Object));
                            addit.PersistentArguments[0].ToRetVal(idCounter.forItemEvent.Idx(rig), typeof(UnityEngine.Object));
                        }

                        var collectRigs = evt.PersistentCallsList.AddPCall(typeof(IntListHolder), nameof(IntListHolder.ForEachEvent), idCounter);
                        var rigs = evt.PersistentCallsList.AddPCall(typeof(ObjectListHolder), nameof(ObjectListHolder.ToArray), rigArr);

                        node.DataOutputs[0].CompCall = rigs;
                        node.DataOutputs[0].CompEvt = evt;
                    }
                    node.CompileNext(evt, dataRoot);
                    break;
                case "fusion.GetRigPlayerID":
                    {
                        var rigGobjName = evt.PersistentCallsList.AddPCall(typeof(UnityEngine.Object), "GetName", typeof(UnityEngine.Object));
                        node.DataInputs[0].QuickCompile(evt, rigGobjName, 0, dataRoot);

                        var isLocalRig = evt.PersistentCallsList.AddPCall(typeof(object), nameof(object.Equals), typeof(object), typeof(object));
                        isLocalRig.PersistentArguments[0].ToRetVal(evt.Idx(rigGobjName), typeof(object));
                        isLocalRig.PersistentArguments[1].FSetType(PersistentArgumentType.String).FSetString("RigManager(bonelab) [0]");

                        var remoteRigIDStr = evt.PersistentCallsList.AddPCall(typeof(Regex), nameof(Regex.Replace), typeof(string), typeof(string), typeof(string));
                        remoteRigIDStr.PersistentArguments[0].ToRetVal(evt.Idx(rigGobjName), typeof(string));
                        remoteRigIDStr.PersistentArguments[1].String = "\\D";
                        remoteRigIDStr.PersistentArguments[2].String = string.Empty;

                        var remoteRigID = evt.PersistentCallsList.AddPCall(typeof(int), nameof(int.Parse), typeof(string));
                        remoteRigID.PersistentArguments[0].ToRetVal(evt.Idx(remoteRigIDStr), typeof(string));

                        var localPlrID = evt.PersistentCallsList.AddPCall(typeof(PlayerEvents), nameof(PlayerEvents.GetLocalPlayerID), FDR().FindOrCreateStore<PlayerEvents>());

                        var finalID = evt.PersistentCallsList.AddPCall(typeof(Operators), nameof(Operators.Ternary), typeof(bool), typeof(object), typeof(object));
                        finalID.PersistentArguments[0].ToRetVal(evt.Idx(isLocalRig), typeof(bool));
                        finalID.PersistentArguments[1].ToRetVal(evt.Idx(localPlrID), typeof(object));
                        finalID.PersistentArguments[2].ToRetVal(evt.Idx(remoteRigID), typeof(object));

                        node.DataOutputs[0].CompCall = finalID;
                        node.DataOutputs[0].CompEvt = evt;
                    }
                    node.CompileNext(evt, dataRoot);
                    break;
                case "fusion.GetPlayerIDRig":
                    {
                        var localPlrID = evt.PersistentCallsList.AddPCall(typeof(PlayerEvents), nameof(PlayerEvents.GetLocalPlayerID), FDR().FindOrCreateStore<PlayerEvents>());
                        var isLocalRig = evt.PersistentCallsList.AddPCall(typeof(object), nameof(object.Equals), typeof(object), typeof(object));
                        isLocalRig.PersistentArguments[0].ToRetVal(evt.Idx(localPlrID), typeof(object));
                        node.DataInputs[0].QuickCompile(evt, isLocalRig, 1, dataRoot);

                        var remoteRigPath = evt.PersistentCallsList.AddPCall(typeof(string), nameof(string.Format), typeof(string), typeof(object));
                        remoteRigPath.PersistentArguments[0].String = "[RigManager (Networked)] (ID {0})";
                        node.DataInputs[0].QuickCompile(evt, remoteRigPath, 1, dataRoot);

                        var finPath = evt.PersistentCallsList.AddPCall(typeof(Operators), nameof(Operators.Ternary), typeof(bool), typeof(object), typeof(object));
                        finPath.PersistentArguments[0].ToRetVal(evt.Idx(isLocalRig), typeof(bool));
                        finPath.PersistentArguments[1].FSetType(PersistentArgumentType.String).FSetString("RigManager(bonelab) [0]");
                        finPath.PersistentArguments[2].ToRetVal(evt.Idx(remoteRigPath), typeof(object));

                        var finGobj = evt.PersistentCallsList.AddPCall(typeof(GameObject), nameof(GameObject.Find), typeof(string));
                        finGobj.PersistentArguments[0].ToRetVal(evt.Idx(finPath), typeof(string));

                        var finRig = evt.PersistentCallsList.AddPCall(typeof(Accessors), nameof(Accessors.GetComponent), typeof(UnityEngine.Object), typeof(string));
                        finRig.PersistentArguments[0].ToRetVal(evt.Idx(finGobj), typeof(UnityEngine.Object));
                        finRig.PersistentArguments[1].String = "RigManager";

                        node.DataOutputs[0].CompCall = finRig;
                        node.DataOutputs[0].CompEvt = evt;
                    }
                    node.CompileNext(evt, dataRoot);
                    break;
                case "fusion.GetPlayerIDUsername":
                case "fusion.GetPlayerUsername":
                    {
                        object idSrc;
                        if (name == "fusion.GetPlayerUsername")
                            idSrc = AddPlr2ID(node.DataInputs[0]);
                        else idSrc = node.DataInputs[0];

                        var pcall = evt.PersistentCallsList.AddPCall(typeof(PlayerEvents), nameof(PlayerEvents.GetPlayerUsername), FDR().FindOrCreateStore<PlayerEvents>(), typeof(int));
                        if (idSrc is PersistentCall p)
                            pcall.PersistentArguments[0].ToRetVal(evt.Idx(p), typeof(int));
                        else if (idSrc is NoodleDataInput di)
                            di.QuickCompile(evt, pcall, 0, dataRoot);

                        node.DataOutputs[0].CompCall = pcall;
                        node.DataOutputs[0].CompEvt = evt;
                    }
                    node.CompileNext(evt, dataRoot);
                    break;
                case "fusion.GetServerName":
                    {
                        var pcall = evt.PersistentCallsList.AddPCall(typeof(ServerEvents), nameof(ServerEvents.GetServerName), FDR().FindOrCreateStore<ServerEvents>());
                        node.DataOutputs[0].CompCall = pcall;
                        node.DataOutputs[0].CompEvt = evt;
                    }
                    node.CompileNext(evt, dataRoot);
                    break;
                default:
                    break;
            }
        }
    }
}
#endif