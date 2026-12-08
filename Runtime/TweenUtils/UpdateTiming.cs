namespace MyUtils.TweenUtils
{
    /// <summary>
    /// Tween を毎フレーム進めるタイミング。
    /// 物理(Rigidbody)と動きを合わせたいときは FixedUpdate を使う。
    /// ポーズ画面など、TimeScale が0でも動かしたいときは UnscaledUpdate を使う。
    /// </summary>
    public enum UpdateTiming
    {
        Update,
        FixedUpdate,
        UnscaledUpdate
    }
}
