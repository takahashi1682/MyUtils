using System.Text.RegularExpressions;
using R3;
using TMPro;
using UnityEngine;

namespace MyUtils.TalkUtils
{
    /// <summary>
    /// セリフの中のコマンドの通知内容
    /// </summary>
    public readonly struct TalkCommand
    {
        /// <summary>コマンドが書かれていたセリフ</summary>
        public TalkLine Line { get; }

        /// <summary>コマンドの名前([ ] の中の文字。書かれたまま)</summary>
        public string Name { get; }

        public TalkCommand(TalkLine line, string name)
        {
            Line = line;
            Name = name;
        }
    }

    /// <summary>
    /// セリフの中のコマンドを読み取る機能。セリフに [jump] のように英字を [ ] で囲んで書くと、
    /// 画面には出さずに、文字の表示がそこまで来たときに <see cref="OnCommand"/> で通知する。
    /// 何をするかは購読側が決める。表示の途中で次のセリフへ進んだときは、残りのコマンドは通知しない
    /// </summary>
    [DefaultExecutionOrder(-1)] // 会話を始める Start より先に準備して、最初のセリフのコマンドを取りこぼさない
    public sealed class TalkLineCommand : MonoBehaviour, ITextPreprocessor
    {
        private static readonly Regex CommandPattern = new(@"\[([A-Za-z]+)\]");

        [SerializeField] private TalkManager _talkManager;

        [Tooltip("セリフを表示するText(TalkLineViewerと同じもの)")]
        [SerializeField] private TMP_Text _linesText;

        /// <summary>コマンドの位置まで文字が表示されたときに通知する</summary>
        public Subject<TalkCommand> OnCommand { get; } = new();

        private TalkLine _line; // 今のセリフ(話していないときはnull)
        private int _nextIndex; // 今のセリフで、次に通知するコマンドの番号

        /// <summary>セリフからコマンドを取り除いた、画面に出る文字だけを返す</summary>
        public static string RemoveCommands(string text) => CommandPattern.Replace(text, string.Empty);

        /// <summary>表示の前にTextMeshProが呼ぶ。コマンドを、画面に出ない目印(中身が空のlinkタグ)に置き換える</summary>
        public string PreprocessText(string text) => CommandPattern.Replace(text, "<link=\"$1\"></link>");

        private void Awake()
        {
            OnCommand.AddTo(this);
            _linesText.textPreprocessor = this;
        }

        // TalkLineViewer(Awakeで購読)がTextに入れたあとに受け取るため、Startで購読する
        private void Start()
        {
            _talkManager.OnLineStart.Subscribe(StartLine).AddTo(this);
            _talkManager.OnLineEnd.Subscribe(_ => _line = null).AddTo(this);
        }

        private void StartLine(TalkLine line)
        {
            _line = line;
            _nextIndex = 0;
            _linesText.ForceMeshUpdate(); // 前のセリフの目印が残らないように、すぐに作り直す
        }

        private void LateUpdate()
        {
            var textInfo = _linesText.textInfo;
            while (_line != null && _nextIndex < textInfo.linkCount)
            {
                var link = textInfo.linkInfo[_nextIndex];
                if (_linesText.maxVisibleCharacters < link.linkTextfirstCharacterIndex) return; // まだ表示されていない

                _nextIndex++;
                OnCommand.OnNext(new TalkCommand(_line, link.GetLinkID()));
            }
        }
    }
}
