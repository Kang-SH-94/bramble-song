// 역할: 게임이 켜질 때 맨 먼저(설정·저장을 읽기 전에) 옛 이름(bramble-song) 저장 폴더의 파일을 새 폴더로 옮긴다.
// 붙이는 곳: 없음 (Unity가 시작할 때 저절로 부른다). 규칙은 Save/Logic/DataFolderMove.
// AfterAssembliesLoaded: GameSettings·SaveService가 읽는 BeforeSceneLoad보다 앞이라, 옮긴 옵션·저장을 그대로 읽는다.
using BrambleSong.Logic;
using UnityEngine;

namespace BrambleSong
{
    public static class DataFolderMoveHook
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterAssembliesLoaded)]
        private static void MoveOldSaves()
        {
            try
            {
                int copied = DataFolderMove.Run(Application.persistentDataPath);
                if (copied > 0) Debug.Log("옛 저장 폴더(bramble-song)에서 파일 " + copied + "개를 새 저장 폴더로 옮김");
            }
            catch (System.Exception e)
            {
                // 옮기기에 실패해도 게임은 켜져야 한다. 경고 한 번만(매 프레임 아님).
                Debug.LogWarning("옛 저장 폴더 옮기기 실패: " + e.Message);
            }
        }
    }
}
