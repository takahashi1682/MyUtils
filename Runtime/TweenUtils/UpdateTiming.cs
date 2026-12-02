namespace MyUtils.TweenUtils
{
    /// <summary>
    /// Tween を毎フレーム進めるタイミング。
    /// 物理(Rigidbody)と動きを合わせたいときは FixedUpdate を使う。
    /// </summary>
    public enum UpdateTiming
    {
        Update,
        FixedUpdate
    }
}
