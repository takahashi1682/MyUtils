#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace MyUtils
{
    /// <summary>
    /// シーンの一覧。押すと開く。左の☆を押すとブックマークになり、フィルターに関係なく、いつも一番上に並ぶ。
    /// ブックマークはシーンの GUID で保存するので、シーンの名前や場所を変えても残る(プロジェクトごと・自分だけの設定)
    /// </summary>
    public class SceneOpenWindow : EditorWindow
    {
        [MenuItem("Window/MyUtils/Scene Open Window")]
        public static void OpenWindow() => GetWindow<SceneOpenWindow>("Scene Open Window");

        private const string SaveKEYFilter = "MyUtils.SceneOpenWindow.FilterText";

        private const string SaveKeyBookmarks = "MyUtils.SceneOpenWindow.Bookmarks";
        private const float BookmarkButtonWidth = 24f;
        private static readonly Color BookmarkColor = new(1f, 0.8f, 0.2f);

        private string[] _allScenePaths; 
        private List<string> _bookmarkGuids = new(); // ブックマークした順
        private List<string> _bookmarkPaths = new(); // 表示用(消えたシーンは含まない)
        private List<string> _filteredScenePaths = new(); // 高速化：表示用のリストをキャッシュ
        private string _filterText = "Assets/"; 
        private GUIStyle _buttonStyle;
        private Vector2 _scrollPosition;
        private GUIContent _sceneIcon;

        private void OnEnable()
        {
            _filterText = EditorPrefs.GetString(SaveKEYFilter, "Assets/");
            _sceneIcon = EditorGUIUtility.IconContent("SceneAsset Icon");
            LoadBookmarks();
            RefreshSceneList();
        }

        private void OnGUI()
        {
            EnsureStyles();

            EditorGUILayout.LabelField("Filter by path:", EditorStyles.boldLabel);
            
            EditorGUI.BeginChangeCheck();
            _filterText = EditorGUILayout.TextField(_filterText);
            if (EditorGUI.EndChangeCheck())
            {
                EditorPrefs.SetString(SaveKEYFilter, _filterText);
                UpdateFilteredList(); // 文字が変わった時だけリストを計算
            }

            EditorGUILayout.Space();
            if (GUILayout.Button("Refresh")) RefreshSceneList();
            EditorGUILayout.Space();

            _scrollPosition = EditorGUILayout.BeginScrollView(_scrollPosition);

            // 高速化：計算済みのリストを表示するだけ
            string toggledPath = null; // 並べている途中でリストが変わらないように、あとで切り替える
            foreach (string scenePath in _bookmarkPaths)
                if (DrawScene(scenePath, true)) toggledPath = scenePath;

            if (_bookmarkPaths.Count > 0) EditorGUILayout.Space();

            foreach (string scenePath in _filteredScenePaths)
                if (DrawScene(scenePath, false)) toggledPath = scenePath;

            EditorGUILayout.EndScrollView();

            if (toggledPath != null) ToggleBookmark(toggledPath);
        }

        // シーン1つの行(☆と開くボタン)。☆が押されたら true
        private bool DrawScene(string scenePath, bool isBookmarked)
        {
            using var row = new EditorGUILayout.HorizontalScope();

            var defaultColor = GUI.contentColor;
            if (isBookmarked) GUI.contentColor = BookmarkColor;
            var star = new GUIContent(isBookmarked ? "★" : "☆", isBookmarked ? "ブックマークを外す" : "ブックマークして、一番上に表示する");
            bool isToggled = GUILayout.Button(star, EditorStyles.miniButton, GUILayout.Width(BookmarkButtonWidth), GUILayout.Height(_buttonStyle.fixedHeight));
            GUI.contentColor = defaultColor;

            string label = System.IO.Path.GetFileNameWithoutExtension(scenePath);
            // 長い名前でも☆が画面の外に出ないように、開くボタンは縮められるようにする
            if (GUILayout.Button(new GUIContent(label, _sceneIcon.image, scenePath), _buttonStyle, GUILayout.MinWidth(0f))
                && EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                EditorSceneManager.OpenScene(scenePath);
            }

            return isToggled;
        }

        private void LoadBookmarks()
        {
            string saved = EditorUserSettings.GetConfigValue(SaveKeyBookmarks);
            _bookmarkGuids = string.IsNullOrEmpty(saved) ? new List<string>() : saved.Split(',').ToList();
        }

        private void ToggleBookmark(string scenePath)
        {
            string guid = AssetDatabase.AssetPathToGUID(scenePath);
            if (!_bookmarkGuids.Remove(guid)) _bookmarkGuids.Add(guid);

            EditorUserSettings.SetConfigValue(SaveKeyBookmarks, string.Join(",", _bookmarkGuids));
            UpdateFilteredList();
            Repaint();
        }

        // スタイルとアイコンは使い回すが、Playモードの切り替えやテーマ変更などで
        // エディタのスキンのテクスチャが作り直されると背景画像が無効になるため、そのときは作り直す
        private void EnsureStyles()
        {
            if (_buttonStyle == null || _buttonStyle.normal.background == null)
            {
                _buttonStyle = new GUIStyle(EditorStyles.miniButton)
                {
                    fixedHeight = 20f,
                    alignment = TextAnchor.MiddleLeft,
                    imagePosition = ImagePosition.ImageLeft
                };
            }

            if (_sceneIcon == null || _sceneIcon.image == null)
            {
                _sceneIcon = EditorGUIUtility.IconContent("SceneAsset Icon");
            }
        }

        private void RefreshSceneList()
        {
            string[] guids = AssetDatabase.FindAssets("t:Scene");
            _allScenePaths = guids.Select(AssetDatabase.GUIDToAssetPath).ToArray();
            UpdateFilteredList(); // 全リスト更新時にもフィルターをかける
            Repaint();
        }

        // 高速化の要：フィルタリングを別メソッドに分離
        private void UpdateFilteredList()
        {
            if (_allScenePaths == null) return;

            _bookmarkPaths = _bookmarkGuids.Select(AssetDatabase.GUIDToAssetPath).Where(_allScenePaths.Contains).ToList();

            // ブックマークしたものは上に出しているので、下の一覧には出さない
            string lowerFilter = (_filterText ?? "").ToLower();
            _filteredScenePaths = _allScenePaths
                .Where(path => path.ToLower().Contains(lowerFilter))
                .Except(_bookmarkPaths)
                .ToList();
        }
    }
}
#endif