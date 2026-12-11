using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.Utilities;

namespace MyUtils.T160000
{
    /// <summary>
    /// T.16000M の底にある左右スイッチ(L / R)を読んで、スティックに leftHand / rightHand を割り当てる。
    /// 割り当てると {leftHand}/stick" のように、左右を分けて入力を読める。
    /// ゲームの開始時に自動で動くので、プロジェクトに入れておくだけでよい。
    /// 
    /// 参考: Jonas H.「Unity-Thrustmaster-T16KM-HOSAS-InputSystem」
    /// </summary>
    public static class T16000HandAssigner
    {
        private const string Layout = "HID::Thrustmaster T.16000M";

        private static InputAction _switchAction;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Initialize()
        {
            // 左右スイッチ(先頭から29ビット目)をボタンとして読めるようにする。
            // commonUsages を書くと、Input Actions の画面でも {leftHand} / {rightHand} を選べるようになる
            InputSystem.RegisterLayoutOverride(@"{
                ""name"" : ""T16000MHand"",
                ""extend"" : """ + Layout + @""",
                ""commonUsages"" : [ ""leftHand"", ""rightHand"" ],
                ""controls"" : [
                    { ""name"" : ""leftRightSwitch"", ""layout"" : ""Button"", ""offset"" : 0, ""bit"" : 29 }
                ]
            }");

            // すでにつながっているスティック
            foreach (var device in InputSystem.devices) Assign(device);

            // あとから挿したスティック(2回登録しないように、先に外しておく)
            InputSystem.onDeviceChange -= OnDeviceChange;
            InputSystem.onDeviceChange += OnDeviceChange;

            // 左右スイッチを切り替えたとき
            _switchAction?.Dispose();
            _switchAction = new InputAction(type: InputActionType.PassThrough, binding: $"<{Layout}>/leftRightSwitch");
            _switchAction.performed += context => Assign(context.control.device);
            _switchAction.Enable();
        }

        private static void OnDeviceChange(InputDevice device, InputDeviceChange change)
        {
            if (change == InputDeviceChange.Added || change == InputDeviceChange.Reconnected) Assign(device);
        }

        // スイッチを読んで、左右を割り当てる
        private static void Assign(InputDevice device)
        {
            var leftRightSwitch = device.TryGetChildControl<ButtonControl>("leftRightSwitch");
            if (leftRightSwitch == null || !device.added) return; // T.16000M ではない / 抜かれた

            // ハットを押している間は、スイッチと同じ場所の値が変わってしまい、正しく読めない
            var hat = device.TryGetChildControl<Vector2Control>("hat");
            if (hat != null && hat.ReadValue() != Vector2.zero)
            {
                // まだ左右が決まっていなければ、ひとまず左にする(右なら、ハットを離したときに直る)
                if (!IsAssigned(device)) SetHand(device, CommonUsages.LeftHand);
                return;
            }

            SetHand(device, leftRightSwitch.isPressed ? CommonUsages.RightHand : CommonUsages.LeftHand);
        }

        private static bool IsAssigned(InputDevice device)
            => device.usages.Contains(CommonUsages.LeftHand) || device.usages.Contains(CommonUsages.RightHand);

        private static void SetHand(InputDevice device, InternedString hand)
        {
            if (!device.usages.Contains(hand)) InputSystem.SetDeviceUsage(device, hand);
        }
    }
}
