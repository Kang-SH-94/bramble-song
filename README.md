# 라비 하모니 (Labi Harmony)

게임 속 생물은 룰라비스트(Lullabeast, 첫 자장가에서 태어난 짐승), 줄여서 라비(Labi)라고 부른다.

숨은 괴물에게 맞는 악기와 가락을 박자에 맞춰 연주해 달래고, 목장에서 키우는 2D 픽셀 게임.

- 기획서: [docs/game-design.md](docs/game-design.md)
- 참고한 게임: [docs/design-references.md](docs/design-references.md)
- 작업 규칙: [CLAUDE.md](CLAUDE.md)
- 나중에 할 일: [LATER.md](LATER.md), 사용한 에셋: [CREDITS.md](CREDITS.md)

## 여는 법

Unity Hub(유니티 허브)에서 `Add(추가) → Add project from disk(디스크에서 프로젝트 추가)`로 이 폴더를 고르고, 최신 Unity 6 버전으로 연다.

## 폴더 구조

```
Assets/_Project/
  Scripts/<기능>/        화면·입력·물리를 맡는 MonoBehaviour
  Scripts/<기능>/Logic/  엔진 없는 게임 규칙 (BrambleSong.Logic 어셈블리)
  Tests/EditMode/        규칙 테스트 (Unity Test Runner와 자동 검사에서 함께 돈다)
  Art/Source/            그림 원본(글자 격자). 메뉴 Bramble Song → 그림 만들기가 Art/Generated에 PNG·아틀라스를 만든다(git 제외)
  Prefabs/  Scenes/  Localization/
  Audio/                 소리 만들기 메뉴가 만드는 결과물(git에 안 올림)
tests/LogicTests/        Unity 없이 규칙 테스트를 돌리는 dotnet 프로젝트
tools/                   자동 검사 도구, tools/art/preview.py는 Unity 없이 그림 시안을 그린다
```

기능 폴더: `Core`(공통), `Monsters`(괴물), `Calming`(악기 알아보기·달래기·경계·사나운 괴물), `Ranch`(목장·먹이·번식·판매), `Save`(저장), `Audio`(소리 재생, 작곡·합성 코드).

## 라비 초상 (도감·달래기 큰 그림)

도감과 달래기 화면에는 게임 속 작은 그림과 따로 큰 라비 그림이 숨 쉬고 반응한다(`Scripts/Art/RabiPortrait.cs`, 움직임 규칙 `Scripts/Art/Logic/PortraitMotion.cs`).
그림은 아래 순서로 찾고, 없으면 다음 것을 쓴다. 그래서 그림 파일만 넣으면 바뀌고 코드는 고치지 않는다.

1. 고퀄 그림: `Assets/_Project/Art/Portraits/Resources/RabiPortraits/<종 id>/` 의 PNG(지금 것은 확장자를 `.bytes`로 바꾼 PNG: Unity가 그림 .meta를 다시 써 변경 목록에 뜨는 것을 막는다, `PortraitPngLoader`). 지금 31종 모두 들어 있다(FLUX.2 klein 4B로 만든 그림, 출처는 CREDITS.md). 외주·구매 그림으로 바꿀 때도 같은 자리에 같은 이름으로 넣는다. 상황별 자세 그림은 `RabiPoses/<종 id>/front|alert|relax|happy|sing.bytes`(옆모습과 같은 캔버스 한 장): 달래기 시작 전 경계, 깨끗한 대답 뒤 기쁨, 좋아하는 가락을 찾으면 노래, 도감은 편안함·누르면 정면(`PortraitPoseRules`). 없는 자세는 옆모습으로 그린다.
   - 매끈한 그림은 움직임 한 칸을 캔버스 높이/60 픽셀로 키운다(`PortraitMotion.MotionUnit`). 지금 캔버스는 320×256.
   - 파일 이름: `body`(꼭), `head`, `tail`, `ear`, `leg_front`, `leg_back`, 다른 모양 `head_blink`(감은 눈), `tail_alt`, `ear_alt`.
   - 모든 층은 같은 캔버스 크기(포토샵 레이어를 캔버스 그대로 내보내기), 오른쪽을 보게, 발이 캔버스 맨 아래에 닿게.
   - Unity에서 Texture Type(텍스처 종류)을 Sprite(스프라이트)로. 픽셀 그림이면 Filter Mode(필터) Point(포인트), 매끈한 그림이면 Bilinear(이중 선형)로 두면 칸에 꼭 맞게 키운다. 최대 1024px.
2. 픽셀 초상(임시본): 그림 원본 `Art/Source/Portraits/<종 id>.txt` 의 `portrait.<id>.<층>` 그림. 지금은 이끼양(`sheep`)만 있다.
3. 둘 다 없으면 게임 속 그림(`monster.<id>`)을 정수배로 키워 대기 2장과 달래기 몸짓 그림으로 움직인다.

종 id는 `Scripts/Monsters/Logic/MonsterSpec.cs`의 이름(예: `fox` 가시여우, `sheep` 이끼양). 끄려면 `PortraitMotion.Enabled`를 false로.

## 자동 검사

PR마다 GitHub Actions(깃허브 자동 실행)가 규칙 테스트와 `.meta` 짝 검사를 돌린다. 직접 돌리려면:

```
dotnet test tests/LogicTests/LogicTests.csproj
python3 tools/check_meta.py
```

## 소리

모든 음악·효과음은 `Scripts/Audio/Logic`의 코드로 작곡·합성한다(녹음·외부 곡 없음). Unity를 열면 소리 파일이 없을 때 스스로 만들고, 다시 만들려면 `Bramble Song → 소리 다시 만들기`를 누른다. Unity 없이 WAV로 뽑아 들어 보려면:

```
dotnet run -c Release --project tools/AudioPreview -- 출력폴더
```

