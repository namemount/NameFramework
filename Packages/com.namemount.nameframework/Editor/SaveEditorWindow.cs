using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NameFramework.Save;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.Compilation;
using UnityEngine;

namespace NameFramework.Editor
{
    internal sealed class SaveEditorWindow : EditorWindow
    {
        private SaveDocument _document;
        private string _error;
        private string _selected;
        private string _json;
        private Vector2 _scroll;
        private readonly HashSet<string> _collapsed = new HashSet<string>();

        private static bool Locked => EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isPlaying;

        [MenuItem("NameFramework/存档编辑器")]
        private static void Open() => GetWindow<SaveEditorWindow>("存档编辑器");

        private void OnEnable()
        {
            minSize = new Vector2(420, 260);
            saveChangesMessage = "存档有未保存的修改，是否保存？";
            EditorApplication.playModeStateChanged += OnPlayMode;
            if (!Locked) Reload();
        }

        private void OnDisable() => EditorApplication.playModeStateChanged -= OnPlayMode;

        private void OnPlayMode(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.ExitingEditMode) ClearDraft();
            if (state == PlayModeStateChange.EnteredEditMode) Reload();
            Repaint();
        }

        private void ClearDraft()
        {
            _document = null;
            _json = null;
            _error = null;
            hasUnsavedChanges = false;
            _collapsed.Clear();
        }

        private void Reload()
        {
            if (Locked) return;
            ClearDraft();
            Run(() =>
            {
                // 排除仅编辑器可见的类型，尤其是测试程序集中的同名测试数据。
                HashSet<string> player = CompilationPipeline.GetAssemblies(AssembliesType.Player)
                    .Select(assembly => assembly.name).ToHashSet();
                IEnumerable<Type> types = TypeCache.GetTypesDerivedFrom<SaveData>()
                    .Where(type => player.Contains(type.Assembly.GetName().Name));
                _document = new SaveDocument(SaveManager.DefaultPath, types);
                SelectFirst();
            });
        }

        private void SelectFirst()
        {
            if (_selected == null || !_document.Root.ContainsKey(_selected))
                _selected = _document.Root.Properties().FirstOrDefault()?.Name;
            _scroll = Vector2.zero;
        }

        private void Run(Action action)
        {
            if (Locked) return;
            _error = null;
            try { action(); }
            catch (Exception exception) { _error = exception.GetBaseException().Message; }
        }

        private void ApplyJson()
        {
            if (_json == null) return;
            _document.Root[_selected] = SaveFile.ParseObject(_json);
            _json = null;
        }

        public override void SaveChanges()
        {
            if (Locked || _document == null || !_document.Exists) return;
            Run(() =>
            {
                ApplyJson();
                _document.Write(_document.Root, false);
                base.SaveChanges();
                ShowNotification(new GUIContent("存档已保存"));
            });
        }

        private void OnGUI()
        {
            if (Locked)
            {
                EditorGUILayout.HelpBox("运行期间禁止编辑存档。停止运行后将重新读取文件。", MessageType.Info);
                return;
            }

            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                if (GUILayout.Button(hasUnsavedChanges ? "放弃修改并刷新" : "刷新", EditorStyles.toolbarButton))
                {
                    if (!hasUnsavedChanges || EditorUtility.DisplayDialog("刷新存档", "放弃未保存的修改？", "放弃", "取消"))
                    {
                        GUI.FocusControl(null);
                        Reload();
                        GUIUtility.ExitGUI();
                    }
                }
                GUILayout.FlexibleSpace();
                if (GUILayout.Button("打开存档目录", EditorStyles.toolbarButton))
                    Run(() =>
                    {
                        string directory = Path.GetDirectoryName(SaveManager.DefaultPath);
                        Directory.CreateDirectory(directory);
                        EditorUtility.RevealInFinder(_document?.Exists == true ? SaveManager.DefaultPath : directory);
                    });
            }
            EditorGUILayout.SelectableLabel(SaveManager.DefaultPath, EditorStyles.miniLabel, GUILayout.Height(18));
            if (_error != null) EditorGUILayout.HelpBox(_error, MessageType.Error);
            if (_document == null) return;

