#if UNITY_EDITOR
using System;
using System.Linq;
using MyUtils.Misc;
using UnityEditor;
using UnityEngine;

namespace MyUtils
{
    /// <summary>
    /// DebugFlag の30個のフラグを切り替えるウィンドウ。再生中でも切り替えられる。
    /// フラグの横には、何に使っているかのメモを残せる。
    /// フラグがオンのまま再生を始めると、消し忘れに気づけるようにコンソールへ警告を出す。
    /// ウィンドウの上の方には、次の設定を順に並べる。
    /// ・FPS: 再生中の上限(10 / 30 / 60 / 144 / 上限なし)
    /// ・TimeScale: 再生中のゲームの速さ。ボタン(0 / 0.1 / 0.5 / 1 / 1.5 / 2 / 3)か入力欄で変える
    /// ・再生操作: 一時停止と、1フレーム送り
    /// ・Play Mode: 再生を始めるときのリロードのしかた(PlayModeReloadSection)
    /// </summary>
    public class DebugFlagWindow : EditorWindow
    {
        private Vector2 _scroll;

        [MenuItem("Window/MyUtils/Debug")]
        private static void Open() => GetWindow<DebugFlagWindow>("Debug");

        // FPS の選択肢。-1 は上限なし(Unity の初期値)
        private static readonly int[] FpsValues = { 10, 30, 60, 144, -1 };
        private static readonly string[] FpsLabels = { "10", "30", "60", "144", "上限なし" };

        // フラグと同じく、PC ごとに EditorPrefs へ保存する
        private static string FpsPrefsKey => $"{Application.productName}.MyUtils.DebugFlagFps";

        private static int Fps
        {
            get => EditorPrefs.GetInt(FpsPrefsKey, -1);
            set => EditorPrefs.SetInt(FpsPrefsKey, value);
        }

        // TimeScale。ボタンにない値は入力欄で入れる(Unity の上限は 100)
        private const float TimeScaleMax = 100;

        // TimeScale をワンクリックで選べるボタン
        private static readonly float[] TimeScalePresets = { 0, 0.1f, 0.5f, 1, 1.5f, 2, 3 };
        private static readonly string[] TimeScalePresetLabels = { "0", "0.1", "0.5", "1", "1.5", "2", "3" };

        private static string TimeScalePrefsKey => $"{Application.productName}.MyUtils.DebugFlagTimeScale";

        private static float TimeScale
        {
            get => EditorPrefs.GetFloat(TimeScalePrefsKey, 1);
            set => EditorPrefs.SetFloat(TimeScalePrefsKey, value);
        }

        // 再生開始時の TimeScale。止めるときにこの値へ戻す
        private static float _timeScaleOnPlay = 1;

        [InitializeOnLoadMethod]
        private static void WatchPlayMode()
        {
            EditorApplication.playModeStateChanged += WarnOnPlay;
            EditorApplication.playModeStateChanged += ApplyFps;
            EditorApplication.playModeStateChanged += ApplyTimeScale;
        }

        // 再生を始めたら選んだ FPS にし、止めたら上限なしに戻す。
        // 上限なしを選んでいるときは、ゲーム側で設定した値を上書きしないように何もしない
        private static void ApplyFps(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.EnteredPlayMode && Fps > 0) Application.targetFrameRate = Fps;
            if (state == PlayModeStateChange.EnteredEditMode) Application.targetFrameRate = -1;
        }

        // 再生を始めたら設定した TimeScale にし、止めるときに元へ戻す。
        // 1 のときは、ゲーム側で設定した値を上書きしないように何もしない
        private static void ApplyTimeScale(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.EnteredPlayMode)
            {
                _timeScaleOnPlay = Time.timeScale;
                if (!Mathf.Approximately(TimeScale, 1)) Time.timeScale = TimeScale;
            }

