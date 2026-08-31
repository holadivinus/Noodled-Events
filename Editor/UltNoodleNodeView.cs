#if UNITY_EDITOR
using NoodledEvents;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UltEvents;
using UnityEditor;
using UnityEditor.Experimental.GraphView;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

public class UltNoodleNodeView : Node
{
    public SerializedNode Node { get; }
    public Action<UltNoodleNodeView> OnNodeSelected;

    public IEnumerable<Port> FlowInputs => _flowInputs.Values;
    protected readonly Dictionary<string, Port> _flowInputs = new();
    public IEnumerable<Port> FlowOutputs => _flowOutputs.Values;
    protected readonly Dictionary<string, Port> _flowOutputs = new();
    public IEnumerable<Port> DataInputs => _dataInputs.Values;
    protected readonly Dictionary<string, Port> _dataInputs = new();
    public IEnumerable<Port> DataOutputs => _dataOutputs.Values;
    protected readonly Dictionary<string, Port> _dataOutputs = new();

    private Dictionary<Type, List<NoodleDataInput>> _varManVarOptions = new();

    public UltNoodleNodeView(SerializedNode node)
    {
        this.Node = node;
        this.title = node.Name;
        this.viewDataKey = node.ID;


        if (node.NoadType == SerializedNode.NodeType.Redirect)
            return; // let the subclass handle it

        style.left = node.Position.x;
        style.top = node.Position.y;

        if (node.NoadType == SerializedNode.NodeType.BowlInOut)
        {
            this.capabilities &= ~Capabilities.Deletable; // cannot delete the primary node
            this.capabilities &= ~Capabilities.Copiable;  // cannot copy the primary node
        }

        Validate();

        CreateFlowPorts();
        CreateDataPorts();

        RegisterCallback<MouseDownEvent>(OnMouseDown);

        titleButtonContainer.ElementAt(0).RemoveFromHierarchy(); // don't allow collapsing nodes, it doesn't work well with our UI
        titleButtonContainer.AddToClassList("ult-node-button-container");

        // TODO: this entire node-swapping system is very janky
        AddTitleButton("d_Assembly Icon", () =>
        {
            Dictionary<string, CookBook.NodeDef> entries = new();
            foreach (CookBook cb in UltNoodleEditor.AllBooks)
            {
                var alternatives = cb.GetAlternatives(Node);
                if (alternatives == null || alternatives.Count == 0) continue;
                foreach (var entry in alternatives)
                {
                    if (entries.ContainsKey(entry.Key)) continue;
                    entries[entry.Key] = entry.Value;
                }
            }

            var menu = new GenericMenu();
            foreach (var option in entries.Keys)
            {
                menu.AddItem(new GUIContent(option), false, () =>
                {
                    var nodeDef = entries[option];
                    var newNode = UltNoodleEditor.Editor.CurrentBowl.AddNode(nodeDef.Name, nodeDef.CookBook).MatchDef(nodeDef);
                    newNode.BookTag = nodeDef.BookTag != string.Empty ? nodeDef.BookTag : nodeDef.Name;
                    newNode.Position = Node.Position;
                    Node.Bowl.NodeDatas.Remove(Node);
                    UltNoodleEditor.Editor.CurrentBowl.Validate();
                    nodeDef.CookBook.SwapConnections(Node, newNode);
                    UltNoodleEditor.Editor.TreeView.PopulateView(UltNoodleEditor.Editor.CurrentBowl);
                });
            }
            menu.ShowAsContext();
        });

        AddTitleButton("winbtn_win_close", () =>
        {
            UltNoodleEditor.Editor.TreeView.DeleteElements(new[] { this });
        });

        node.CurrentUI = this;
        node.Book?.VerifyNodeUI(node.CurrentUI);
    }

    private void OnMouseDown(MouseDownEvent evt)
    {
        // workaround for OnGraphViewChanged calling drags many times during a move
        if (evt.button == 0)
            Undo.RegisterCompleteObjectUndo(Node.Bowl, "Move Node");
    }

