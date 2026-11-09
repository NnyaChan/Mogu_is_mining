using System;
using System.IO;
using UnityEngine;

//PlayerData를 JSON 파일 한 개(슬롯 1개)로 저장/불러오기한다.
//임시 파일에 먼저 쓴 뒤 교체하므로, 쓰는 도중에 꺼져도 기존 세이브가 깨지지 않는다.
//debug = true면 디버그 전용 파일(save_debug.json)을 쓴다. 마스터 세이브(save.json)는 건드리지 않는다.
public static class SaveSystem
{
    const string FileName = "save.json";
    const string DebugFileName = "save_debug.json";

    static string GetPath(bool debug) => Path.Combine(Application.persistentDataPath, debug ? DebugFileName : FileName);
    static string Label(bool debug) => debug ? "(디버그) " : "";

    public static bool Exists(bool debug = false) => File.Exists(GetPath(debug));

    public static bool Save(PlayerData data, bool debug = false)
    {
        string path = GetPath(debug);
        string tempPath = path + ".tmp";
        try
        {
            File.WriteAllText(tempPath, JsonUtility.ToJson(data, true));
            if (File.Exists(path)) File.Replace(tempPath, path, null);
            else File.Move(tempPath, path);

            Debug.Log($"[세이브] {Label(debug)}저장 완료: {data.day}일차 / {data.money}G / 곡괭이 Lv{data.pickaxeLevel} / 클로 +{data.clawLevel}");
            return true;
        }
        catch (Exception e)
        {
            Debug.LogError($"[세이브] {Label(debug)}저장 실패: {e.Message}");
            return false;
        }
    }

    //세이브가 없거나 읽을 수 없으면 null (호출한 쪽에서 새 게임으로 시작)
    public static PlayerData Load(bool debug = false)
    {
        string path = GetPath(debug);
        if (!File.Exists(path)) return null;

        try
        {
            PlayerData data = JsonUtility.FromJson<PlayerData>(File.ReadAllText(path));
            if (data == null)
            {
                Debug.LogWarning($"[세이브] {Label(debug)}세이브 파일이 비어 있어 새 게임으로 시작합니다.");
                return null;
            }
            if (data.version > PlayerData.CurrentVersion)
            {
                Debug.LogWarning($"[세이브] 더 새로운 버전({data.version})의 세이브입니다. 일부 값이 무시될 수 있습니다.");
            }

            data.Sanitize();
            Debug.Log($"[세이브] {Label(debug)}불러오기 완료: {data.day}일차 / {data.money}G / 곡괭이 Lv{data.pickaxeLevel} / 클로 +{data.clawLevel}");
            return data;
        }
        catch (Exception e)
        {
            Debug.LogError($"[세이브] {Label(debug)}불러오기 실패, 새 게임으로 시작합니다: {e.Message}");
            return null;
        }
    }

    public static void Delete(bool debug = false)
    {
        string path = GetPath(debug);
        try
        {
            if (File.Exists(path)) File.Delete(path);
            Debug.Log($"[세이브] {Label(debug)}세이브 파일 삭제");
        }
        catch (Exception e)
        {
            Debug.LogError($"[세이브] {Label(debug)}삭제 실패: {e.Message}");
        }
    }
}
