using System;
using System.IO;
using System.Text;
using UnityEngine;

/// <summary>
/// persistentDataPath 아래에 JsonUtility로 저장/불러오기.
/// 임시 파일에 먼저 쓰고 교체하며 직전 파일을 .bak으로 남기므로, 저장 중 종료돼도 파일이 깨지지 않는다.
/// 예) JsonStorage.Save("settings.json", data);  JsonStorage.TryLoad("Saves/slot_01.json", out SaveData data);
/// </summary>
public static class JsonStorage
{
    public static string GetFullPath(string relativePath) => Path.Combine(Application.persistentDataPath, relativePath);

    public static void Save<T>(string relativePath, T data, bool prettyPrint = true)
    {
        string filePath = GetFullPath(relativePath);
        string directory = Path.GetDirectoryName(filePath);
        if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);

        string temporaryPath = filePath + ".tmp";
        string backupPath = filePath + ".bak";

        File.WriteAllText(temporaryPath, JsonUtility.ToJson(data, prettyPrint), Encoding.UTF8);

        if (File.Exists(filePath))
        {
            if (File.Exists(backupPath)) File.Delete(backupPath);
            File.Replace(temporaryPath, filePath, backupPath);
            return;
        }

        File.Move(temporaryPath, filePath);
    }

    /// <summary>본 파일이 없거나 깨졌으면 .bak에서 불러온다.</summary>
    public static bool TryLoad<T>(string relativePath, out T data)
    {
        string filePath = GetFullPath(relativePath);
        return TryReadFile(filePath, out data) || TryReadFile(filePath + ".bak", out data);
    }

    /// <summary>불러오기에 실패하면 new T()를 반환한다. 설정 파일처럼 없으면 기본값으로 시작하는 데이터용.</summary>
    public static T LoadOrDefault<T>(string relativePath) where T : new()
    {
        return TryLoad(relativePath, out T data) ? data : new T();
    }

    public static bool Exists(string relativePath)
    {
        string filePath = GetFullPath(relativePath);
        return File.Exists(filePath) || File.Exists(filePath + ".bak");
    }

    public static void Delete(string relativePath)
    {
        string filePath = GetFullPath(relativePath);
        DeleteIfExists(filePath);
        DeleteIfExists(filePath + ".bak");
        DeleteIfExists(filePath + ".tmp");
    }

    private static bool TryReadFile<T>(string filePath, out T data)
    {
        data = default;
        if (!File.Exists(filePath)) return false;

        try
        {
            data = JsonUtility.FromJson<T>(File.ReadAllText(filePath, Encoding.UTF8));
            return data != null;
        }
        catch (Exception exception)
        {
            Debug.LogError($"[JsonStorage] 읽기 실패: {filePath}\n{exception}");
            data = default;
            return false;
        }
    }

    private static void DeleteIfExists(string filePath)
    {
        if (File.Exists(filePath)) File.Delete(filePath);
    }
}