    private void CreateFlowPorts()
    {
        foreach (var fi in Node.FlowInputs)
        {
            var port = InstantiatePort(Orientation.Horizontal, Direction.Input, Port.Capacity.Multi, null);
            port.portName = string.IsNullOrEmpty(fi.Name) ? "Flow In" : fi.Name;
            port.userData = fi;
            port.portColor = Color.white;

            var listener = new UltNoodleEdgeConnectorListener(UltNoodleEditor.Editor.TreeView);
            var connector = new EdgeConnector<Edge>(listener);
            port.AddManipulator(connector);

            _flowInputs[fi.ID] = port;
            inputContainer.Add(port);
        }

        foreach (var fo in Node.FlowOutputs)
        {
            var port = InstantiatePort(Orientation.Horizontal, Direction.Output, Port.Capacity.Single, null);
            port.portName = string.IsNullOrEmpty(fo.Name) ? "Flow Out" : fo.Name;
            port.userData = fo;
            port.portColor = Color.white;

            var listener = new UltNoodleEdgeConnectorListener(UltNoodleEditor.Editor.TreeView);
            var connector = new EdgeConnector<Edge>(listener);
            port.AddManipulator(connector);

            _flowOutputs[fo.ID] = port;
            outputContainer.Add(port);
        }
    }

    private static Dictionary<Type, Color> s_typeColorOverrides = new Dictionary<Type, Color>()
    {
        { typeof(bool), new Color(.25f, .25f, .25f) },
        { typeof(string), Color.red },
        //{ typeof(object), new Color(81.0f/255f, 156.0f/255f, 214.0f/255f)},
        { typeof(UnityEngine.Object), new Color(78.0f/255f, 201.0f/255f, 176.0f/255f)},
        { typeof(float), new Color(134.0f/255,198.0f/255, 1f) },
        { typeof(int), Color.green },
        { typeof(GameObject), new Color(1, 1, 195.0f/255f)},
        { typeof(Transform), new Color(0, 29.1f/255,1)*2 },
        {typeof(Type), new Color(108.0f/255, 59.0f/255, 170.0f/255) },
        {typeof(IEnumerable), Color.yellow },
        {typeof(IEnumerator), (Color.yellow/2 + Color.red /2) },
        {typeof(Color), Color.magenta },
    };
    public static bool TryGetColor(Type t, out Color o)
    {
        o = Color.magenta;
        if (s_typeColorOverrides.TryGetValue(t, out var color))
        {
            o = color;
            return true;
        }
        if (t.IsByRef)
        {
            if (TryGetColor(t.GetElementType(), out color))
            {
                o = color * .5f;
                return true;
            }
        }
        if (t.IsValueType)
        {
            o = new Color(134.0f / 255, 198.0f / 255, 145.0f / 255);
            return true;
        }
        if (typeof(Collider).IsAssignableFrom(t))
        {
            o = new Color(98 / 255f, 1, 0); return true;
        }
        if (typeof(SLZ.Marrow.Grip).IsAssignableFrom(t))
        {
            o = new Color(1, 145 / 255f, 0); return true;
        }
        if (typeof(Component).IsAssignableFrom(t))
        {
            o = Color.yellow; return true;
        }
        if (typeof(UnityEngine.Object).IsAssignableFrom(t))
        {
            o = s_typeColorOverrides[typeof(UnityEngine.Object)] * .8f; return true;
        }
        if (t.IsArray)
        {
            if (TryGetColor(t.GetElementType(), out color))
            {
                o = color * 1.5f;
                return true;
            }
        }
        if (typeof(IEnumerable).IsAssignableFrom(t) && t.GenericTypeArguments.Length == 1)
        {
            if (TryGetColor(t.GenericTypeArguments[0], out color))
            {
                o = color * 1.5f;
                return true;
            }
        }
        if (typeof(Delegate).IsAssignableFrom(t))
        {
            o = new Color(108.0f / 255, 59.0f / 255, 170.0f / 255) * .9f; return true;
        }

        return false;
    }

