using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

//세이브 슬롯 한 칸의 요약 정보. 불러오기 화면에 표시할 때 쓴다.
public class SaveSlotInfo
{
    public int Id;           //슬롯 번호 (1부터). 파일 이름 slot_{Id}.json
    public string Name;      //사용자가 정한 이름. 비어 있으면 "파일{Id}"
    public int Day;          //저장된 일차 (다음에 시작할 일차)
    public DateTime SavedAt; //마지막 저장 시각 (현실 시간). 기록이 없으면 DateTime.MinValue

    public string DisplayName => SaveSystem.GetDisplayName(Id, Name);
}

//PlayerData를 슬롯별 JSON 파일로 저장/불러오기한다. (persistentDataPath/saves/slot_{번호}.json)
//지금 플레이 중인 슬롯은 CurrentSlot이고, Save/Load는 이 슬롯을 대상으로 한다.
//DeleteSlot은 불러오기 화면용으로, 번호를 받아 아무 슬롯이나 지운다.
//파일 이름은 새로하기(CreateSlot) 때만 정하고 나중에 바꾸지 않는다.
//임시 파일에 먼저 쓴 뒤 교체하므로, 쓰는 도중에 꺼져도 기존 세이브가 깨지지 않는다.
//debug = true면 디버그 전용 파일(save_debug.json)을 쓴다. 슬롯 파일은 건드리지 않는다.
public static class SaveSystem
{
    const string FolderName = "saves";
    const string SlotPrefix = "slot_";
    const string SlotExtension = ".json";
    const string DebugFileName = "save_debug.json";
    const string LegacyFileName = "save.json"; //슬롯 방식 이전의 단일 세이브. 처음 한 번 슬롯 1로 옮긴다
    const string DefaultNamePrefix = "파일";

    //지금 플레이 중인 슬롯 번호. 0 = 아직 정하지 않음 (시작 화면 또는 GameManager가 정한다)
    public static int CurrentSlot { get; set; }

    static string FolderPath => Path.Combine(Application.persistentDataPath, FolderName);
    static string DebugPath => Path.Combine(Application.persistentDataPath, DebugFileName);
    static string SlotPath(int slot) => Path.Combine(FolderPath, $"{SlotPrefix}{slot}{SlotExtension}");
    static string Label(bool debug) => debug ? "(디버그) " : $"(슬롯 {CurrentSlot}) ";

    //이름이 비어 있으면 "파일{번호}"로 표시한다
    public static string GetDisplayName(int slot, string name)
    {
        return string.IsNullOrWhiteSpace(name) ? $"{DefaultNamePrefix}{slot}" : name;
    }

    // ───────── 지금 슬롯 저장/불러오기 ─────────

    //저장할 때 현실 시간을 함께 기록한다.
    public static bool Save(PlayerData data, bool debug = false)
    {
        if (!debug && CurrentSlot <= 0)
        {
            Debug.LogError("[세이브] 저장할 슬롯이 정해지지 않았습니다.");
            return false;
        }

        data.savedAtTicks = DateTime.Now.Ticks;
        string path = debug ? DebugPath : SlotPath(CurrentSlot);
        if (!WriteFile(path, data, debug)) return false;

        Debug.Log($"[세이브] {Label(debug)}저장 완료: {data.day}일차 / {data.money}G / 곡괭이 Lv{data.pickaxeLevel} / 클로 +{data.clawLevel}");
        return true;
    }

    //세이브가 없거나 읽을 수 없으면 null (호출한 쪽에서 새 게임으로 시작)
    public static PlayerData Load(bool debug = false)
    {
        if (!debug && CurrentSlot <= 0) return null;

        MigrateLegacySave();
        string path = debug ? DebugPath : SlotPath(CurrentSlot);
        if (!File.Exists(path)) return null;

        PlayerData data = ReadFile(path, debug);
        if (data != null)
        {
            Debug.Log($"[세이브] {Label(debug)}불러오기 완료: {data.day}일차 / {data.money}G / 곡괭이 Lv{data.pickaxeLevel} / 클로 +{data.clawLevel}");
        }
        return data;
    }

    // ───────── 슬롯 관리 (불러오기 화면) ─────────

    //저장된 슬롯 목록 (번호 순). 읽을 수 없는 파일은 건너뛴다.
    public static List<SaveSlotInfo> GetSlots()
    {
        MigrateLegacySave();
        List<SaveSlotInfo> slots = new List<SaveSlotInfo>();
        if (!Directory.Exists(FolderPath)) return slots;

        foreach (string path in Directory.GetFiles(FolderPath, $"{SlotPrefix}*{SlotExtension}"))
        {
            if (!TryParseSlotId(path, out int id)) continue;

            PlayerData data = ReadFile(path, false);
            if (data == null) continue;

            slots.Add(new SaveSlotInfo
            {
                Id = id,
                Name = data.saveName,
                Day = data.day,
                SavedAt = data.savedAtTicks > 0 ? new DateTime(data.savedAtTicks) : DateTime.MinValue,
            });
        }

        slots.Sort((a, b) => a.Id.CompareTo(b.Id));
        return slots;
    }

