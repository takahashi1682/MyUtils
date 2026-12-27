#if UNITY_EDITOR
using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace MyUtils
{
    /// <summary>
    /// Debug ウィンドウ(DebugFlagWindow)の「Play Mode 設定」。
    /// Project Settings > Editor > Enter Play Mode Settings の「When entering Play Mode」を、プルダウンで切り替える。
    /// </summary>
    public static class PlayModeReloadSection
    {
        private const EnterPlayModeOptions ReloadMask =
            EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;

        private static readonly (string Label, string Description, EnterPlayModeOptions Options)[] Modes =
        {
            ("Reload Domain and Scene", "static とシーンを毎回リセットする(安全だが遅い)", EnterPlayModeOptions.None),
            ("Reload Scene only", "static の値が、前の再生から残る", EnterPlayModeOptions.DisableDomainReload),
            ("Reload Domain only", "シーンの状態が、前の再生から残ることがある", EnterPlayModeOptions.DisableSceneReload),
            ("Do not reload Domain or Scene", "static とシーンの状態が、前の再生から残ることがある(最速)", ReloadMask),
        };

        private static readonly string[] Labels = Modes.Select(mode => mode.Label).ToArray();

        // 旧仕様でEnter Play Mode Optionsが無効のままのプロジェクトは、毎回両方リロードされる扱いになる
        private static EnterPlayModeOptions CurrentOptions => EditorSettings.enterPlayModeOptionsEnabled
            ? EditorSettings.enterPlayModeOptions & ReloadMask
            : EnterPlayModeOptions.None;

        /// <summary>プルダウンと、選んでいる設定の説明を描く(OnGUI の中で呼ぶ)</summary>
        public static void Draw(float labelWidth)
        {
            GUILayout.Label("Play Mode 設定", EditorStyles.boldLabel);

            var current = CurrentOptions;
            var index = Array.FindIndex(Modes, mode => mode.Options == current);
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Label("方式", GUILayout.Width(labelWidth));
                var newIndex = EditorGUILayout.Popup(index, Labels);
                if (newIndex != index)
                {
                    EditorSettings.enterPlayModeOptionsEnabled = true;
                    EditorSettings.enterPlayModeOptions = Modes[newIndex].Options;
                }
            }

            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Label("", GUILayout.Width(labelWidth)); // 上の段とそろえる
                GUILayout.Label(Modes[index].Description, EditorStyles.miniLabel);
            }
        }
    }
}
#endif