    private void CreateDataPorts()
    {
        foreach (var di in Node.DataInputs)
        {
            // Unity has issues displaying special Types, so we'll use System.Object and color manually.
            var port = InstantiatePort(
                Orientation.Horizontal,
                Direction.Input,
                Port.Capacity.Single,
                typeof(object));
            
            port.portName = string.IsNullOrEmpty(di.Name) ? di.Type?.Type.Name ?? "In" : di.Name;
            port.userData = di;
            port.tooltip = di.Type?.Type?.GetFriendlyName() ?? "Unknown";
            _dataInputs[di.ID] = port;

            if (di.Type?.Type != null && TryGetColor(di.Type.Type, out Color col))
                port.elementTypeColor = port.portColor = col;

            var container = new VisualElement();
            container.style.flexDirection = FlexDirection.Row;
            container.Add(port);

            var listener = new UltNoodleEdgeConnectorListener(UltNoodleEditor.Editor.TreeView);
            var connector = new EdgeConnector<Edge>(listener);
            port.AddManipulator(connector);

            VisualElement varManDropdown = CreateVarManDropdown(di);

            VisualElement field = CreateFieldForType(di);
            if (field != null && (varManDropdown == null || string.IsNullOrWhiteSpace(di.EditorConstName)))
            {
                field.name = "ConstantField";
                if (port.connected)
                    field.style.display = DisplayStyle.None;
                container.Add(field);
            }

            if (varManDropdown != null)
            {
                varManDropdown.name = "VarManDropdown";
                if (port.connected)
                    varManDropdown.style.display = DisplayStyle.None;
                container.Add(varManDropdown);
            }

            inputContainer.Add(container);
        }

        foreach (var dout in Node.DataOutputs)
        {
            // Unity has issues displaying special Types, so we'll use System.Object and color manually.
            var port = InstantiatePort(
                    Orientation.Horizontal,
                    Direction.Output,
                    Port.Capacity.Multi,
                    typeof(object));

            port.portName = string.IsNullOrEmpty(dout.Name) ? dout.Type?.Type.Name ?? "Out" : dout.Name;
            port.userData = dout;
            port.tooltip = dout.Type?.Type?.GetFriendlyName() ?? "Unknown";

            if (dout.Type?.Type != null && TryGetColor(dout.Type.Type, out Color col))
                port.elementTypeColor = port.portColor = col;

            var listener = new UltNoodleEdgeConnectorListener(UltNoodleEditor.Editor.TreeView);
            var connector = new EdgeConnector<Edge>(listener);
            port.AddManipulator(connector);

            _dataOutputs[dout.ID] = port;
            outputContainer.Add(port);
        }
    }

    public void Validate(bool tryRebuildInputs = false)
    {
        if (UltNoodleEditor.Editor == null || UltNoodleEditor.Editor.CurrentBowl == null)
            return;

        _varManVarOptions.Clear();
        var bowl = UltNoodleEditor.Editor.CurrentBowl;
        foreach (var type in Node.DataInputs.Select(i => i.Type.Type).Distinct())
        {
            var applicables = bowl.VarManVars.Where(var => var.Type.Type.IsAssignableFrom(type)).ToList();
            applicables.Insert(0, new NoodleDataInput() { Name = "none" });
            _varManVarOptions[type] = applicables;
        }

        // TODO: rebuilding inputs is a bit janky, should be smarter about what changed or just entirely refactor how constants/varman inputs work
        if (tryRebuildInputs)
        {
            foreach (var input in Node.DataInputs)
            {
                RebuildConstantField(input);
            }
        }
    }

    private void AddTitleButton(string iconName, Action onClick)
    {
        if (Node.NoadType == SerializedNode.NodeType.BowlInOut)
            return;

        var button = new VisualElement();
        button.AddToClassList("ult-node-button");

        var icon = new Image()
        {
            image = EditorGUIUtility.IconContent(iconName).image as Texture2D,
            scaleMode = ScaleMode.ScaleToFit
        };
        icon.AddToClassList("ult-node-button-icon");
        button.Add(icon);

        button.RegisterCallback<MouseEnterEvent>(e => icon.AddToClassList("ult-node-button-icon-hover"));
        button.RegisterCallback<MouseLeaveEvent>(e => icon.RemoveFromClassList("ult-node-button-icon-hover"));
        button.AddManipulator(new Clickable(onClick));

        titleButtonContainer.Add(button);
    }