            string[] missing = _document.Missing.ToArray();
            if (!_document.Exists)
            {
                EditorGUILayout.HelpBox("尚无存档。新建时将写入以下类型的默认值。", MessageType.Info);
                EditorGUILayout.LabelField(string.Join("、", missing), EditorStyles.wordWrappedLabel);
                if (GUILayout.Button("新建存档"))
                    Run(() =>
                    {
                        _document.Write(_document.WithDefaults(), true);
                        SelectFirst();
                    });
                return;
            }

            if (missing.Length > 0 && GUILayout.Button("补充默认数据 · " + string.Join("、", missing)))
                Run(() =>
                {
                    JObject next = SaveFile.ParseRoot(_document.WithDefaults().ToString());
                    foreach (string key in missing) _document.Root.Add(key, next[key]);
                    hasUnsavedChanges = true;
                    SelectFirst();
                });

            if (_selected != null) DrawNode();
            else EditorGUILayout.HelpBox("当前存档为空。", MessageType.Info);

            if (hasUnsavedChanges)
                EditorGUILayout.HelpBox("进入运行模式会放弃未保存的修改，请先保存。", MessageType.Warning);
            using (new EditorGUI.DisabledScope(!hasUnsavedChanges))
                if (GUILayout.Button("保存存档", GUILayout.Height(28))) SaveChanges();
        }

        private void DrawNode()
        {
            string[] keys = _document.Root.Properties().Select(property => property.Name).ToArray();
            using (new EditorGUILayout.HorizontalScope())
            {
                using (new EditorGUI.DisabledScope(_json != null))
                {
                    int index = EditorGUILayout.Popup(Array.IndexOf(keys, _selected), keys);
                    if (keys[index] != _selected)
                    {
                        GUI.FocusControl(null);
                        _selected = keys[index];
                        _scroll = Vector2.zero;
                    }
                }
                if (GUILayout.Button(_json == null ? "编辑 JSON" : "返回表单", GUILayout.Width(92)))
                {
                    GUI.FocusControl(null);
                    if (_json == null) _json = _document.Root[_selected].ToString();
                    else Run(ApplyJson);
                    GUIUtility.ExitGUI();
                }
            }
            _scroll = EditorGUILayout.BeginScrollView(_scroll);
            EditorGUI.BeginChangeCheck();
            if (_json != null)
                _json = EditorGUILayout.TextArea(_json, GUILayout.ExpandHeight(true));
            else
                DrawChildren(_document.Root[_selected]);
            if (EditorGUI.EndChangeCheck()) hasUnsavedChanges = true;
            EditorGUILayout.EndScrollView();
        }

        private void DrawChildren(JToken parent)
        {
            int index = 0;
            for (JToken child = parent.First; child != null; child = child.Next, index++)
            {
                JProperty property = child as JProperty;
                JToken token = property?.Value ?? child;
                string label = property?.Name ?? $"[{index}]";
                if (token is JContainer)
                {
                    bool changed = GUI.changed;
                    bool open = EditorGUILayout.Foldout(!_collapsed.Contains(token.Path), label, true);
                    GUI.changed = changed;
                    if (!open) { _collapsed.Add(token.Path); continue; }
                    _collapsed.Remove(token.Path);
                    using (new EditorGUI.IndentLevelScope()) DrawChildren(token);
                    continue;
                }

                JValue value = (JValue)token;
                EditorGUI.BeginChangeCheck();
                object result = value.Value;
                switch (value.Type)
                {
                    case JTokenType.Boolean: result = EditorGUILayout.Toggle(label, (bool)value); break;
                    case JTokenType.Integer when value.Value is long:
                        result = EditorGUILayout.LongField(label, (long)value); break;
                    case JTokenType.Float: result = EditorGUILayout.DoubleField(label, (double)value); break;
                    case JTokenType.String: result = EditorGUILayout.TextField(label, (string)value); break;
                    default: EditorGUILayout.LabelField(label, value.ToString(Formatting.None) + "（用 JSON 编辑）"); break;
                }
                if (EditorGUI.EndChangeCheck()) value.Value = result;
            }
        }
    }
}
