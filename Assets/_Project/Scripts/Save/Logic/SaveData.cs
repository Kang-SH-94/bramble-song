// 역할: 저장 파일의 내용과 옛 형식을 새 형식으로 옮기는 규칙.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). 파일로 읽고 쓰는 일은 Unity 쪽 SaveService가 맡는다.
// 형식이 바뀌면 CurrentVersion을 올리고 Migrate에 옮기는 단계를 더한다. 옛 저장이 깨지면 안 된다 (작업 규칙 8번).
using System;
using System.Collections.Generic;

namespace BrambleSong.Logic
{
    [Serializable]
    public sealed class DexEntry
    {
        public string SpeciesId;
        public bool Caught;
        /// <summary>좋아하는 악기를 알아냈는지. 알아냈으면 다음부터 자동으로 골라진다.</summary>
        public bool KnowsInstrument;
        /// <summary>번역표 키 목록(단서).</summary>
        public List<string> HintKeys = new List<string>();
    }

    [Serializable]
    public sealed class EggData
    {
        public string SpeciesId;
        public int ParentA;
        public int ParentB;
        public int LaidDay;
    }

    [Serializable]
    public sealed class SaveData
    {
        public const int CurrentVersion = 1;

        public int Version = CurrentVersion;
        public int Day = 1;
        public int Coins = 12;
        public int NextMonsterId = 1;
        public int CompanionSlots = 1;
        public List<MonsterInstance> Ranch = new List<MonsterInstance>();
        public List<int> CompanionIds = new List<int>();
        public List<Instrument> OwnedInstruments = new List<Instrument> { Instrument.Flute };
        public bool HasSoftBoots;
        public bool HasMossCloak;
        public List<Facility> Facilities = new List<Facility>();
        public List<DexEntry> Dex = new List<DexEntry>();
        public List<EggData> Eggs = new List<EggData>();

        public DexEntry DexFor(string speciesId)
        {
            foreach (var d in Dex) if (d.SpeciesId == speciesId) return d;
            var e = new DexEntry { SpeciesId = speciesId };
            Dex.Add(e);
            return e;
        }

        public MonsterInstance FindMonster(int id)
        {
            foreach (var m in Ranch) if (m.Id == id) return m;
            return null;
        }

        /// <summary>괴물을 목장에서 빼고 동료 목록에서도 지운다(판매 등).</summary>
        public bool RemoveMonster(int id)
        {
            var m = FindMonster(id);
            if (m == null) return false;
            Ranch.Remove(m);
            CompanionIds.Remove(id);
            return true;
        }

        /// <summary>동료 고르기. 칸이 차 있으면 false.</summary>
        public bool ToggleCompanion(int id)
        {
            if (CompanionIds.Remove(id)) return true;
            if (CompanionIds.Count >= CompanionSlots || FindMonster(id) == null) return false;
            CompanionIds.Add(id);
            return true;
        }
    }

    public static class SaveMigrator
    {
        /// <summary>옛 버전 저장을 지금 형식으로 옮긴다. 지금보다 새 버전이면 건드리지 않고 false.</summary>
        public static bool Migrate(SaveData data)
        {
            if (data.Version > SaveData.CurrentVersion) return false;
            // 버전 1이 첫 형식이라 아직 옮길 단계가 없다. 형식이 바뀌면 여기에 if (data.Version == 1) { ...; data.Version = 2; } 를 더한다.
            if (data.Ranch == null) data.Ranch = new List<MonsterInstance>();
            if (data.CompanionIds == null) data.CompanionIds = new List<int>();
            if (data.OwnedInstruments == null || data.OwnedInstruments.Count == 0) data.OwnedInstruments = new List<Instrument> { Instrument.Flute };
            if (data.Facilities == null) data.Facilities = new List<Facility>();
            if (data.Dex == null) data.Dex = new List<DexEntry>();
            if (data.Eggs == null) data.Eggs = new List<EggData>();
            data.Version = SaveData.CurrentVersion;
            return true;
        }
    }
}
