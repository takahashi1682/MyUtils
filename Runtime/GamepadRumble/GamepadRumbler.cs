using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.InputSystem;

namespace MyUtils.GamepadRumble
{
    /// <summary>
    /// 1ステップ分の振動。左右のモーターの強さ(0〜1)と、続ける秒数。
    /// </summary>
    [Serializable]
    public struct RumbleStep
    {
        [Tooltip("左モーター: 重く、ゆっくりした振動")]
        [Range(0, 1)] public float Low;

        [Tooltip("右モーター: 軽く、細かい振動")]
        [Range(0, 1)] public float High;

        [Min(0)] public float Seconds;

        public RumbleStep(float low, float high, float seconds)
        {
            Low = low;
            High = high;
            Seconds = seconds;
        }
    }

    /// <summary>
    /// ゲームパッド(Gamepad.current)を振動させる機能。
    /// ・Play(左, 右, 秒数): 決まった長さだけ振動させる
    /// ・Play(ステップ, ...): 強さと長さを並べたパターンを、順番に再生する
    /// ・SetMotorSpeeds(左, 右): Stop を呼ぶまで振動させ続ける(トリガーの押し込み量に合わせる、など)
    ///
    /// ゲームパッドは、止める命令を送るまで振動し続ける。
    /// そのため、このコンポーネントが無効になったときは、すべてのゲームパッドの振動を止める。
    /// また、最後に触ったゲームパッドが Gamepad.current になるので、切り替わったら前のゲームパッドの振動を止める。
    /// </summary>
    public class GamepadRumbler : MonoBehaviour
    {
        [Tooltip("オンなら、TimeScale が0でも決まった秒数で止まる")]
        public bool IgnoreTimeScale = true;

        /// <summary>いまの左モーターの強さ</summary>
        public float Low { get; private set; }

        /// <summary>いまの右モーターの強さ</summary>
        public float High { get; private set; }

        /// <summary>Play で振動させている途中か</summary>
        public bool IsPlaying => _cts != null;

        private CancellationTokenSource _cts; // Play で振動させている間だけ使う
        private Gamepad _gamepad; // 最後に振動させたゲームパッド

        private void Update()
        {
            // 別のゲームパッドに切り替わったら、そちらで振動を続ける
            if (_gamepad != Gamepad.current) Send();
        }

        private void OnDisable()
        {
            Stop();
            InputSystem.ResetHaptics(); // つながっている、すべてのゲームパッドの振動を止める
        }

        /// <summary>決まった強さと長さで振動させる</summary>
        public void Play(float low, float high, float seconds) => Play(new RumbleStep(low, high, seconds));

        /// <summary>パターンを順番に再生する。再生中のパターンがあれば、止めてから始める</summary>
        public void Play(params RumbleStep[] steps) => PlayAsync(steps).Forget();

        /// <summary>Stop を呼ぶまで、この強さで振動させ続ける。再生中のパターンは止める</summary>
        public void SetMotorSpeeds(float low, float high)
        {
            CancelPlay();
            SetMotor(low, high);
        }

        /// <summary>振動を止める</summary>
        public void Stop() => SetMotorSpeeds(0, 0);

        private async UniTaskVoid PlayAsync(RumbleStep[] steps)
        {
            CancelPlay();
            _cts = CancellationTokenSource.CreateLinkedTokenSource(destroyCancellationToken);
            var token = _cts.Token;

            foreach (var step in steps)
            {
                SetMotor(step.Low, step.High);

                var canceled = await UniTask.Delay(TimeSpan.FromSeconds(step.Seconds), IgnoreTimeScale,
                    cancellationToken: token).SuppressCancellationThrow();
                if (canceled) return;
            }

            Stop();
        }

        private void CancelPlay()
        {
            _cts?.Cancel();
            _cts?.Dispose();
            _cts = null;
        }

        private void SetMotor(float low, float high)
        {
            // 同じ値なら送らない
            if (Mathf.Approximately(low, Low) && Mathf.Approximately(high, High) && _gamepad == Gamepad.current) return;

            Low = low;
            High = high;
            Send();
        }

        // いまの強さを Gamepad.current に送る
        private void Send()
        {
            var gamepad = Gamepad.current;
            if (_gamepad != gamepad && _gamepad is { added: true }) _gamepad.ResetHaptics(); // 前のゲームパッドは止める
            _gamepad = gamepad;

            gamepad?.SetMotorSpeeds(Low, High);
        }
    }
}
