#if UNITY_EDITOR
using NoodledEvents;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Experimental.GraphView;
using UnityEngine;
using UnityEngine.UIElements;

public class UltNoodleSearchWindow : EditorWindow
{
    public static bool IsSearchOpen => _activeWindow != null;
    private static UltNoodleSearchWindow _activeWindow;

    public bool IsFocused => focusedWindow == this;

    private VisualElement _searchMenu;
    private TextField _searchBar;
    private Label _searchText;
    private ScrollView _searchedTypes;

    private Button _settingsButton;
    private VisualElement _settingsMenu;

    private int _curSearchProcess = 0;
    private Vector2 _pendingScreenPos;

    private List<CookBook.NodeDef> FilteredNodeDefs = new();
    private Dictionary<Type, bool> BookFilters = new();

    public static void ForceClose()
    {
        _activeWindow?.Close();
        _activeWindow = null;

        if (UltNoodleEditor.Editor == null || UltNoodleEditor.Editor.TreeView == null) return;
        UltNoodleEditor.Editor.TreeView.PendingEdgeOriginPort = null; // either we made a connection or cancelled, clear this
    }

    public static UltNoodleSearchWindow Open(UltNoodleTreeView graphView, Vector2 screenPos)
    {
        return InternalOpen(graphView, screenPos, null);
    }

    public static UltNoodleSearchWindow Open(UltNoodleTreeView graphView, Vector2 screenPos, Edge edge)
    {
        if (edge.output != null)
        {
            if (edge.output.userData is not NoodleDataOutput dataOut) return Open(graphView, screenPos); // fallback to generic search
            return InternalOpen(graphView, screenPos, dataOut.Type);
        } else
        {
            if (edge.input.userData is not NoodleDataInput dataIn) return Open(graphView, screenPos); // fallback to generic search
            return InternalOpen(graphView, screenPos, dataIn.Type, false);
        }
    }

    private static UltNoodleSearchWindow InternalOpen(UltNoodleTreeView graphView, Vector2 screenPos, Type filterType, bool filterDir = true)
    {
        _activeWindow?.Close();
        _activeWindow = null;

        var window = CreateInstance<UltNoodleSearchWindow>();
        _activeWindow = window;
        window._pendingScreenPos = screenPos;
        window.position = new Rect(-10000, -10000, 1, 1); // hide until uxml loads and we can size properly
        if (filterType != null)
            window.SetSearchFilter(filterDir, filterType);
        else
            window.FilteredNodeDefs = UltNoodleEditor.AllNodeDefs;
        window.ShowPopup();
        return window;
    }

