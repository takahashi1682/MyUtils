using UnityEngine;

namespace MyUtils.ApplicationUtils
{
    /// <summary>
    /// FPSの上限を切り替えて、PlayerPrefsに保存する。
    /// 起動時に保存した値を反映するには、FrameRateInitializerを最初のシーンに置く
    /// </summary>
    public static class FrameRateApplier
    {
        /// <summary>上限なし</summary>
        public const int Unlimited = -1;

        private const string PrefsKey = "MyUtils.FrameRate";

        /// <summary>FPSの上限を変えて、保存する</summary>
        public static void ApplyFrameRate(int frameRate)
        {
            Apply(frameRate);
            PlayerPrefs.SetInt(PrefsKey, frameRate);
            PlayerPrefs.Save();
        }

        /// <summary>保存した上限を反映する。まだ保存していなければ、defaultFrameRateを使う(保存はしない)</summary>
        public static void ApplySavedFrameRate(int defaultFrameRate)
            => Apply(PlayerPrefs.GetInt(PrefsKey, defaultFrameRate));

        private static void Apply(int frameRate)
        {
            QualitySettings.vSyncCount = 0; // 垂直同期がオンだと、targetFrameRateが効かない
            Application.targetFrameRate = frameRate;
        }
    }
}