    //새 게임용 슬롯을 만들고(1일차 데이터를 바로 저장해 목록에 보이게 함) 지금 슬롯으로 정한다.
    //만든 슬롯의 데이터를 반환한다. 저장에 실패하면 지금 슬롯을 0으로 되돌리고 null을 반환한다.
    public static PlayerData CreateSlot(string name = "")
    {
        int id = NextSlotId();
        CurrentSlot = id;

        PlayerData data = new PlayerData { saveName = CleanName(id, name) };
        if (!Save(data))
        {
            CurrentSlot = 0;
            Debug.LogError($"[세이브] 새 슬롯 생성 실패: {GetDisplayName(id, data.saveName)}");
            return null;
        }
        Debug.Log($"[세이브] 새 슬롯 생성: {GetDisplayName(id, data.saveName)}");
        return data;
    }

    //슬롯 하나를 삭제한다 (불러오기 화면의 삭제 기능). 지금 슬롯이었다면 CurrentSlot을 0으로 되돌린다.
    public static bool DeleteSlot(int slot)
    {
        string path = SlotPath(slot);
        try
        {
            if (File.Exists(path + ".tmp")) File.Delete(path + ".tmp"); //저장 도중 꺼져 남은 임시 파일
            if (!File.Exists(path))
            {
                Debug.LogWarning($"[세이브] 삭제할 슬롯이 없습니다: 슬롯 {slot}");
                return false;
            }
            File.Delete(path);
        }
        catch (Exception e)
        {
            Debug.LogError($"[세이브] 슬롯 {slot} 삭제 실패: {e.Message}");
            return false;
        }

        if (CurrentSlot == slot) CurrentSlot = 0;
        Debug.Log($"[세이브] 슬롯 {slot} 삭제");
        return true;
    }

    //가장 최근에 저장한 슬롯 번호. 슬롯이 없으면 0. (에디터에서 게임 씬을 바로 실행했을 때 디버그 세션의 시작 데이터로 사용)
    public static int GetLatestSlotId()
    {
        int latest = 0;
        DateTime latestTime = DateTime.MinValue;
        foreach (SaveSlotInfo info in GetSlots())
        {
            if (latest == 0 || info.SavedAt > latestTime)
            {
                latest = info.Id;
                latestTime = info.SavedAt;
            }
        }
        return latest;
    }

    //비어 있는 가장 작은 슬롯 번호
    public static int NextSlotId()
    {
        MigrateLegacySave();
        int id = 1;
        while (File.Exists(SlotPath(id))) id++;
        return id;
    }

    // ───────── 내부 처리 ─────────

    static string CleanName(int slot, string name)
    {
        name = name == null ? "" : name.Trim();
        return name == GetDisplayName(slot, "") ? "" : name; //기본 이름과 같으면 저장하지 않음
    }

    static bool TryParseSlotId(string path, out int id)
    {
        string fileName = Path.GetFileNameWithoutExtension(path);
        return int.TryParse(fileName.Substring(SlotPrefix.Length), out id) && id > 0;
    }

    static bool WriteFile(string path, PlayerData data, bool debug)
    {
        string tempPath = path + ".tmp";
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(tempPath, JsonUtility.ToJson(data, true));
            if (File.Exists(path)) File.Replace(tempPath, path, null);
            else File.Move(tempPath, path);
            return true;
        }
        catch (Exception e)
        {
            Debug.LogError($"[세이브] {Label(debug)}저장 실패: {e.Message}");
            return false;
        }
    }

    static PlayerData ReadFile(string path, bool debug)
    {
        try
        {
            PlayerData data = JsonUtility.FromJson<PlayerData>(File.ReadAllText(path));
            if (data == null)
            {
                Debug.LogWarning($"[세이브] 세이브 파일이 비어 있습니다: {Path.GetFileName(path)}");
                return null;
            }
            if (data.version > PlayerData.CurrentVersion)
            {
                Debug.LogWarning($"[세이브] 더 새로운 버전({data.version})의 세이브입니다. 일부 값이 무시될 수 있습니다: {Path.GetFileName(path)}");
            }

            data.Sanitize();
            return data;
        }
        catch (Exception e)
        {
            Debug.LogError($"[세이브] {Label(debug)}불러오기 실패: {Path.GetFileName(path)} / {e.Message}");
            return null;
        }
    }

    //슬롯 방식 이전의 save.json이 있고 슬롯이 하나도 없으면, 그 파일을 슬롯 1로 옮긴다. (한 번만 일어난다)
    static void MigrateLegacySave()
    {
        string legacyPath = Path.Combine(Application.persistentDataPath, LegacyFileName);
        if (!File.Exists(legacyPath)) return;
        if (Directory.Exists(FolderPath) && Directory.GetFiles(FolderPath, $"{SlotPrefix}*{SlotExtension}").Length > 0) return;

        try
        {
            Directory.CreateDirectory(FolderPath);
            File.Move(legacyPath, SlotPath(1));
            Debug.Log("[세이브] 기존 save.json을 파일1 슬롯으로 옮겼습니다.");
        }
        catch (Exception e)
        {
            Debug.LogError($"[세이브] 기존 세이브 옮기기 실패: {e.Message}");
        }
    }
}
