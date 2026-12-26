// 역할: 옵션 화면의 칸 하나 (이름, 지금 값 글자, ←→로 바꾸기, 누르면 하는 일, 흐린 칸의 이유).
// 붙이는 곳: 없음 (OptionsScreen이 탭마다 목록을 만든다).
using System;
using BrambleSong.Logic;

namespace BrambleSong.UI
{
    public sealed class OptionItem
    {
        public string LabelKey;
        /// <summary>값 글자를 만드는 함수. 값이 바뀔 때만 불러 ValueText에 담아 둔다.</summary>
        public Func<string> Value;
        /// <summary>←(-1) →(+1)로 값 바꾸기. 없으면 바꿀 수 없는 칸(버튼).</summary>
        public Action<int> Step;
        /// <summary>고르기(Enter, 클릭). 없으면 Step(+1)을 쓴다.</summary>
        public Action Activate;
        /// <summary>지금 바꿀 수 있는지. 없으면 늘 가능.</summary>
        public Func<bool> Enabled;
        /// <summary>흐린 칸을 골랐을 때 안내 칸에 보여 줄 이유(번역 키) (작업 규칙 10번: 바꿀 수 없는 항목은 이유를 적는다).</summary>
        public string DisabledNoteKey;
        /// <summary>이 칸을 골랐을 때 안내 칸에 늘 보여 줄 설명(번역 키). 없으면 비운다.</summary>
        public string NoteKey;
        /// <summary>값을 그 언어 글꼴로 그릴 때 (언어 고르기 칸). null이면 지금 언어.</summary>
        public Func<Language?> ValueLanguage;

        /// <summary>선택지가 셋 이상인 칸: 누르면(←→도) 이 목록 창을 띄우고, 창에서 "적용"할 때만 바뀐다. 켜고 끄기처럼 둘뿐이면 Step을 쓴다.</summary>
        public Func<ChoiceListSetup> List;
        /// <summary>0~100 막대로 보여 주는 칸(음량): 지금 값과 바꾸기. 막대를 누르거나 끌면 그 값으로 바로 간다.</summary>
        public Func<int> BarValue;
        public Action<int> SetBar;

        // 화면에 그릴 글자 (Refresh 때 만든다)
        public string LabelText = string.Empty;
        public string ValueText = string.Empty;

        public bool IsEnabled { get { return Enabled == null || Enabled(); } }
        public bool HasArrows { get { return Step != null; } }
    }
}
