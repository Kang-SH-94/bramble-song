// 역할: "테스터 버전"(TesterMode)을 켜고 끄는 Unity 메뉴와, 출시 빌드에 테스터용 기능이 새어 들어가지 않게 막는 검사.
// 붙이는 곳: 붙이지 않는다. 메뉴 "Bramble Song → 테스터 버전", 빌드할 때는 Unity가 스스로 부른다.
// 메뉴는 에디터에서 Play할 때만 바꾼다(끄고 Play하면 출시판처럼 보인다). 빌드는 메뉴와 상관없이 "공유용"이면 켜짐, "출시용"이면 꺼짐이다.
// 값은 EditorPrefs(이 PC의 에디터 설정)에 둔다: 프로젝트 파일이 안 바뀌어 GitHub Desktop 변경 목록에 뜨지 않는다.
using System;
using BrambleSong.Logic;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace BrambleSong.EditorTools
{
    [InitializeOnLoad]
    internal static class TesterSwitch
    {
        /// <summary>테스터용 코드를 넣는 컴파일 표시. ShareBuild의 공유용 빌드만 켠다.</summary>
        public const string Define = "LABI_TESTER";
        private const string MenuPath = "Bramble Song/테스터 버전 (Play할 때 시험용 키·테스트 메뉴)";
        private const string PrefKey = "BrambleSong.TesterMode";
        // SessionState: 빌드 도중 에디터 코드가 다시 읽혀도 남고, 에디터를 끄면 사라진다.
        private const string BuildingKey = "BrambleSong.BuildingTester";

        static TesterSwitch()
        {
            TesterMode.Set(EditorPrefs.GetBool(PrefKey, true));
            EditorApplication.delayCall += Mark; // 메뉴는 에디터가 다 열린 뒤에 있다
        }

        private static void Mark() { Menu.SetChecked(MenuPath, TesterMode.On); }

        [MenuItem(MenuPath)]
        private static void Toggle()
        {
            bool on = !TesterMode.On;
            EditorPrefs.SetBool(PrefKey, on);
            TesterMode.Set(on);
            Mark();
            Debug.Log(on ? "[테스터 버전] 켰어요. Play하면 시험용 키와 테스트 메뉴를 쓸 수 있어요."
                         : "[테스터 버전] 껐어요. Play하면 출시판처럼 시험용 기능이 모두 빠져요.");
        }

        // Play 도중에 바꾸면 이미 열린 화면과 어긋난다. Play를 멈춘 뒤에만 누를 수 있다.
        [MenuItem(MenuPath, true)]
        private static bool CanToggle()
        {
            Mark();
            return !EditorApplication.isPlayingOrWillChangePlaymode;
        }

        /// <summary>지금 만드는 빌드가 테스터용인지. ShareBuild가 빌드 앞뒤로 적는다.</summary>
        public static bool BuildingTester
        {
            get { return SessionState.GetBool(BuildingKey, false); }
            set { SessionState.SetBool(BuildingKey, value); }
        }

        /// <summary>프로젝트 설정(Player)의 컴파일 표시에 테스터 표시가 들어 있는지. 들어 있으면 모든 빌드에 켜진다.</summary>
        public static bool DefinedInProject()
        {
            var defines = PlayerSettings.GetScriptingDefineSymbols(NamedBuildTarget.Standalone).Split(';');
            return Array.Exists(defines, d => d.Trim() == Define);
        }
    }

    /// <summary>공유용이 아닌 빌드인데 테스터 표시가 켜져 있으면 빌드를 멈춘다.</summary>
    internal sealed class TesterBuildGuard : IPreprocessBuildWithReport
    {
        public int callbackOrder { get { return -100; } }

        public void OnPreprocessBuild(BuildReport report)
        {
            if (TesterSwitch.BuildingTester || !TesterSwitch.DefinedInProject()) return;
            throw new BuildFailedException("[테스터 버전] 테스터용 기능이 켜진 채라 빌드를 멈췄어요. "
                + "Edit(편집) → Project Settings(프로젝트 설정) → Player(플레이어) → Scripting Define Symbols(컴파일 표시)에서 "
                + TesterSwitch.Define + "를 지운 뒤 다시 만들어 주세요.");
        }
    }
}
