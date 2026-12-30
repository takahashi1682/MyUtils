using System;
using System.Linq;
using MyUtils.Abstract;
using R3;
using TMPro;
using UnityEngine;

namespace MyUtils.ApplicationUtils
{
    /// <summary>FPSの上限を選ぶドロップダウン。選択肢は、_frameRatesから作る</summary>
    [RequireComponent(typeof(TMP_Dropdown))]
    public class FrameRateSelect : AbstractTargetBehaviour<TMP_Dropdown>
    {
        [Tooltip("選べるFPS(並ぶ順。-1は上限なし)")]
        [SerializeField] private int[] _frameRates = { 30, 60, FrameRateApplier.Unlimited };
        [SerializeField] private string _unlimitedLabel = "上限なし";

        protected override void Start()
        {
            base.Start();

            Target.ClearOptions();
            Target.AddOptions(_frameRates.Select(GetLabel).ToList());
            Target.SetValueWithoutNotify(Array.IndexOf(_frameRates, Application.targetFrameRate));

            Target.OnValueChangedAsObservable()
                .Skip(1)
                .Subscribe(index => FrameRateApplier.ApplyFrameRate(_frameRates[index]))
                .AddTo(this);
        }

        private string GetLabel(int frameRate)
            => frameRate == FrameRateApplier.Unlimited ? _unlimitedLabel : frameRate.ToString();
    }
}
