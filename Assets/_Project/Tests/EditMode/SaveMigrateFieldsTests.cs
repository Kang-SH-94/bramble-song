// 역할: 저장 파일(SaveData)의 모든 목록 칸이 옛 저장·깨진 저장에서도 Migrate 뒤에 비어 있지 않은지(null 아님) 검사한다.
// 어디에 쓰나: EditMode 테스트(Unity 없이 dotnet에서도 돈다).
// 왜: 새 기능마다 저장 칸을 더하면서 Migrate에 "null이면 채우기"를 빠뜨리기 쉽다(작업 규칙 8번). 빠지면 옛 저장을 불러온 뒤
//     그 칸을 쓰는 순간 NullReferenceException으로 화면이 멈춘다. 이제 칸을 더하면 이 테스트가 자동으로 그 칸까지 본다.
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class SaveMigrateFieldsTests
    {
        [Test]
        public void EveryListFieldIsFilledAfterMigrate()
        {
            var save = new SaveData { Version = 1 };
            var fields = typeof(SaveData).GetFields(BindingFlags.Public | BindingFlags.Instance);
            // 옛 저장(그 칸이 없던 때)·손으로 고친 저장처럼 모든 목록 칸을 비운다.
            foreach (var f in fields)
                if (typeof(IList).IsAssignableFrom(f.FieldType)) f.SetValue(save, null);
            Assert.IsTrue(SaveMigrator.Migrate(save));
            var missing = new List<string>();
            foreach (var f in fields)
                if (typeof(IList).IsAssignableFrom(f.FieldType) && f.GetValue(save) == null) missing.Add(f.Name);
            Assert.IsEmpty(missing, "Migrate가 null을 채우지 않는 저장 칸: " + string.Join(", ", missing));
        }
    }
}