    private VisualElement CreateVarManDropdown(NoodleDataInput input)
    {
        if (!_varManVarOptions.TryGetValue(input.Type.Type, out var options))
            return null;
        if (options.Count <= 1) return null;

        var dropdown = new DropdownField();
        dropdown.choices = options.Select(v => v.Name).ToList();

        dropdown.RegisterValueChangedCallback(evt =>
        {
            string prev = input.EditorConstName;
            string now = evt.newValue == "none" ? "" : evt.newValue;
            if (evt.newValue == "none")
            {
                input.EditorConstName = "";
            }
            else
            {
                var selected = options.FirstOrDefault(v => v.Name == evt.newValue);
                if (selected == null) return;

                input.EditorConstName = evt.newValue;
                input.ValDefs = selected.ValDefs;
                input.DefaultObject = selected.DefaultObject;
                input.DefaultStringValue = selected.DefaultStringValue;
            }

            // only rebuild if we changed from const to varman or vice versa
            if ((prev == "" && now != "") || (prev != "" && now == ""))
                RebuildConstantField(input);
        });
        dropdown.value = string.IsNullOrEmpty(input.EditorConstName) ? "" : input.EditorConstName;
        dropdown.style.justifyContent = Justify.FlexEnd;
        dropdown.style.flexShrink = 1;
        dropdown.style.flexGrow = 0;
        dropdown.style.minWidth = 0;
        if (string.IsNullOrEmpty(input.EditorConstName))
            dropdown.style.width = 18; // shrink to only show dropdown arrow

        return dropdown;
    }

