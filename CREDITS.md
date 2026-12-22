# 사용한 에셋

게임 제작: 악센트 (ACCENT)

| 이름 | 출처 | 라이선스 |
|---|---|---|
| Fusion Pixel Font 12px Proportional (2026.08.11) — 게임 글꼴(한·영·일·중). 필요한 글자만 남겨 `Localization/Resources/Fonts/BrambleFont-*.otf`로 씀 | https://github.com/TakWolf/fusion-pixel-font | SIL OFL 1.1 (`licenses/fonts/`) |
| └ 포함된 글꼴: Ark Pixel Font, Galmuri, Cubic 11 / JF Dot M+H 12 / M+ BITMAP | 위 글꼴 안에 포함 | OFL 1.1, 자유 이용 허락 (`licenses/fonts/`) |
| 도감·달래기 큰 라비 그림(초상) 31종 옆모습 — `Art/Portraits/Resources/RabiPortraits/`, 상황별 자세 그림(정면·경계·편안함·기쁨·노래) — `Art/Portraits/Resources/RabiPoses/`. 동화책 수채 그림체. 그림 생성 모델 FLUX.2 [klein] 4B(Black Forest Labs, Cloudflare Workers AI에서 실행)로 만든 뒤 배경을 지우고(rembg, isnet-general-use) 부위로 나눠 움직임을 붙임. AI로 만든 그림이다(Steam 출시 때 AI 사용 공개 항목에 적는다). 만든 글·설정 기록: 프로젝트 파일 `art-concepts/portraits-cute/*.json`(옛 판 `art-concepts/portraits-flux/`) | https://huggingface.co/black-forest-labs/FLUX.2-klein-4B | 모델 Apache 2.0 — 출력물 상업 이용 가능(모델 카드). 9B·dev 모델은 비상업 라이선스라 쓰지 않는다 |
| 새로 시작할 때 보이는 도입 장면 수채 그림 4장(밤하늘의 첫 자장가, 라비가 깨어나는 숲, 노래가 흩어지는 마을, 마을 입구 표지판) — `Art/Story/Resources/StoryFilm/`. 동화책 수채 그림체. 그림 생성 모델 FLUX.2 [klein] 4B(Black Forest Labs, Cloudflare Workers AI에서 실행), 1024×576. AI로 만든 그림이다(Steam 출시 때 AI 사용 공개 항목에 적는다). 만든 글·설정 기록: 프로젝트 파일 `art-concepts/story-intro/*.json` | https://huggingface.co/black-forest-labs/FLUX.2-klein-4B | 모델 Apache 2.0 — 출력물 상업 이용 가능(모델 카드) |
| **시험판 전용(출시판에 넣지 않음)** 도입 장면 영상 3개(밤하늘, 라비가 깨어나는 숲, 노래가 흩어지는 마을) — `DevMedia/StoryFilm/`. 위 도입 수채 그림을 클링(Kling) 4.5 미리보기 무료판으로 움직이게 하고, 약 두 배 느리게 늘리고 소리를 뺌. 화면에 클링 로고가 있다. 에디터와 개발 빌드에서만 나온다 | https://kling.ai | 무료판 결과물은 **상업 이용 불가**(https://kling.ai/docs/user-policy). 출시 전에 유료판으로 다시 만든 것으로 바꾼다 |
| 타이틀 로고 글꼴: Jua(한국어·영어), M PLUS Rounded 1c Bold(일본어), ZCOOL KuaiLe(중국어). 로고·부제에 쓰는 글자만 그림으로 그려 `Art/Title/Resources/TitleArt/`에 넣음(`tools/title/build_title_art.py`). 결과 창 제목·숫자·라비 이름에는 쓰는 글자만 남긴 글꼴 파일 `Localization/Resources/Fonts/RoundFont-ko|ja|zh.ttf`이 게임에 들어감(`tools/fonts/build_round_fonts.py`) | https://github.com/google/fonts (ofl/jua, ofl/mplusrounded1c, ofl/zcoolkuaile) | SIL OFL 1.1 (`licenses/fonts/jua-OFL.txt`, `mplus-OFL.txt`, `zcoolkuaile-OFL.txt`) |
| 플레이어 악기 녹음: 오카리나(피리), 민속 하프(하프) — `SoundSamples/ocarina/`, `SoundSamples/folkharp/`. 음 몇 개만 골라 잘라 16비트 모노 32000Hz로 바꿔 씀 | Versilian Community Sample Library (VCSL), https://github.com/sgossner/VCSL | CC0 1.0 (출처 표기 의무 없음) |
| 2단계 하프 음색 녹음(전자 피아노): Yamaha TX81Z "Piano 1" — `SoundSamples/epiano/`. 같은 방식으로 잘라 씀 | VCSL (Electrophones/TX81Z), https://github.com/sgossner/VCSL | CC0 1.0 |
| 공연곡 "새벽 질주"의 노래와 연주("새벽 끝까지", 한국어, 2분 52초) — `SongRecordings/dawn_rush_song.ogg`. AI 음악 도구 수노(Suno) v6.1로 2026-12-22에 만듦(프로 요금제를 결제한 뒤 만들고 내려받음). 가사는 우리가 씀. Steam 출시 때 AI 사용 공개 항목에 적을 것 | https://suno.com , 상업 이용 안내 https://help.suno.com/en/articles/13614785 | 유료 요금제로 만든 곡은 상업 이용 허락 |
| 공연곡 "마을 축제" 연주(1분 53초) — `SongRecordings/village_festival.ogg`, 마을 배경음악(그 곡의 9~83초를 이어 되풀이) — `SongRecordings/village_loop.ogg`. 우리가 쓴 곡(`BandScoreBook.VillageFair`)을 올려 AI 음악 도구 수노(Suno)로 2026-12-22에 만듦(프로 요금제를 결제한 뒤 만들고 내려받음). 앞 20초의 박을 우리 악보에 맞게 다듬음. Steam 출시 때 AI 사용 공개 항목에 적을 것 | https://suno.com , 상업 이용 안내 https://help.suno.com/en/articles/13614785 | 유료 요금제로 만든 곡은 상업 이용 허락 |
