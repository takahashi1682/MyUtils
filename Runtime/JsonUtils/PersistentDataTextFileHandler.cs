using System;
using System.IO;
using System.Text;
using UnityEngine;

namespace MyUtils.JsonUtils
{
    /// <summary>
    ///  Application.persistentDataPath 配下のテキストファイル専用の保存・読み込みユーティリティクラス。
    ///  指定したファイル名は自動的に persistentDataPath と結合されます。
    /// </summary>
    public static class PersistentDataTextFileHandler
    {
        private static readonly Encoding FileEncoding = Encoding.UTF8;
        private const string TempExtension = ".tmp"; // 書き込み中のファイルに付ける拡張子
        private static string _directory; // persistentDataPath はメインスレッドでしか読めないので、覚えておく

        /// <summary>
        /// アプリケーションの永続データパスとファイル名を結合し、フルパスを返します。
        /// </summary>
        /// <param name="fileName">ファイル名（例: "settings.json"）</param>
        /// <returns>永続データパスを含むフルパス</returns>
        public static string GetFilePath(string fileName)
            => Path.Combine(_directory ??= Application.persistentDataPath, fileName);

        /// <summary>
        /// 指定されたファイル名でテキストデータを保存します。
        /// 一時ファイルに書き終えてから入れ替えるため、書き込み中に落ちても、前のデータは壊れません。
        /// </summary>
        /// <param name="fileName">保存するファイル名</param>
        /// <param name="textData">保存するテキストデータ</param>
        public static void SaveText(string fileName, string textData)
        {
            BackgroundFileWriter.Flush(); // あとから頼んだこの内容が、前の書き込みで上書きされないようにする
            WriteText(GetFilePath(fileName), textData);
        }

        // ファイルに書く。BackgroundFileWriter(別のスレッド)からも呼ぶので、Unity の機能は使わない
        internal static void WriteText(string filePath, string textData)
        {
            string tempPath = filePath + TempExtension;
            try
            {
                using (var stream = new FileStream(tempPath, FileMode.Create, FileAccess.Write))
                using (var writer = new StreamWriter(stream, FileEncoding))
                {
                    writer.Write(textData);
                    writer.Flush();
                    stream.Flush(true); // 入れ替える前に、ディスクまで書き終える
                }

                if (File.Exists(filePath)) File.Replace(tempPath, filePath, null);
                else File.Move(tempPath, filePath);
            }
            catch (Exception e)
            {
                Debug.LogError($"[TextFileHandler] Failed to save data to: {filePath}");
                Debug.LogException(e);
            }
        }

        /// <summary>
        /// 指定されたファイル名からテキストデータをロードします。
        /// </summary>
        /// <param name="fileName">ロードするファイル名</param>
        /// <returns>ロードされたテキストデータ。ファイルが存在しない場合はnullを返す。</returns>
        public static string LoadText(string fileName)
        {
            BackgroundFileWriter.Flush(); // 書いている途中なら、終わってから読む
            string filePath = GetFilePath(fileName);
            if (!File.Exists(filePath)) return null;

            try
            {
                return File.ReadAllText(filePath, FileEncoding);
            }
            catch (Exception e)
            {
                Debug.LogError($"[TextFileHandler] Failed to load text from: {filePath}");
                Debug.LogException(e);
                return null;
            }
        }
    }
}