    private VisualElement CreateFieldForType(NoodleDataInput input)
    {
        Type type = input.Type?.Type ?? typeof(object);
        PersistentArgumentType fauxType = input.ConstInput;
        VisualElement field = null;

        if (type == typeof(float) || fauxType == PersistentArgumentType.Float)
        {
            var floatField = new FloatField();
            floatField.value = input.DefaultFloatValue;
            floatField.RegisterValueChangedCallback(evt => input.DefaultFloatValue = evt.newValue);
            field = floatField;
        }
        else if (type == typeof(int) || fauxType == PersistentArgumentType.Int)
        {
            var intField = new IntegerField();
            intField.value = input.DefaultIntValue;
            intField.RegisterValueChangedCallback(evt => input.DefaultIntValue = evt.newValue);
            field = intField;
        }
        else if (type == typeof(bool) || fauxType == PersistentArgumentType.Bool)
        {
            var toggle = new Toggle();
            toggle.value = input.DefaultBoolValue;
            toggle.RegisterValueChangedCallback(evt => input.DefaultBoolValue = evt.newValue);
            field = toggle;
        }
        else if (type == typeof(string) || fauxType == PersistentArgumentType.String)
        {
            var textField = new TextField();
            textField.value = input.DefaultStringValue ?? "";
            bool shouldTypeSwap = Node.Name == "Accessors.GetComponent";
            textField.RegisterValueChangedCallback(evt =>
            {
                input.DefaultStringValue = evt.newValue;
                if (shouldTypeSwap)
                {
                    if (false)
                    foreach ((string name, Type t) cT in UltNoodleEditor.ComponentTypes)
                    {
                        if (string.Compare(input.DefaultStringValue, cT.Item1, true) == 0)
                        {
                            input.DefaultStringValue = cT.name; // in case of miscapitalization
                            textField.SetValueWithoutNotify(cT.name);
                            Node.DataOutputs[0].ChangeType(cT.t, cT.name);   
                        }
                    }
                }
            });
            field = textField;
        }
        else if (type == typeof(Vector2) || fauxType == PersistentArgumentType.Vector2)
        {
            var vectorField = new Vector2Field();
            vectorField.value = input.DefaultVector2Value;
            vectorField.style.minWidth = 100; // numbers act a bit weirdly in small widths
            vectorField.RegisterValueChangedCallback(evt => input.DefaultVector2Value = evt.newValue);
            field = vectorField;
        }
        else if (type == typeof(Vector3) || fauxType == PersistentArgumentType.Vector3)
        {
            var vectorField = new Vector3Field();
            vectorField.value = input.DefaultVector3Value;
            vectorField.style.minWidth = 140; // numbers act a bit weirdly in small widths
            vectorField.RegisterValueChangedCallback(evt => input.DefaultVector3Value = evt.newValue);
            field = vectorField;
        }
        else if (type == typeof(Vector4) || fauxType == PersistentArgumentType.Vector4)
        {
            var vectorField = new Vector4Field();
            vectorField.style.minWidth = 187; // numbers act a bit weirdly in small widths
            vectorField.value = input.DefaultVector4Value;
            vectorField.RegisterValueChangedCallback(evt => input.DefaultVector4Value = evt.newValue);
            field = vectorField;
        }
        else if (type == typeof(Quaternion) || fauxType == PersistentArgumentType.Quaternion)
        {
            var vectorField = new Vector4Field();
            vectorField.value = input.DefaultQuaternionValue is Quaternion q ? new Vector4(q.x, q.y, q.z, q.w) : Vector4.zero;
            vectorField.RegisterValueChangedCallback(evt =>
            {
                var v = evt.newValue;
                input.DefaultQuaternionValue = new Quaternion(v.x, v.y, v.z, v.w);
            });
            field = vectorField;
        }
        else if (type == typeof(Color) || type == typeof(Color32) || fauxType == PersistentArgumentType.Color || fauxType == PersistentArgumentType.Color32)
        {
            var colorField = new ColorField();
            colorField.value = input.DefaultColorValue;
            colorField.RegisterValueChangedCallback(evt => input.DefaultColorValue = evt.newValue);
            field = colorField;
        }
        else if (type.IsEnum) // enums are not supported by faux types, at least by SerializedNode
        {
            var enumField = new EnumField();
            enumField.Init((Enum)Enum.ToObject(type, input.DefaultIntValue));
            enumField.RegisterValueChangedCallback(evt => input.DefaultIntValue = Convert.ToInt32(evt.newValue));
            field = enumField;
        }
        else if (typeof(UnityEngine.Object).IsAssignableFrom(type) || fauxType == PersistentArgumentType.Object)
        {
            var objField = new ObjectField();
            objField.objectType = type;
            objField.value = input.DefaultObject;
            objField.RegisterValueChangedCallback(evt => input.DefaultObject = evt.newValue);
            field = objField;
        }
        else if (type == typeof(Type))
        {
            // TODO: this entire UI is a bit clunky, it should probably get an actual search window
            var textField = new TextField();
            textField.value = input.DefaultStringValue ?? "";
            field = textField;

            bool dead = false;
            void OnChanged()
            {
                if (dead) return;
                Type choice = Type.GetType(input.DefaultStringValue, false, true);
                if (choice == null) return;
                
                if (Node.Book is ObjectMethodCookBook || Node.Book is StaticMethodCookBook)
                {
                    SerializedMethod m = JsonUtility.FromJson<SerializedMethod>(Node.BookTag);
                    if (!m.Method.ContainsGenericParameters) // normal node ?
                    {
                        return;
                    }

                    var choices = Node.DataInputs.Select(din => Type.GetType(din.DefaultStringValue ?? "", false, true)).ToArray();
                    if (choices.Any(t => t == null)) return;

                    Type declaringType;
                    int typeGens = m.DeclaringType.Type.GetGenericArguments().Length;
                    if (typeGens != 0)
                        declaringType = m.DeclaringType.Type.MakeGenericType(Node.DataInputs.Take(typeGens).Select(din => Type.GetType(din.DefaultStringValue, false, true)).ToArray());
                    else declaringType = m.DeclaringType;


                    SerializedType[] newParamz = (SerializedType[])m.Parameters.Clone(); // we need a Type[] of the targ methods params, but generics prank us
                    Type[] typeBaseGens = null;
                    for (int i = 0; i < newParamz.Length; i++)
                    {
                        newParamz[i] = newParamz[i].Clone();
                        if (newParamz[i].IsGeneric)
                        {
                            typeBaseGens ??= m.DeclaringType.Type.GetGenericArguments();
                            for (int j = 0; j < typeBaseGens.Length; j++)
                                if (newParamz[i].Equals(typeBaseGens[j]))
                                    newParamz[i] = choices[j];
                        }
                    }

                    if (m.BaseGenericParameters.Length != 0)
                        for (int i = 0; i < newParamz.Length; i++)
                            if (newParamz[i].IsGeneric)
                                for (int j = 0; j < m.BaseGenericParameters.Length; j++)
                                    if (m.BaseGenericParameters[j].Equals(newParamz[i]))
                                    {
                                        newParamz[i] = choices[j + (typeBaseGens?.Length ?? 0)];
                                        break;
                                    }
                    // now we must get the final method podsgjjopdjfdsj
                    MethodBase finalMeth = null;
                    if (!m.Method.IsConstructor)
                        foreach (var fm in declaringType.GetMethods((BindingFlags)60))
                        {
                            if (fm.Name != m.Method.Name) continue;
                            if (fm.GetParameters().Length != m.Parameters.Length)
                                continue;

                            MethodInfo cur = fm;
                            if (!m.BaseGenericParameters.IsEmpty())
                            {
                                if (fm.GetGenericArguments().Length != m.BaseGenericParameters.Length) continue;
                                int i = 0;
                                if (!fm.GetGenericArguments().All(arg => m.BaseGenericParameters[i++].Equals(arg))) continue;
                                cur = fm.MakeGenericMethod(choices.Skip(typeGens).ToArray());
                            }

                            int j = 0;
                            if (!cur.GetParameters().All(p => p.ParameterType == newParamz[j++].Type)) continue;
                            finalMeth = cur;
                            break;
                        }
                    else
                    {
                        foreach (var c in declaringType.GetConstructors((BindingFlags)52))
                        {
                            if (c.GetParameters().Length != m.Parameters.Length)
                                continue;

                            int j = 0;
                            if (!c.GetParameters().All(p => p.ParameterType == newParamz[j++].Type)) continue;
                            finalMeth = c;
                            break;
                        }
                    }
                    if (finalMeth == null) return;

                    SerializedNode replacement = UltNoodleEditor.Editor.CurrentBowl.AddNode(finalMeth.DeclaringType.GetFriendlyName() + "." + finalMeth.Name, Node.Book);
                    replacement.Position = Node.Position;
                    replacement.AddFlowIn("Exec");
                    replacement.AddFlowOut("Done");
                    if (finalMeth.GetRetType() != typeof(void))
                        replacement.AddDataOut(finalMeth.GetRetType().Name, finalMeth.GetRetType());
                    if (finalMeth.NeedsInstance())
                        replacement.AddDataIn(finalMeth.DeclaringType.GetFriendlyName(), finalMeth.DeclaringType);
                    foreach (var p in finalMeth.GetParameters())
                        replacement.AddDataIn(p.Name, p.ParameterType);
                    replacement.BookTag = JsonUtility.ToJson(new SerializedMethod(finalMeth));


                    UltNoodleEditor.Editor.TreeView.DeleteElements(new[] { this });
                    dead = true;
                    var newNode = new UltNoodleNodeView(replacement);
                    newNode.OnNodeSelected = UltNoodleEditor.Editor.TreeView.OnNodeSelected;
                    UltNoodleEditor.Editor.TreeView.AddElement(newNode);
                }
                else if (Node.Book is ObjectFieldCookBook)
                {
                    SerializedField fiel = JsonUtility.FromJson<SerializedField>(Node.BookTag);
                    if (!fiel.Field.DeclaringType.ContainsGenericParameters) return;

                    var choices = Node.DataInputs.Select(din => Type.GetType(din.DefaultStringValue ?? "", false, true)).ToArray();
                    if (choices.Any(t => t == null)) return;

                    Type trueType = fiel.Field.DeclaringType.MakeGenericType(choices.ToArray());
                    FieldInfo trueField = trueType.GetField(fiel.Field.Name, (BindingFlags)60);

                    bool @static = fiel.Field.IsStatic;
                    bool setter = Node.Name.Contains("setf_");

                    SerializedNode newNod = UltNoodleEditor.Editor.CurrentBowl.AddNode((setter ? "Set " : "Get ") + trueField.DeclaringType.GetFriendlyName() + "." + trueField.Name, Node.Book);
                    newNod.BookTag = JsonUtility.ToJson(new SerializedField() { Field = trueField });
                    newNod.Position = Node.Position;
                    newNod.AddFlowIn((setter ? 's' : 'g') + "et");
                    newNod.AddFlowOut((setter ? 's' : 'g') + "ot");
                    if (!@static)
                        newNod.AddDataIn(trueField.DeclaringType.GetFriendlyName(), trueField.DeclaringType);
                    if (setter)
                        newNod.AddDataIn(trueField.FieldType.GetFriendlyName(), trueField.FieldType);
                    else newNod.AddDataOut(trueField.FieldType.GetFriendlyName(), trueField.FieldType);

                    UltNoodleEditor.Editor.TreeView.DeleteElements(new[] { this });
                    dead = true;
                    var newNode = new UltNoodleNodeView(newNod);
                    newNode.OnNodeSelected = UltNoodleEditor.Editor.TreeView.OnNodeSelected;
                    UltNoodleEditor.Editor.TreeView.AddElement(newNode);
                }
            }

            void TryUpdateType()
            {
                textField.value = textField.value.Trim();
                if (TypeTranslator.SimpleNames2Types.TryGetValue(textField.value.ToLower(), out Type v))
                {
                    textField.value = string.Join(',', v.AssemblyQualifiedName.Split(',').Take(2));
                    input.DefaultStringValue = textField.value; OnChanged();
                    return;
                }
                foreach (Type t in UltNoodleEditor.SearchableTypes)
                {
                    if (string.Compare(t.Name, textField.value, StringComparison.CurrentCultureIgnoreCase) == 0)
                    {
                        textField.value = string.Join(',', t.AssemblyQualifiedName.Split(',').Take(2));
                        input.DefaultStringValue = textField.value; OnChanged();
                        return;
                    }
                }

                // string doesn't match any type name, might be raw gettype input
                input.DefaultStringValue = textField.value;
                OnChanged();
            }

            textField.RegisterCallback<KeyDownEvent>(e =>
            {
                if (e.keyCode == KeyCode.Return)
                    TryUpdateType();
                input.DefaultStringValue = textField.value;
            });
            textField.RegisterCallback<FocusOutEvent>(e =>
            {
                TryUpdateType();
                input.DefaultStringValue = textField.value;
            });
        }

        if (field != null)
            field.style.flexGrow = 1;

        return field;
    }

