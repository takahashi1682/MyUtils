using System;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;

namespace MyUtils.JsonUtils
{
    /// <summary>
    /// ジェネリックなデータ型を JSON 形式でシリアライズし、暗号化・復号化およびファイルI/Oを処理します。
    /// </summary>
    public static class EncryptedJsonFileHandler<T> where T : new()
    {
        /// <summary>
        /// IV (Initialization Vector) ファイルのフルパスを返します。
        /// </summary>
        public static string GetIvFilePath(string fileName)
            => Path.Combine(Application.persistentDataPath, fileName);

        public static void SaveData(T outputData)
            => SaveData(outputData, nameof(T));

        public static void SaveData(T outputData, string fileName)
            => SaveData(outputData, fileName, false, string.Empty);

        /// <summary>
        /// データオブジェクトを暗号化・保存します。
        /// </summary>
        public static void SaveData(T outputData, string fileName, bool isEncrypt, string aesKey)
        {
            // JsonFileHandler にファイルパス生成を任せ、ローカル変数での再結合を避ける
            string filePath = PersistentDataTextFileHandler.GetFilePath($"{fileName}.json");

            // 1. JSONにシリアライズ
            string json = JsonUtility.ToJson(outputData, false);
            string dataToSave = json; // デフォルトは生JSON

            if (isEncrypt)
            {
                byte[] iv = AESEncryption.GenerateRandomIV();
                dataToSave = AESEncryption.Encrypt(json, iv, aesKey);

                // 2. IVを専用ファイルに保存 (エラー処理はJsonFileHandler側で担当)
                string ivPath = GetIvFilePath($"{fileName}.iv");
                PersistentDataTextFileHandler.SaveText(ivPath, AESEncryption.BytesToHex(iv));
            }

            // 3. データ本体を保存 (エラー処理はJsonFileHandler側で担当)
            PersistentDataTextFileHandler.SaveText(filePath, dataToSave);
        }

        public static Task SaveDataAsync(T outputData, string fileName)
            => SaveDataAsync(outputData, fileName, false, string.Empty);

        /// <summary>
        /// データオブジェクトを、メインスレッドを止めずに暗号化・保存します。
        /// 呼んだ瞬間の内容を保存するので、書き終わる前にデータを変えてもかまいません。待たずに続けて呼んでも、順番どおりに書きます。
        /// メインスレッドから呼びます。
        /// </summary>
        public static Task SaveDataAsync(T outputData, string fileName, bool isEncrypt, string aesKey)
        {
            string filePath = PersistentDataTextFileHandler.GetFilePath($"{fileName}.json");
            string ivPath = PersistentDataTextFileHandler.GetFilePath($"{fileName}.iv");
            string json = JsonUtility.ToJson(outputData, false);

            return BackgroundFileWriter.Enqueue(() =>
            {
                string dataToSave = json;
                if (isEncrypt)
                {
                    byte[] iv = AESEncryption.GenerateRandomIV();
                    dataToSave = AESEncryption.Encrypt(json, iv, aesKey);
                    PersistentDataTextFileHandler.WriteText(ivPath, AESEncryption.BytesToHex(iv));
                }

                PersistentDataTextFileHandler.WriteText(filePath, dataToSave);
            });
        }

        public static bool LoadData(out T loadData)
            => LoadData(out loadData, nameof(T));

        public static bool LoadData(out T loadData, string fileName)
            => LoadData(out loadData, fileName, false, string.Empty);

        /// <summary>
        /// ファイルからデータをロードし、復号化・復元します。
        /// </summary>
        public static bool LoadData(out T loadData, string fileName, bool isEncrypt, string aesKey)
        {
            string filePath = PersistentDataTextFileHandler.GetFilePath($"{fileName}.json");
            string dataToLoad = PersistentDataTextFileHandler.LoadText(filePath);

            if (dataToLoad == null)
            {
                Debug.LogWarning($"[EncryptedJsonFileHandler] File not found. Returning new instance: {filePath}");
                loadData = default;
                return false;
            }

            try
            {
                string finalJson;

                if (isEncrypt)
                {
                    string ivPath = GetIvFilePath($"{fileName}.iv");
                    string ivHex = PersistentDataTextFileHandler.LoadText(ivPath);

                    if (ivHex == null)
                    {
                        Debug.LogError(
                            $"[EncryptedJsonFileHandler] IV key file not found for encrypted data: {ivPath}");
                        loadData = default;
                        return false;
                    }

                    byte[] iv = AESEncryption.HexToBytes(ivHex);
                    finalJson = AESEncryption.Decrypt(dataToLoad, iv, aesKey);
                }
                else
                {
                    finalJson = dataToLoad;
                }

                loadData = JsonUtility.FromJson<T>(finalJson);
                return true;
            }
            catch (Exception e)
            {
                Debug.LogError($"[EncryptedJsonFileHandler] Failed to load/decrypt/parse data from: {fileName}");
                Debug.LogException(e);
                loadData = default;
                return false;
            }
        }
    }
}