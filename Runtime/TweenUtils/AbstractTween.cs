using UnityEngine;
using MyUtils.Abstract;

namespace MyUtils.TweenUtils
{
    public interface IDoTween
    {
        public Tween TweenInstance { get; }
        public void ResetTween();
        public void Play();
        public void PlayBackwards();
        public void Pause();
        public void Restart();
        public void Rewind();
        public void Complete();
        public void Flip();
    }

    public abstract class AbstractTween<T> : AbstractTargetBehaviour<T>, IDoTween where T : Component
    {
        public float Duration = 0.5f;
        public float Delay;
        public Ease Ease = Ease.InSine;
        public int Loops = -1;
        public LoopType LoopType = LoopType.Yoyo;
        [Tooltip("Update: 普通の動き。FixedUpdate: 物理(Rigidbody)と動きを合わせたいとき。UnscaledUpdate: TimeScale が0でも動かしたいとき(ポーズ画面など)")]
        public UpdateTiming UpdateTiming = UpdateTiming.Update;
        public LinkBehaviour LinkBehaviour = LinkBehaviour.PauseOnDisable;
        public bool Inverted;
        public bool IsAutoPlayOnStart = true;
        public bool IsAutoKill = true;
        public bool IsAutoDisable;
        public bool IsAutoDestroy;
        public Tween TweenInstance { get; protected set; }

        protected abstract Tween CreateTween();

        protected override void Start()
        {
            base.Start();
            InitializeTween();

            if (IsAutoPlayOnStart)
                Play();
        }

        // LinkBehaviour が None でも、このコンポーネントが破棄されたら必ず止める。
        // 止めないと、画面遷移で Target が破棄されたあとも動き続けてエラーになる
        protected virtual void OnDestroy() => TweenInstance?.Kill();

        protected virtual void InitializeTween()
        {
            TweenInstance?.Kill();
            TweenInstance = CreateTween();
            ApplyDefaultSettings();
        }

        private void ApplyDefaultSettings()
            => TweenInstance?
                .SetDelay(Delay)
                .SetEase(Ease)
                .SetLoops(Loops, LoopType)
                .SetLink(gameObject, LinkBehaviour)
                .SetInverted(Inverted)
                .SetAutoKill(IsAutoKill)
                .SetUpdate(UpdateTiming)
                .OnComplete(() =>
                {
                    if (IsAutoDisable) gameObject.SetActive(false);
                    if (IsAutoDestroy) Destroy(gameObject);
                })
                .Pause();

        /// <summary>
        /// Tweenを作り直し、開始時の状態で止めます。
        /// (名前を Reset にすると、コンポーネントを付けたときにUnityが自動で呼び、準備の前に動いてエラーになる)
        /// </summary>
        public void ResetTween()
        {
            InitializeTween();
            Pause();
            Rewind();
        }

        /// <summary>
        /// Tweenアニメーションを最初から再生または一時停止状態から再開します。
        /// </summary>
        public void Play()
            => TweenInstance?.Play();

        /// <summary>
        /// Tweenアニメーションを逆方向に再生します。
        /// </summary>
        public void PlayBackwards()
            => TweenInstance?.PlayBackwards();

        /// <summary>
        /// Tweenアニメーションを一時停止します。
        /// </summary>
        public void Pause()
            => TweenInstance?.Pause();

        /// <summary>
        /// Tweenを最初から再生し直します。
        /// </summary>
        public void Restart()
            => TweenInstance?.Restart();

        /// <summary>
        /// Tweenを巻き戻し、開始時の状態に戻しますが、再生はしません（一時停止状態になります）。
        /// </summary>
        public void Rewind()
            => TweenInstance?.Rewind();

        /// <summary>
        /// Tweenを即座に完了させ、最終状態へジャンプさせます。
        /// </summary>
        public void Complete()
            => TweenInstance?.Complete();

        /// <summary>
        /// Tweenの進行方向を反転させます（現在再生中であれば逆方向に、一時停止中であれば方向を反転）。
        /// </summary>
        public void Flip()
            => TweenInstance?.Flip();
    }
}