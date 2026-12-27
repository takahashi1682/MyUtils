#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace MyUtils
{
    /// <summary>
    /// Projectウィンドウのフォルダに色を付ける。色は選んだフォルダだけに付き、同じ名前のほかのフォルダには付かない。
    /// 色はフォルダの .meta(userData)に保存するので、設定ファイルはいらない。フォルダの名前や場所を変えても残り、gitで共有できる。
    /// 色は、フォルダを右クリック > MyUtils > Set Folder Color... で変える(FolderColorWindow)。
    /// </summary>
    [InitializeOnLoad]
    public static class FolderPainter
    {
        private const string UserDataPrefix = "FolderColor:"; // .meta には「FolderColor:#RRGGBB」の形で保存する
        private const float BackgroundAlpha = 0.15f; // 背景の濃さ。文字が読めるように薄くする
        private const float LineWidth = 3; // 左端の線の太さ

        // 描画のたびに .meta を調べないように、GUID ごとに色を覚えておく(null は色なし)
        private static readonly Dictionary<string, Color?> Colors = new();

        static FolderPainter()
        {
            EditorApplication.projectWindowItemOnGUI += OnGUI;
            EditorApplication.projectChanged += Colors.Clear; // git などで .meta が変わったときに読み直す
        }

        /// <summary>フォルダの色(なければ null)</summary>
        public static Color? GetColor(string guid)
        {
            if (!Colors.TryGetValue(guid, out var color)) Colors[guid] = color = Load(guid);
            return color;
        }

        /// <summary>表示だけを変える(null で色なし)。残すときは Save を呼ぶ</summary>
        public static void SetColor(string guid, Color? color)
        {
            Colors[guid] = color;
            EditorApplication.RepaintProjectWindow();
        }

        /// <summary>色を、フォルダの .meta に保存する(null で色なし)</summary>
        public static void Save(string guid, Color? color)
        {
            var importer = AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(guid));
            if (importer == null) return;

            var userData = color.HasValue ? UserDataPrefix + "#" + ColorUtility.ToHtmlStringRGB(color.Value) : "";
            if (importer.userData == userData) return;

            // ほかのツールが userData を使っているときは、消さないように何もしない
            if (importer.userData != "" && !importer.userData.StartsWith(UserDataPrefix))
            {
                Debug.LogWarning($"{importer.assetPath} の userData は別の用途で使われているので、フォルダの色を保存できません");
                return;
            }

            importer.userData = userData;
            importer.SaveAndReimport();
        }

        private static Color? Load(string guid)
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            if (!AssetDatabase.IsValidFolder(path)) return null;

            var userData = AssetImporter.GetAtPath(path)?.userData;
            if (string.IsNullOrEmpty(userData) || !userData.StartsWith(UserDataPrefix)) return null;
            return ColorUtility.TryParseHtmlString(userData[UserDataPrefix.Length..], out var color) ? color : null;
        }

        private static void OnGUI(string guid, Rect rect)
        {
            if (string.IsNullOrEmpty(guid) || GetColor(guid) is not { } color) return;

            // 背景を薄く塗り、左端にはっきりした線を引く
            EditorGUI.DrawRect(rect, new Color(color.r, color.g, color.b, BackgroundAlpha));
            EditorGUI.DrawRect(new Rect(rect.x, rect.y, LineWidth, rect.height), color);
        }
    }
}
#endif
