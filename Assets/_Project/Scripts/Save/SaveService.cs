// 역할: 저장 파일 읽기·쓰기. 파일은 Application.persistentDataPath 아래, 칸마다 하나 (이름은 SaveSlotRules).
//   0번 자동 저장 칸(save.json): 중요한 일이 있을 때마다 GameRoot가 저절로 쓴다.
//   1~5번 직접 저장 칸: 일시정지 메뉴의 "저장하기"로 고른 칸에 쓴다.
// 붙이는 곳: 없음 (정적 도구). GameRoot가 시작할 때 Load, 바뀔 때마다 Store를 부른다.
// 읽을 때 SaveMigrator로 옛 형식을 지금 형식으로 옮긴다 (작업 규칙 8번). 깨진 파일은 *.broken.json으로 옮겨 두고 새로 시작한다.
using System;
using System.IO;
using BrambleSong.Logic;
using UnityEngine;

namespace BrambleSong
{
    public static class SaveService
    {
        private static string PathOf(string name)
        {
            return System.IO.Path.Combine(Application.persistentDataPath, name);
        }

        /// <summary>자동 저장 칸 파일 경로.</summary>
        public static string SavePath { get { return PathOf(SaveSlotRules.FileName(SaveSlotRules.AutoSlot)); } }

        public static string SlotPath(int slot)
        {
            return PathOf(SaveSlotRules.FileName(slot));
        }

        /// <summary>그 칸에 저장이 있는지 (쓰다 꺼져 임시 파일만 남은 경우도 있음으로 본다).</summary>
        public static bool Exists(int slot)
        {
            if (!SaveSlotRules.IsValid(slot)) return false;
            return File.Exists(SlotPath(slot)) || File.Exists(PathOf(SaveSlotRules.TempName(slot)));
        }

        /// <summary>어느 칸이든 저장이 하나라도 있는지 (타이틀의 "이어하기"를 켤지).</summary>
        public static bool AnyExists()
        {
            for (int i = 0; i < SaveSlotRules.TotalCount; i++) if (Exists(i)) return true;
            return false;
        }

        /// <summary>그 칸 파일을 마지막으로 쓴 때(이 PC 시각). 없으면 false.</summary>
        public static bool TryGetSavedTime(int slot, out DateTime time)
        {
            time = default(DateTime);
            if (!SaveSlotRules.IsValid(slot)) return false;
            string path = SlotPath(slot);
            if (!File.Exists(path)) path = PathOf(SaveSlotRules.TempName(slot));
            if (!File.Exists(path)) return false;
            try { time = File.GetLastWriteTime(path); return true; }
            catch (Exception) { return false; }
        }

        /// <summary>
        /// 불러오기 화면이 칸 내용을 보여 주려고 읽는다. 파일을 옮기거나 지우지 않는다(보기만).
        /// 없거나 읽을 수 없으면 null.
        /// </summary>
        public static SaveData Peek(int slot)
        {
            if (!SaveSlotRules.IsValid(slot)) return null;
            try
            {
                string path = SlotPath(slot);
                if (!File.Exists(path)) path = PathOf(SaveSlotRules.TempName(slot));
                if (!File.Exists(path)) return null;
                var data = JsonUtility.FromJson<SaveData>(File.ReadAllText(path));
                if (data == null || !SaveMigrator.Migrate(data)) return null;
                return data;
            }
            catch (Exception)
            {
                return null;
            }
        }

        /// <summary>자동 저장 칸을 읽는다.</summary>
        public static SaveData Load()
        {
            return Load(SaveSlotRules.AutoSlot);
        }

        public static SaveData Load(int slot)
        {
            if (!SaveSlotRules.IsValid(slot)) return new SaveData();
            string path = SlotPath(slot);
            try
            {
                // 바꿔 끼우기 전에 꺼져 임시 파일만 남았으면 그것을 쓴다(다 쓴 뒤에만 바꿔 끼우므로 내용은 온전하다).
                string tmp = PathOf(SaveSlotRules.TempName(slot));
                if (!File.Exists(path) && File.Exists(tmp)) File.Move(tmp, path);
                if (!File.Exists(path)) return new SaveData();
                var data = JsonUtility.FromJson<SaveData>(File.ReadAllText(path));
                if (data == null || !SaveMigrator.Migrate(data))
                {
                    Debug.LogWarning("[Save] 읽을 수 없는 저장 파일이라 새로 시작해요: " + path);
                    Backup(slot);
                    return new SaveData();
                }
                return data;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Save] 저장 파일을 읽다 오류가 나서 새로 시작해요: " + e.Message);
                Backup(slot);
                return new SaveData();
            }
        }

        /// <summary>자동 저장 칸에 쓴다.</summary>
        public static void Store(SaveData data)
        {
            Store(data, SaveSlotRules.AutoSlot);
        }

        /// <summary>그 칸에 쓴다. 잘 썼으면 true (직접 저장 화면이 "저장했어요"를 띄울지 정한다).</summary>
        public static bool Store(SaveData data, int slot)
        {
            if (!SaveSlotRules.IsValid(slot)) return false;
            try
            {
                string path = SlotPath(slot);
                // 쓰는 도중 꺼져도 옛 파일이 남게, 임시 파일에 쓴 뒤 바꿔 끼운다.
                string tmp = PathOf(SaveSlotRules.TempName(slot));
                File.WriteAllText(tmp, JsonUtility.ToJson(data));
                // 왜 Replace: 지운 뒤 옮기면 그 사이에 꺼질 때 저장 파일이 하나도 없다. Replace는 한 번에 바꿔 끼운다.
                if (File.Exists(path)) File.Replace(tmp, path, null);
                else File.Move(tmp, path);
                return true;
            }
            catch (Exception e)
            {
                Debug.LogError("[Save] 저장하지 못했어요: " + e.Message);
                return false;
            }
        }

        /// <summary>자동 저장 칸을 지운다 (새로 시작). 직접 저장한 칸은 남긴다.</summary>
        public static void Delete()
        {
            Delete(SaveSlotRules.AutoSlot);
        }

        public static void Delete(int slot)
        {
            if (!SaveSlotRules.IsValid(slot)) return;
            string path = SlotPath(slot);
            if (File.Exists(path)) File.Delete(path);
            string tmp = PathOf(SaveSlotRules.TempName(slot));
            if (File.Exists(tmp)) File.Delete(tmp); // 새로 시작할 때 남은 임시 파일이 옛 저장으로 되살아나지 않게
        }

        private static void Backup(int slot)
        {
            try
            {
                string path = SlotPath(slot);
                if (File.Exists(path)) File.Copy(path, PathOf(SaveSlotRules.BrokenName(slot)), true);
            }
            catch (Exception)
            {
                // 백업 실패는 게임 진행을 막지 않는다.
            }
        }
    }
}
