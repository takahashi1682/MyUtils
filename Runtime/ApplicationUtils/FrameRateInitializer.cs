using UnityEngine;

namespace MyUtils.ApplicationUtils
{
    /// <summary>起動したときに、保存したFPSの上限を反映する。最初のシーンに1つ置く</summary>
    public class FrameRateInitializer : MonoBehaviour
    {
        [Tooltip("まだ選んでいないときのFPS(-1は上限なし)")]
        [SerializeField] private int _defaultFrameRate = 60;

        private void Awake() => FrameRateApplier.ApplySavedFrameRate(_defaultFrameRate);
    }
}
