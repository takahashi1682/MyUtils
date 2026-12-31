using System;
using System.Threading.Tasks;
using UnityEngine;

namespace MyUtils.JsonUtils
{
    /// <summary>
    /// ファイルへの書き込みを、メインスレッドを止めずに、頼まれた順に1つずつ行う。
    /// ゲームを終わるときは、残りをすべて書き終えるまで待つ
    /// </summary>
    public static class BackgroundFileWriter
    {
        private static readonly object Gate = new();
        private static Task _last = Task.CompletedTask; // 最後に頼まれた書き込み

        /// <summary>書き込みを列に加える(前の書き込みが終わってから始まる)。write の中では、Unity の機能を使わない</summary>
        /// <returns>この書き込みが終わると完了する Task</returns>
        public static Task Enqueue(Action write)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            write(); // WebGL はスレッドを使えないので、その場で書く
            return Task.CompletedTask;
#else
            lock (Gate)
            {
                _last = _last.ContinueWith(_ => Run(write), TaskScheduler.Default);
                return _last;
            }
#endif
        }

        /// <summary>頼まれた書き込みが、すべて終わるまで待つ(読み込む前・ゲームを終わる前に使う)</summary>
        public static void Flush()
        {
            Task last;
            lock (Gate) last = _last;
            last.Wait();
        }

        // 1つ失敗しても、次の書き込みを続ける
        private static void Run(Action write)
        {
            try
            {
                write();
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void FlushOnQuit()
        {
            // ドメインリロードが無効でも、2重に登録しない
            Application.quitting -= Flush;
            Application.quitting += Flush;
        }
    }
}
