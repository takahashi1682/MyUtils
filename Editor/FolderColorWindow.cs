#if UNITY_EDITOR
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace MyUtils
{
    /// <summary>
    /// Projectウィンドウでフォルダを右クリックして、FolderPainterの色を設定する小さなウィンドウ。
    /// 色は選んだフォルダだけに付く。変えるとすぐ表示に出し、ウィンドウを閉じたときに保存する。
    /// </summary>
    public class FolderColorWindow : EditorWindow
    {
        private const string MenuPath = "Assets/MyUtils/Set Folder Color...";

        private static readonly Color[] Presets =
        {
            new(1.0f, 0.35f, 0.35f), new(1.0f, 0.65f, 0.2f), new(0.9f, 0.9f, 0f), new(0.4f, 1.0f, 0.4f),
            new(0.2f, 0.85f, 0.85f), new(0.2f, 0.5f, 1.0f), new(0.8f, 0.4f, 1.0f), new(1.0f, 0.5f, 0.8f),
        };

        [SerializeField] private string[] _guids; // 選んだフォルダ
        [SerializeField] private Color _color;
        [SerializeField] private bool _isChanged; // 色を変えたか(変えていないときは保存しない)
        [SerializeField] private bool _isCleared; // 色を消したか

        [MenuItem(MenuPath, true)]
        private static bool ValidateOpen() => GetSelectedFolders().Length > 0;

        [MenuItem(MenuPath, false, 2000)]
        private static void Open()
        {
            var window = CreateInstance<FolderColorWindow>();
            window.titleContent = new GUIContent("Folder Color");
            window._guids = GetSelectedFolders();

            // 設定済みならその色から、未設定なら既定の色から始める
            window._color = FolderPainter.GetColor(window._guids[0]) ?? Presets[5];

            window.minSize = window.maxSize = new Vector2(300, 150);
            window.ShowUtility();
        }

        // 選択中のフォルダ。.meta に書けない Packages の中と、Assets そのものは除く
        private static string[] GetSelectedFolders()
        {
            return Selection.assetGUIDs
                .Where(guid =>
                {
                    var path = AssetDatabase.GUIDToAssetPath(guid);
                    return path.StartsWith("Assets/") && AssetDatabase.IsValidFolder(path);
                })
                .ToArray();
        }

        private void OnDestroy()
        {
            if (_guids == null || !_isChanged) return;
            foreach (var guid in _guids) FolderPainter.Save(guid, _isCleared ? null : _color);
        }

        private void OnGUI()
        {
            if (_guids == null || _guids.Length == 0)
            {
                Close();
                return;
            }

            EditorGUILayout.LabelField(string.Join(", ", _guids.Select(guid => Path.GetFileName(AssetDatabase.GUIDToAssetPath(guid)))), EditorStyles.boldLabel);
            EditorGUILayout.Space(2);

            EditorGUI.BeginChangeCheck();
            var color = EditorGUILayout.ColorField(new GUIContent("Color"), _color, true, false, false);
            if (EditorGUI.EndChangeCheck()) SetColor(color);

            EditorGUILayout.Space(4);
            using (new EditorGUILayout.HorizontalScope())
            {
                foreach (var preset in Presets)
                {
                    var rect = GUILayoutUtility.GetRect(28, 22, GUILayout.ExpandWidth(false));
                    EditorGUI.DrawRect(rect, preset);
                    if (GUI.Button(rect, GUIContent.none, GUIStyle.none)) SetColor(preset);
                }
            }

            EditorGUILayout.Space(8);
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Clear"))
                {
                    _isChanged = _isCleared = true;
                    foreach (var guid in _guids) FolderPainter.SetColor(guid, null);
                    Close();
                }

                if (GUILayout.Button("Close")) Close();
            }
        }

        private void SetColor(Color color)
        {
            _color = color;
            _isChanged = true;
            _isCleared = false;
            foreach (var guid in _guids) FolderPainter.SetColor(guid, color);
        }
    }
}
#endif