            if (state == PlayModeStateChange.ExitingPlayMode) Time.timeScale = _timeScaleOnPlay;
        }

        private static void WarnOnPlay(PlayModeStateChange state)
        {
            if (state != PlayModeStateChange.EnteredPlayMode) return;

            var onFlags = Enumerable.Range(1, DebugFlag.Count).Where(DebugFlag.IsOn).Select(ToLabel).ToArray();
            if (onFlags.Length > 0) Debug.LogWarning($"Debug Flag がオンです: {string.Join(", ", onFlags)}");
            if (Fps > 0) Debug.LogWarning($"Debug ウィンドウで FPS の上限を {Fps} にしています");
            if (!Mathf.Approximately(TimeScale, 1)) Debug.LogWarning($"Debug ウィンドウで TimeScale を {TimeScale} にしています");
        }

        // メモがあれば「Flag 1 (無敵)」、なければ「Flag 1」
        private static string ToLabel(int no)
        {
            var memo = DebugFlagSettings.instance.GetMemo(no);
            return string.IsNullOrEmpty(memo) ? $"Flag {no}" : $"Flag {no} ({memo})";
        }

        // 一番左の列(倍率 / 上限 / No)の幅
        private const float FirstColumnWidth = 30;

        // Unity のツールバーで一時停止されたときも、ボタンの表示を切り替える
        private void OnEnable() => EditorApplication.pauseStateChanged += OnPauseStateChanged;
        private void OnDisable() => EditorApplication.pauseStateChanged -= OnPauseStateChanged;
        private void OnPauseStateChanged(PauseState state) => Repaint();

        private void OnGUI()
        {
            var settings = DebugFlagSettings.instance;

            // ウィンドウが小さくても全部の項目を見られるようにスクロールさせる
            using var scroll = new EditorGUILayout.ScrollViewScope(_scroll);
            _scroll = scroll.scrollPosition;

            DrawFps();
            EditorGUILayout.Space();
            DrawTimeScale();
            EditorGUILayout.Space();
            DrawPlayControls();
            EditorGUILayout.Space();
            PlayModeReloadSection.Draw(FirstColumnWidth);
            EditorGUILayout.Space();

            // フラグの項目名
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Label("No", EditorStyles.boldLabel, GUILayout.Width(FirstColumnWidth));
                GUILayout.Label("ON", EditorStyles.boldLabel, GUILayout.Width(50));
                GUILayout.Label("メモ", EditorStyles.boldLabel);
            }

            for (var no = 1; no <= DebugFlag.Count; no++)
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    var isOn = DebugFlag.IsOn(no);

                    GUILayout.Label(no.ToString(), GUILayout.Width(FirstColumnWidth));

                    // オンは緑、オフは赤のボタンで表示する
                    GUI.backgroundColor = isOn ? Color.green : Color.red;
                    if (GUILayout.Button(isOn ? "ON" : "OFF", GUILayout.Width(50))) DebugFlag.Set(no, !isOn);
                    GUI.backgroundColor = Color.white;

                    var memo = EditorGUILayout.TextField(settings.GetMemo(no));
                    if (memo != settings.GetMemo(no)) settings.SetMemo(no, memo);
                }
            }
        }

        // FPS の上限。再生中に変えてもすぐ反映する
        private void DrawFps()
        {
            GUILayout.Label("FPS 設定", EditorStyles.boldLabel);
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Label("上限", GUILayout.Width(FirstColumnWidth));
                var index = Array.IndexOf(FpsValues, Fps);

                // 横幅が足りないとボタンの文字が切れるので、そのときはプルダウンにする
                var newIndex = position.width - FirstColumnWidth >= FpsToolbarWidth()
                    ? GUILayout.Toolbar(index, FpsLabels)
                    : EditorGUILayout.Popup(index, FpsLabels);

                if (newIndex != index)
                {
                    Fps = FpsValues[newIndex];
                    if (EditorApplication.isPlaying) Application.targetFrameRate = Fps;
                }
            }
        }

        // TimeScale。再生中に変えてもすぐ反映する
        private static void DrawTimeScale()
        {
            GUILayout.Label("TimeScale 設定", EditorStyles.boldLabel);
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Label("倍率", GUILayout.Width(FirstColumnWidth));

                // よく使う値はボタンで選ぶ。今の値と同じボタンは押された状態になる
                var index = Array.FindIndex(TimeScalePresets, preset => Mathf.Approximately(preset, TimeScale));
                var newIndex = GUILayout.Toolbar(index, TimeScalePresetLabels);
                if (newIndex != index) SetTimeScale(TimeScalePresets[newIndex]);

                var newScale = Mathf.Clamp(EditorGUILayout.FloatField(TimeScale, GUILayout.Width(50)), 0, TimeScaleMax);
                if (!Mathf.Approximately(newScale, TimeScale)) SetTimeScale(newScale);
            }
        }

        // 一時停止と1フレーム送り。再生中だけ押せる
        private static void DrawPlayControls()
        {
            GUILayout.Label("再生操作", EditorStyles.boldLabel);
            using (new EditorGUI.DisabledScope(!EditorApplication.isPlaying))
            using (new EditorGUILayout.HorizontalScope())
            {
                // 一時停止やフレーム送りを OnGUI の途中で行うと、レイアウトが崩れてエラーになるので、
                // OnGUI が終わってから(delayCall で)行う
                if (GUILayout.Button(EditorApplication.isPaused ? "再開" : "一時停止"))
                    EditorApplication.delayCall += () => EditorApplication.isPaused = !EditorApplication.isPaused;

                // 押すたびに1フレームだけ進めて、一時停止のままにする
                if (GUILayout.Button("1フレーム送り")) EditorApplication.delayCall += EditorApplication.Step;
            }
        }

        // 保存して、再生中ならすぐ反映する
        private static void SetTimeScale(float value)
        {
            TimeScale = value;
            if (EditorApplication.isPlaying) Time.timeScale = value;
        }

        // FPS のボタンを、文字が切れずに並べるのに必要な横幅
        private static float FpsToolbarWidth()
            => FpsLabels.Sum(label => GUI.skin.button.CalcSize(new GUIContent(label)).x) + 10;
    }
}
#endif
