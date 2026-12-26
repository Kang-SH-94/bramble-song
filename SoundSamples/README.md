# SoundSamples (악기 녹음 원본)

플레이어 악기 음을 만드는 무료 녹음(CC0, `hits`만 MIT)이다. Unity가 불러오지 않게 `Assets` 밖에 둔다.
`Bramble Song → 소리 다시 만들기` 때 `SampleLibrary.LoadFolder`가 읽어 악기 음 파일(`note.*`)을 만든다. 출처는 `CREDITS.md`.

- 파일 이름 = 녹음의 MIDI 높이(예: `74.pcm`). 16비트 작은 끝수 모노, 32000Hz, 머리글 없음.
- 녹음 묶음마다 음 이름 기준이 달라(C3=60, 한 옥타브 위 녹음) 이름은 소리에서 기본음을 재서 붙였다.
- 폴더: `ocarina`(1단계 피리), `folkharp`(1단계 하프), `epiano`(2단계 하프). 2단계 피리(전자 오르간)·3단계(부드러운 신스)는 코드 음색.
- `calls` 폴더만 다르다: 동물 울음 녹음이고 파일 이름 = 라비 종 id(예: `bison.pcm`). 다듬기(잡음 줄이기·높이 낮추기·짧은 메아리)가 끝난 소리이며, 있으면 `MonsterCallBook`이 합성 울음 대신 쓴다.
- `hits` 폴더도 이름으로 찾는다: 노래별 공연 타격음 녹음이고 라이선스는 MIT다. `kick`·`snare`는 새벽 질주, 나머지는 `BandHitClips`의 이름(북은 `jazzkick`처럼, 음은 `epiano_57`처럼 악기_MIDI 높이)이며 `SfxBook`이 `band.hit.…`로 만든다.
- 녹음을 바꾸면 `SoundBank.Version`을 올린다(안 올리면 Unity가 음 파일을 다시 만들지 않는다).