    public void CreateGUI()
    {
        VisualElement root = rootVisualElement;

        VisualTreeAsset visualTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>($"{UltNoodleEditor.EditorFolder}/Styles/UltNoodleSearchWindow.uxml");
        visualTree.CloneTree(root);

        StyleSheet styleSheet = AssetDatabase.LoadAssetAtPath<StyleSheet>($"{UltNoodleEditor.EditorFolder}/Styles/UltNoodleSearchWindow.uss");
        root.styleSheets.Add(styleSheet);

        _searchMenu = root.Q<VisualElement>("SearchMenu");
        _searchBar = _searchMenu.Q<TextField>("SearchBar");
        _searchText = _searchMenu.Q<Label>("SearchText");
        _searchedTypes = _searchMenu.Q<ScrollView>("SearchedTypes");

        _settingsButton = _searchMenu.Q<Button>("SettingsButton");
        _settingsMenu = _searchMenu.Q<VisualElement>("SettingsMenu");

        // handle setting to mouse position after size is known
        Action fixPosition = null;
        int waitCounter = 0;
        fixPosition = () =>
        {
            float w = _searchMenu.resolvedStyle.width;
            float h = _searchMenu.resolvedStyle.height;

            // root.schedule.Execute often runs too early - wait one more time.
            if (float.NaN.Equals(w) || float.NaN.Equals(h))
            {
                waitCounter++;
                if (waitCounter > 10) throw new Exception("[NoodledEvents] Search Menu failed to figure out a good Position and Size!");
                root.schedule.Execute(fixPosition);
                return;
            }

            if (w > 0 && h > 0)
            {
                minSize = maxSize = new Vector2(w, h);
                position = new Rect(_pendingScreenPos, new Vector2(w, h));
            }
        };
        root.schedule.Execute(fixPosition);

        // search bar callbacks
        _searchBar.RegisterValueChangedCallback((txt) =>
        {
            if (EditorPrefs.GetBool("SearchPerChar", true))
                SearchTypes(10);
        });
        _searchBar.RegisterCallback<KeyDownEvent>((evt) =>
        {
            if (evt.keyCode == KeyCode.Return)
            {
                SearchTypes(100);
            } else if (evt.keyCode == KeyCode.Escape)
            {
                this.OnLostFocus();
            }
        }, TrickleDown.TrickleDown);

        _searchMenu.RegisterCallback<KeyDownEvent>((evt) =>
        {
            if (evt.keyCode == KeyCode.DownArrow)
            {
                if (_searchBar.panel.focusController.focusedElement == _searchBar && _searchedTypes.childCount > 1)
                {
                    _searchedTypes[0].Focus();
                    _searchedTypes.ScrollTo(_searchedTypes[0]);
                } else if (_searchBar.panel.focusController.focusedElement is Button b && b.parent == _searchedTypes)
                {
                    int btIdx = _searchedTypes.IndexOf(b);
                    if ((btIdx + 1) < _searchedTypes.childCount && _searchedTypes[btIdx + 1] is Button)
                    {
                        _searchedTypes[btIdx + 1].Focus();
                        _searchedTypes.ScrollTo(_searchedTypes[btIdx + 1]);
                    }
                }
            } else if (evt.keyCode == KeyCode.UpArrow)
            {
                if (_searchBar.panel.focusController.focusedElement is Button b && b.parent == _searchedTypes)
                {
                    int btIdx = _searchedTypes.IndexOf(b);
                    if (btIdx > 0)
                    {
                        _searchedTypes[btIdx - 1].Focus();
                        _searchedTypes.ScrollTo(_searchedTypes[btIdx - 1]);
                    }
                    else _searchBar.Focus(); 
                }
            }
        }, TrickleDown.TrickleDown);

        // settings button
        _settingsButton.clicked += () =>
        {
            _settingsMenu.visible = !_settingsMenu.visible;
        };

        // settings
        Toggle spcToggle = new Toggle("Search Per Character");
        spcToggle.value = EditorPrefs.GetBool("SearchPerChar", true);
        spcToggle.RegisterValueChangedCallback((evt) =>
        {
            EditorPrefs.SetBool("SearchPerChar", evt.newValue);
        });
        _settingsMenu.Add(spcToggle);

        foreach (var cbType in UltNoodleEditor.AllBooks.Select(b => b.GetType()).Distinct())
        {
            var cbToggle = new Toggle(cbType.Name.Replace("CookBook", ""));
            cbToggle.value = EditorPrefs.GetBool($"Search{cbType.Name}", true);
            BookFilters[cbType] = cbToggle.value;
            cbToggle.RegisterValueChangedCallback((evt) =>
            {
                EditorPrefs.SetBool($"Search{cbType.Name}", evt.newValue);
                BookFilters[cbType] = evt.newValue;
                SearchTypes(100);
            });
            _settingsMenu.Add(cbToggle);
        }

        _searchBar.Focus();
        SearchTypes(25);
    }

    public void OnLostFocus()
    {
        // attempt to force clear any hints that may be visible
        GUIUtility.hotControl = 0;
        GUIUtility.keyboardControl = 0;

        focusedWindow?.rootVisualElement.Blur();

        ForceClose();
    }

