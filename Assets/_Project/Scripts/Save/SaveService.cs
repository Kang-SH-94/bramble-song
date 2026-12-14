// 역할: 저장 파일 읽기·쓰기. 파일은 Application.persistentDataPath/save.json 하나.
// 붙이는 곳: 없음 (정적 도구). GameRoot가 시작할 때 Load, 바뀔 때마다 Store를 부른다.
// 읽을 때 SaveMigrator로 옛 형식을 지금 형식으로 옮긴다 (작업 규칙 8번). 깨진 파일은 save.broken.json으로 옮겨 두고 새로 시작한다.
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

        public static string SavePath { get { return PathOf("save.json"); } }

        public static SaveData Load()
        {
            try
            {
                // 바꿔 끼우기 전에 꺼져 임시 파일만 남았으면 그것을 쓴다(다 쓴 뒤에만 바꿔 끼우므로 내용은 온전하다).
                string tmp = PathOf("save.tmp");
                if (!File.Exists(SavePath) && File.Exists(tmp)) File.Move(tmp, SavePath);
                if (!File.Exists(SavePath)) return new SaveData();
                var data = JsonUtility.FromJson<SaveData>(File.ReadAllText(SavePath));
                if (data == null || !SaveMigrator.Migrate(data))
                {
                    Debug.LogWarning("[Save] 읽을 수 없는 저장 파일이라 새로 시작해요: " + SavePath);
                    Backup();
                    return new SaveData();
                }
                return data;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Save] 저장 파일을 읽다 오류가 나서 새로 시작해요: " + e.Message);
                Backup();
                return new SaveData();
            }
        }

        public static void Store(SaveData data)
        {
            try
            {
                // 쓰는 도중 꺼져도 옛 파일이 남게, 임시 파일에 쓴 뒤 바꿔 끼운다.
                string tmp = PathOf("save.tmp");
                File.WriteAllText(tmp, JsonUtility.ToJson(data));
                // 왜 Replace: 지운 뒤 옮기면 그 사이에 꺼질 때 저장 파일이 하나도 없다. Replace는 한 번에 바꿔 끼운다.
                if (File.Exists(SavePath)) File.Replace(tmp, SavePath, null);
                else File.Move(tmp, SavePath);
            }
            catch (Exception e)
            {
                Debug.LogError("[Save] 저장하지 못했어요: " + e.Message);
            }
        }

        public static void Delete()
        {
            if (File.Exists(SavePath)) File.Delete(SavePath);
            string tmp = PathOf("save.tmp");
            if (File.Exists(tmp)) File.Delete(tmp); // 새로 시작할 때 남은 임시 파일이 옛 저장으로 되살아나지 않게
        }

        private static void Backup()
        {
            try
            {
                if (File.Exists(SavePath)) File.Copy(SavePath, PathOf("save.broken.json"), true);
            }
            catch (Exception)
            {
                // 백업 실패는 게임 진행을 막지 않는다.
            }
        }
    }
}
