using UnityEngine;

namespace MyUtils.AnimatorUtils
{
    /// <summary>
    /// Animator(Animationクリップ)から ParticleSystem を再生する機能。
    /// Play していないときも、Animation ウィンドウのプレビューで Particle が動くので、タイミングを合わせやすい。
    /// (Animation Event は Play 中しか呼ばれないため、プレビューでは確認できない)
    ///
    /// 使い方: ParticleSystem と同じGameObjectに付け、アニメーションで PlayTime にキーを打つ
    /// ・再生しない間は -1(このキーを右クリック → Right Tangent → Constant にすると、次のキーで一気に切り替わる)
    /// ・再生を始める時点で 0、1秒後に 1 のように、時間と同じだけ増やす(キーは右クリック → Both Tangents → Linear)
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(ParticleSystem))]
    public class ParticleAnimationPlayer : MonoBehaviour
    {
        [Tooltip("再生を始めてからの時間(秒)。マイナスなら止める。アニメーションでキーを打って使う")]
        public float PlayTime = -1;

        private ParticleSystem _particle;
        private float _lastTime = -1;

        private ParticleSystem Particle
        {
            get
            {
                if (_particle == null) _particle = GetComponent<ParticleSystem>();
                return _particle;
            }
        }

        // Play 中: PlayTime が 0 以上になった瞬間に再生し、マイナスに戻ったら止める
        private void LateUpdate()
        {
            if (!Application.isPlaying) return;

            if (_lastTime < 0 && PlayTime >= 0) Particle.Play();
            if (_lastTime >= 0 && PlayTime < 0) Particle.Stop();
            _lastTime = PlayTime;
        }

        // Play していないとき: Animation ウィンドウでプレビューすると、値が変わるたびに呼ばれる
        private void OnDidApplyAnimationProperties()
        {
            if (Application.isPlaying) return;

            if (PlayTime < 0) Particle.Clear();
            else Particle.Simulate(PlayTime, true, true); // 最初から PlayTime 秒まで進めた状態を表示する

#if UNITY_EDITOR
            _isPreviewing = true;
#endif
        }

#if UNITY_EDITOR
        private bool _isPreviewing;

        private void OnEnable() => UnityEditor.EditorApplication.update += ClearAfterPreview;
        private void OnDisable() => UnityEditor.EditorApplication.update -= ClearAfterPreview;

        // プレビューを止めたら、表示していた Particle を消す(止めたときは OnDidApplyAnimationProperties が呼ばれないため)
        private void ClearAfterPreview()
        {
            if (!_isPreviewing || UnityEditor.AnimationMode.InAnimationMode()) return;

            _isPreviewing = false;
            Particle.Clear();
        }
#endif
    }
}