    private void SetSearchFilter(bool pinIn, Type t)
    {


        


        // lets cache the searchables

        // reset FilteredNodeDefs
        if (FilteredNodeDefs == UltNoodleEditor.AllNodeDefs)
            FilteredNodeDefs = new();
        else
            FilteredNodeDefs.Clear();

        foreach (var node in UltNoodleEditor.AllNodeDefs)
        {
            try
            {
                var pinz = pinIn ? node.Inputs : node.Outputs;
                foreach (var pin in pinz)
                    if (pin.Type == t)
                    {
                        FilteredNodeDefs.Add(node);
                        break;
                    }
            }
            catch (TypeLoadException) { /* ignore evil types */ }
        }

        
        if (pinIn)
            FilteredNodeDefs.Sort((a, b) =>
            {
                bool aIsInstance = a.CookBook == ObjectMethodCookBook.Instance && a.Inputs[1].Type == t;
                bool bIsInstance = b.CookBook == ObjectMethodCookBook.Instance && b.Inputs[1].Type == t;
                if (aIsInstance && bIsInstance) return 0;
                if (aIsInstance) return -1;
                if (bIsInstance) return 1;

                // non-instance, sort least Transform usage to most (the far end of most is stupid)
                var aTs = a.Inputs;
                var bTs = b.Inputs;
                int aPinC = 0;
                foreach (var aPin in aTs)
                    if (aPin.Type == t) aPinC++;
                int bPinC = 0;
                foreach (var bPin in bTs)
                    if (bPin.Type == t) bPinC++;

                if (aPinC < bPinC) return -1;
                if (aPinC == bPinC) return 0;
                return 1;
            });
    }

    private void SearchTypes(int findNum)
    {
        EditorApplication.CallbackFunction newSearch = null;
        _curSearchProcess++;
        int thisSearchNum = _curSearchProcess;
        int dispNum = findNum;
        _searchedTypes.Clear();
        string targetSearch = _searchBar.value;
        string[] splitResults = null;
        int j = 0;
        bool firstRun = true;
        if (!targetSearch.StartsWith(".") && targetSearch.Contains("."))
        {
            splitResults = targetSearch.Split('.');
            targetSearch = splitResults[0] + ".";
        }

        // To be replaced with some better comparison algorithm.
        bool CompareString(string stringOne, string stringTwo)
        {
            return stringOne.Contains(stringTwo, StringComparison.CurrentCultureIgnoreCase);
        }

        void EndSearch()
        {
            _searchText.style.display = DisplayStyle.None;
            EditorApplication.update -= newSearch;
        }

        newSearch = () =>
        {
            if (_curSearchProcess != thisSearchNum)
            {
                EndSearch();
                return;
            }
            if (firstRun)
            {
                firstRun = false;
                _searchText.style.display = DisplayStyle.Flex;
            }

            bool skipType = FilteredNodeDefs != UltNoodleEditor.AllNodeDefs;

            // Collect first x that match
            int i = 0;
            int n = 0;
            for (; j < FilteredNodeDefs.Count; j++)
            {
                CookBook.NodeDef nd = FilteredNodeDefs[j];
                if (nd == null) { n++; continue; }

                i++;
                _searchText.text = "(" + Mathf.RoundToInt(Mathf.Clamp(j * 100 / (float)FilteredNodeDefs.Count, 0, 100)) + "%)";

                if (i > 1000)
                    break; // next loop pls

                if (dispNum <= 0)
                { 
                    //_searchedTypes.Add(GetIncompleteListDisplay());
                    EndSearch();
                    return;
                }

                bool a = BookFilters.ContainsKey(nd.CookBook.GetType());
                bool b = !BookFilters[nd.CookBook.GetType()];
                if (a && b) continue; 

                if (!skipType)
                {
                    // Primary filter, either strict startswith or loose compare
                    if (nd.Name.StartsWith(targetSearch, StringComparison.CurrentCultureIgnoreCase))
                    {
                        // Secondary filter, second part compare check
                        if ((splitResults != null) && !CompareString(nd.Name, splitResults[1]))
                            continue;

                        dispNum--;
                        if (nd.SearchItem != null) // Why did this start occuring?
                            _searchedTypes.Add(nd.SearchItem);
                    }
                }
                else
                {
                    // Secondary filter, second part compare check
                    if (!CompareString(nd.Name, targetSearch))
                        continue;
                     
                    dispNum--;
                    _searchedTypes.Add(nd.SearchItem);
                }
            }
            if (n != 0) Debug.Log("hit " + n + " null nodedefs");

            if (j >= FilteredNodeDefs.Count - 1)
            {
                EndSearch();
            }
        };
        EditorApplication.update += newSearch;
        newSearch.Invoke();
    }
    
    private VisualElement GetIncompleteListDisplay()
    {
        var o = new Label() {
            text = "Press Enter for a Full Search! (...)"
        };

        o.style.alignContent = Align.Center;
        o.style.alignSelf = Align.Center;
        o.style.unityTextAlign = TextAnchor.MiddleCenter;

        return o;
    }
}
#endif
