using System;
using R3;
using UnityEngine;
using UnityEngine.InputSystem;

namespace MyUtils.T160000
{
    /// <summary>
    /// Thrustmaster T.16000M 1本分の入力。すべての入力を Subscribe できる。
    /// </summary>
    public class T16000Stick : IDisposable
    {
        public const int ButtonCount = 16;

        private readonly InputActionMap _map = new();
        private readonly InputAction _stickAction;

        private readonly ReactiveProperty<Vector2> _stick = new();
        private readonly ReactiveProperty<Vector2> _hat = new();
        private readonly ReactiveProperty<float> _twist = new();
        private readonly ReactiveProperty<float> _slider = new();
        private readonly ReactiveProperty<bool>[] _buttons = new ReactiveProperty<bool>[ButtonCount];

        /// <summary>スティックの傾き(x, y ともに -1〜1)</summary>
        public ReadOnlyReactiveProperty<Vector2> Stick => _stick;

        /// <summary>スティックの上にある小さな十字スイッチ</summary>
        public ReadOnlyReactiveProperty<Vector2> Hat => _hat;

        /// <summary>スティックのひねり(-1〜1)</summary>
        public ReadOnlyReactiveProperty<float> Twist => _twist;

        /// <summary>台座のスライダー(-1〜1。真ん中が0)</summary>
        public ReadOnlyReactiveProperty<float> Slider => _slider;

        /// <summary>トリガー(ボタン1と同じ)</summary>
        public ReadOnlyReactiveProperty<bool> Trigger => Button(1);

        /// <summary>ボタン(番号は1〜16)</summary>
        public ReadOnlyReactiveProperty<bool> Button(int no) => _buttons[no - 1];

        /// <summary>スティックがつながっているか</summary>
        public bool IsConnected => _stickAction.controls.Count > 0;

        /// <param name="hand">leftHand か rightHand</param>
        public T16000Stick(string hand)
        {
            var device = $"<HID::Thrustmaster T.16000M>{{{hand}}}";

            _stickAction = AddValue(_stick, "Stick", $"{device}/stick");
            AddValue(_hat, "Hat", $"{device}/hat");
            AddValue(_twist, "Twist", $"{device}/rz");
            AddValue(_slider, "Slider", $"{device}/slider");

            for (var no = 1; no <= ButtonCount; no++)
            {
                // ボタン1だけは、Input System での名前が trigger になっている
                var controlName = no == 1 ? "trigger" : $"button{no}";
                var button = _buttons[no - 1] = new ReactiveProperty<bool>();
                AddAction($"Button{no}", InputActionType.Button, $"{device}/{controlName}",
                    c => button.Value = c.ReadValueAsButton());
            }
        }

        public void Enable() => _map.Enable();
        public void Disable() => _map.Disable();

        public void Dispose()
        {
            _map.Disable();
            _map.Dispose();

            _stick.Dispose();
            _hat.Dispose();
            _twist.Dispose();
            _slider.Dispose();
            foreach (var button in _buttons) button.Dispose();
        }

        private InputAction AddValue<T>(ReactiveProperty<T> property, string name, string binding) where T : struct
            => AddAction(name, InputActionType.Value, binding, c => property.Value = c.ReadValue<T>());

        // 離した時(canceled)も同じ処理を呼ぶことで、値が0/falseに戻る
        private InputAction AddAction(string name, InputActionType type, string binding,
            Action<InputAction.CallbackContext> onChanged)
        {
            var action = _map.AddAction(name, type, binding);
            action.performed += onChanged;
            action.canceled += onChanged;
            return action;
        }
    }
}
