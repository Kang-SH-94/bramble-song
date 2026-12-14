// 역할: Unity 6.7 정적 변수 검사기(UAL0010/UAL0013)가 찾는 표시 [NoAutoStaticsCleanup]를 Logic 어셈블리 안에 둔다.
// 붙이는 곳: 없음. Logic 코드의 정적 표(괴물 표, 서식지 표 등)에 붙인다.
// 왜: Logic은 엔진 없는 어셈블리(noEngineReferences)라 Unity.Scripting.dll을 참조하지 못한다. 검사기는 이름(전체 이름)으로
//     표시를 찾으므로, 같은 이름의 표시를 이 어셈블리 안(internal)에 만들어 둔다. 게임 어셈블리에서는 보이지 않아(internal) 겹치지 않는다.
//     dotnet 규칙 테스트(Unity 없음)도 이 파일로 그대로 컴파일된다.
using System;

namespace Unity.Scripting.LifecycleManagement
{
    /// <summary>"이 정적 값은 Play 사이에 남아도 된다(또는 직접 되돌린다)"는 표시. 동작은 없다.</summary>
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct | AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Event, AllowMultiple = true)]
    internal sealed class NoAutoStaticsCleanupAttribute : Attribute
    {
    }
}
