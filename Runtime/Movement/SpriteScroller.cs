using System.Linq;
using MyUtils.TweenUtils;
using UnityEngine;

namespace MyUtils.Movement
{
    /// <summary>
    /// 並べたSpriteをループさせながらスクロールさせる機能。
    /// TrackingTarget(カメラなど)を設定すると、その移動量に合わせて動き、どこまで進んでも途切れない。
    ///
    /// 画像の並べ方(1枚が画面より大きいこと。すき間なく並べる):
    /// ・縦か横の片方だけに動くなら、その方向に2枚以上
    /// ・縦横の両方に動くなら、2×2の4枚以上
    ///
    /// 空・山・木のように奥行きを出すときは、1層ごとにこのコンポーネントを付けて FollowRate を変える。
    /// </summary>
    [DefaultExecutionOrder(100)] // カメラが動いたあとに動かす(先に動くと、1フレーム遅れて背景が揺れる)
    public class SpriteScroller : MonoBehaviour
    {
        [SerializeField] private Renderer[] _renderers;
        [Tooltip("動かすタイミング。対象(カメラなど)が動くタイミングに合わせる。ずれていると背景が揺れて見える")]
        [SerializeField] private UpdateTiming _updateTiming = UpdateTiming.Update;

        [Header("自動スクロール(TrackingTarget だけで動かすなら ScrollSpeed を0にする)")]
        [SerializeField] private float _scrollSpeed = 1.0f;
        [SerializeField] private Vector3 _scrollDirection = Vector2.down;

        [Header("追尾(空なら自動スクロールだけ)")]
        [SerializeField] private Transform _trackingTarget;
        [Tooltip("対象の移動についていく割合。0: 地面と同じで動かない 〜 1: 対象と一緒に動く(遠くの景色ほど1に近づける)")]
        [SerializeField] private Vector2 _followRate = new(0.5f, 0.5f);

        private Vector2[] _startPositions;
        private Vector2 _loopSize; // この距離だけ進むと、元の並びに戻る
        private Vector2 _scroll; // 最初の位置から動いた量
        private Vector2 _center; // ループの中心。追尾中は対象の位置
        private Vector2 _lastTargetPosition;

        private void Start()
        {
            _startPositions = _renderers.Select(r => (Vector2)r.transform.position).ToArray();

            var size = _renderers[0].bounds.size;
            var min = _startPositions.Aggregate(Vector2.Min);
            var max = _startPositions.Aggregate(Vector2.Max);
            _loopSize = new Vector2(GetLoopSize(min.x, max.x, size.x), GetLoopSize(min.y, max.y, size.y));

            // 追尾しないときは原点を中心にループする。原点から離れた場所に並べたときは、その場所でループする
            _center = new Vector2(Mathf.Clamp(0, min.x, max.x), Mathf.Clamp(0, min.y, max.y));
            if (_trackingTarget != null) _lastTargetPosition = _trackingTarget.position;
        }

        // Update のときも、カメラが動いたあとになるように LateUpdate で動かす
        private void LateUpdate()
        {
            if (_updateTiming == UpdateTiming.Update) Scroll(Time.deltaTime);
            if (_updateTiming == UpdateTiming.UnscaledUpdate) Scroll(Mathf.Min(Time.unscaledDeltaTime, Time.maximumDeltaTime));
        }

        private void FixedUpdate()
        {
            if (_updateTiming == UpdateTiming.FixedUpdate) Scroll(Time.fixedDeltaTime);
        }

        private void Scroll(float deltaTime)
        {
            _scroll += (Vector2)_scrollDirection * (_scrollSpeed * deltaTime);

            if (_trackingTarget != null)
            {
                _center = _trackingTarget.position;
                _scroll += (_center - _lastTargetPosition) * _followRate;
                _lastTargetPosition = _center;
            }

            for (var i = 0; i < _renderers.Length; i++)
            {
                var t = _renderers[i].transform;
                var position = _startPositions[i] + _scroll;
                t.position = new Vector3(
                    Loop(position.x, _center.x, _loopSize.x),
                    Loop(position.y, _center.y, _loopSize.y),
                    t.position.z);
            }
        }

        // 中心から離れすぎたら、反対側に移動した位置を返す
        private static float Loop(float position, float center, float loopSize)
        {
            if (loopSize <= 0) return position; // ループしない方向
            return center + Mathf.Repeat(position - center + loopSize / 2, loopSize) - loopSize / 2;
        }

        // 並べた枚数分の長さを返す
        private float GetLoopSize(float min, float max, float size)
        {
            var count = Mathf.RoundToInt((max - min) / size) + 1;
            if (count > 1) return size * count;

            // 1枚だけの方向は、追尾中ならループしない。追尾しないなら、外に出てから反対側に現れるように2枚分とする
            return _trackingTarget != null ? 0 : size * 2;
        }
    }
}