    public IEnumerable<Port> GetAllPorts()
    {
        foreach (var port in _flowInputs.Values) yield return port;
        foreach (var port in _flowOutputs.Values) yield return port;
        foreach (var port in _dataInputs.Values) yield return port;
        foreach (var port in _dataOutputs.Values) yield return port;
    }

    public Port GetPortByName(string name, Direction dir)
    {
        var search = dir == Direction.Input ? _flowInputs.Values.Concat(_dataInputs.Values) : _flowOutputs.Values.Concat(_dataOutputs.Values);
        return search.FirstOrDefault(p => p.portName == name);
    }

    public void RebuildConstantField(NoodleDataInput input)
    {
        if (Node.NoadType == SerializedNode.NodeType.Redirect)
            return; // redirect nodes don't do constants

        if (!_dataInputs.TryGetValue(input.ID, out var port))
            return;

        var container = port.parent;
        if (container == null)
            return;

        var oldField = container.Q<VisualElement>("ConstantField");
        if (oldField != null)
        {
            container.Remove(oldField);
        }

        var oldDropdown = container.Q<VisualElement>("VarManDropdown");
        if (oldDropdown != null)
        {
            container.Remove(oldDropdown);
        }

        var newDropdown = CreateVarManDropdown(input);

        var newField = CreateFieldForType(input);
        if (newField != null && (newDropdown == null || string.IsNullOrWhiteSpace(input.EditorConstName)))
        {
            newField.name = "ConstantField";
            if (port.connected)
                newField.style.display = DisplayStyle.None;
            container.Add(newField);
        }

        if (newDropdown != null)
        {
            newDropdown.name = "VarManDropdown";
            if (port.connected)
                newDropdown.style.display = DisplayStyle.None;
            container.Add(newDropdown);
        }

        RefreshExpandedState();
        RefreshPorts();
    }

    public Port GetPortForFlowInput(NoodleFlowInput input) =>
        _flowInputs.TryGetValue(input.ID, out var port) ? port : null;

    public Port GetPortForFlowOutput(NoodleFlowOutput output) =>
        _flowOutputs.TryGetValue(output.ID, out var port) ? port : null;

    public Port GetPortForDataInput(NoodleDataInput input) =>
        _dataInputs.TryGetValue(input.ID, out var port) ? port : null;

    public Port GetPortForDataOutput(NoodleDataOutput output) =>
        _dataOutputs.TryGetValue(output.ID, out var port) ? port : null;

    public override void SetPosition(Rect newPos)
    {
        base.SetPosition(newPos);
        Node.Position = newPos.position;
    }

    public override void OnSelected()
    {
        base.OnSelected();
        OnNodeSelected?.Invoke(this);
    }
}
#endif