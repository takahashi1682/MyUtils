using UnityEngine;

namespace MyUtils.T160000
{
    /// <summary>
    /// Thrustmaster T.16000M を左右2本で使うときの、すべての入力を読み取るクラス。
    /// 左右は、スティックの底にあるスイッチで決まる(T16000HandAssigner が判別している)。
    ///
    /// 使い方(Start 以降で使う):
    /// _reader.Left.Stick.Subscribe(value => ...).AddTo(this);
    /// _reader.Right.Trigger.Where(x => x).Subscribe(_ => ...).AddTo(this);
    /// _reader.Right.Button(2).Subscribe(isOn => ...).AddTo(this);
    /// </summary>
    public class T16000InputReader : MonoBehaviour
    {
        public T16000Stick Left { get; private set; }
        public T16000Stick Right { get; private set; }

        private void Awake()
        {
            Left = new T16000Stick("leftHand");
            Right = new T16000Stick("rightHand");
        }

        private void OnEnable()
        {
            Left.Enable();
            Right.Enable();
        }

        private void OnDisable()
        {
            Left.Disable();
            Right.Disable();
        }

        private void OnDestroy()
        {
            Left.Dispose();
            Right.Dispose();
        }
    }
}
