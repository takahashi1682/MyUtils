using UnityEngine;

namespace MyUtils.Movement
{
    public enum ELookAtCameraMode
    {
        CameraForward, // カメラと同じ向きにする(画面に対して常に正面。HPバーや World Space の UI 向け)
        LookAtPosition, // 正面(+Z)をカメラの位置に向ける(3D モデル向け。Quad や UI は裏が見えるので Reverse を ON)
    }

    /// <summary>
    /// メインカメラの方を向き続けるコンポーネント(ビルボード)
    /// </summary>
    public class LookAtMainCamera : MonoBehaviour
    {
        [SerializeField] private ELookAtCameraMode _mode = ELookAtCameraMode.CameraForward;
        [SerializeField] private bool _isLockY = true; // true なら左右(Y 軸)だけ回して、傾かないようにする
        [SerializeField] private bool _isReverse; // true なら逆向きにする(裏返って見えるとき用)

        private Camera _camera;

        // カメラが動いた後に向きを合わせるため LateUpdate で行う
        private void LateUpdate()
        {
            // シーン切り替えなどでカメラが変わることがあるので、無ければ取り直す
            if (_camera == null) _camera = Camera.main;
            if (_camera == null) return;

            // 向きたい方向を求める
            Vector3 direction = _mode == ELookAtCameraMode.CameraForward
                ? _camera.transform.forward
                : _camera.transform.position - transform.position; // 自分からカメラへの向き(正面 = +Z がカメラを向く)

            if (_isReverse) direction = -direction;
            if (_isLockY) direction.y = 0;

            // 同じ位置・真上から見ている場合などは向きが決まらないので何もしない
            if (direction.sqrMagnitude < 0.0001f) return;

            transform.rotation = Quaternion.LookRotation(direction);
        }
    }
}
