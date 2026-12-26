"""역할: 번역표 글이 그 글이 들어가는 칸 너비 안에 들어가는지 검사한다 (작업 규칙 10번 UI: 글자가 칸에 다 들어가야 한다).
글꼴의 글자 너비(12px 본문 글꼴)로 네 언어 글의 너비를 재서, 칸 너비(논리 픽셀, 가장 좁은 화면 기준)와 비교한다.
칸 너비는 Scripts/UI/Logic/MenuLayout.cs와 각 화면 코드의 값에서 왔다. 화면 배치를 바꾸면 아래 표도 같이 고친다.
여러 줄 칸은 (줄 수 × 너비 × 0.85)로 본다 (줄바꿈 때 남는 자리 몫). 자동 검사(font-check)에서 돈다."""
import fnmatch
import os
import sys

from fontTools.ttLib import TTFont

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
RES = os.path.join(ROOT, "Assets", "_Project", "Localization", "Resources")
COLUMN_FONT = {1: "ko", 2: "ko", 3: "ja", 4: "zh"}
LANG_NAME = {1: "ko", 2: "en", 3: "ja", 4: "zh"}
PX = 12  # 글꼴 격자 = 배율 1의 글자 크기

# 가장 좁은 논리 화면: 960×540 (1920×1080을 배율 2로) -> 옵션 판 720, 안쪽 700.
INNER = 860  # 옵션 창 880 - 안쪽 여백 20
TWO_COL_LABEL = (INNER - 370 - 14 - 12) // 2 - 12 - 54     # 조작 탭 오른쪽 목록 칸 이름 = 166 (KeyOptionsBoard: 그림 370, 키 판 54를 뺀다)
ONE_COL_LABEL = INNER * 11 // 20 - 6 - 8               # 다른 탭 칸 이름 = 459
TAB = INNER // 5 - 4 - 14                              # 탭 = 154 (탭 아이콘 8 + 틈 6)
CALM_SIDE = 196 - 20                               # 달래기 세로 칸 안쪽 = 176


LYRIC = 296                                        # 노래 가사 한 줄(StagePanel.DrawSong)


def multi(lines, width):
    return int(lines * width * 0.85)


# (키 앞부분 또는 정확한 키, 최대 너비). 위에서부터 처음 맞는 줄을 쓴다.
RULES = [
    # 무대 창 첫 안내(Village/Panels/StageBandSection.cs·StageBonusSection.cs): 가운데 쪽지 400(글 380), 두 액자 안쪽 198(배치 UI/Logic/BandTestLayout.cs, 공연 테스트 창과 같음),
    # 보너스 탭 소리 카드 116(굴림막대가 있으면 112), 할 수 있는 줄 글 = 584 - 100 - 122 = 362, 라비 고르기 오른쪽 칸 316 - 여백 = 290.
    ("band.guide.why", 380), ("band.guide.step_", 176), ("band.guide.step", 130), ("band.guide.mods", 198), ("band.guide.keys", 198), ("band.guide.speed", 198), ("band.guide.fill_hint", 230), ("band.guide.fill", 130), ("band.guide.seat_hint", 230),
    ("band.guide.next_seat", 230), 
    ("band.guide.how_text", 176 * 2), ("band.guide.get_none", 176 * 2), ("band.guide.get", 176), ("band.guide.get_mel", 198), ("band.guide.get_exp", 198),
    ("band.guide.no_bonus", 176 * 2), ("band.guide.bonus", 170), ("band.guide.mod.", 126),
    ("band.does.", 110), ("band.bonus.why", 550), ("band.bonus.none_yet", 110), ("band.bonus.mel", 130), ("band.bonus.new_song", 170), ("band.bonus.on", 112), ("band.bonus.seat", 96),
    ("band.bonus.", 560), ("band.combo.*.desc", 330),
    ("find.labi.does", 290), ("find.labi.earn", 290), ("find.labi.stage", 290), ("find.labi.on_stage", 290),
    # 찾기 창(UI/FinderScreen.cs, 배치 UI/Logic/FinderLayout.cs): 오른쪽 칸 252 - 여백 16 = 236, 순서 단추 128, 아래 단추 260.
    # 찾기 칸은 가장 좁은 화면 960에서 408 - 아이콘·지우기 46. 카드는 네 열(곡) 약 155, 다섯 열(라비) 약 122.
    ("find.song.title", 230), ("find.labi.title", 230), ("find.*.hint", 360), ("find.order.", 112), ("find.tab.", 100), ("find.languages.title", 224), ("find.languages", 90), ("find.new", 40), ("band.new_songs", 60),
    ("find.none", 600), ("find.key.", 130), ("find.clear", 130), ("find.mood.", 60), ("find.speed.", 80), ("find.length", 82),
    ("find.best", 236), ("find.labi.seat", 100), ("find.labi.", 220), ("find.sing.", 220), ("find.song.pick", 220),
    ("lang.name", 120),
    # 무대 창(Village/Panels/StagePanel.cs, 시안 mockups/stage-panel): 창 640 - 여백 20 - 굴림막대 16 = 내용 604.
    # 악단 탭: 오른쪽 공연 칸 196(안쪽 180), 왼쪽 400(곡 버튼 셋 = 125, 난이도 넷 = 93, 도전 다섯 = 73). 칸 크기를 바꾸면 여기도 고친다.
    ("band.help", 600), ("band.sec.seats", 380), ("band.sec.song", 360), ("band.change", 84), ("band.length.", 36), ("band.recent", 300), ("band.recent.pick", 170), ("band.seat.pick", 108), ("band.sec.mods", 360), ("band.sec.concert", 150),
    ("band.seat.", 108), ("band.song.", 121),
    ("band.diff.title", 300), ("band.diff.", 89), ("band.amount.", 89), ("band.keymode.title", 300), ("band.notespeed.title", 300), ("band.mod.none", 380), ("band.mod.line", 380), ("band.mod.title", 60), ("band.mod.", 70),
    ("band.concert.", 180), ("band.best.", 180), ("band.record.none", 180), ("band.reward.done1", 180), ("band.reward.done2", 180),
    ("band.reward.short", 180), ("band.reason.", 180), ("band.start", 165), ("band.preview", 165), ("band.style.preparing", 165),
    ("band.ranch.empty", 580), ("band.part.", 60),
    # 궁합 탭: 두 줄 카드 291(안쪽 275), 특별 궁합 이름 132 · 단서 440
    ("band.combo.found", 300), ("band.combo.list", 300), ("band.combo.active", 70), ("band.combo.desc", 275),
    ("band.special.found", 300), ("band.special.*.riddle", 440), ("band.special.done", 440), ("band.special.", 132),
    # 기록 탭
    ("band.weekly.title", 400), ("band.weekly.pick", 118), ("band.weekly.state_", 406), ("band.weekly.reward", 580), ("band.weekly.cond.", 580),
    ("band.records.title", 400), ("band.board.title", 400), ("band.board.empty", 580), ("band.board.score", 110), ("band.board.day", 120),
    # 연습 탭(PracticeSection): 칸 제목 셋(반쪽 칸 296, 노트 속도 칸 145), 곡 막대 아래 단추 한 줄, 옮기기 줄 이름 50, 아래 키 안내
    ("band.practice.step_song", 200), ("band.practice.step_part", 300), ("band.practice.step_speed", 145), ("band.practice.step_after", 280),
    ("band.practice.listen", 90), ("band.practice.from_mark", 60), ("band.practice.to_mark", 60), ("band.practice.whole", 90),
    ("band.practice.length", 200), ("band.practice.bar_help", multi(2, 585)), ("band.practice.no_notes", 585), ("band.practice.loading", 585),
    ("band.practice.from", 50), ("band.practice.to", 50),
    ("band.practice.again", 110), ("band.practice.once", 110), ("band.practice.calib_button", 90), ("band.practice.start", 150),
    ("band.practice.key_", 105),
    # 꾸미기 탭: 파트 줄 588(이름 70 · 누가 246 · 음색 버튼 120 · 오른쪽 스위치 120). 빠르기 버튼 다섯 = 약 114, 이름 뒤 " 150%" 자리를 빼서 72
    ("band.style.help", 600), ("band.style.on_short", 78), ("band.style.off", 78), ("band.style.seated", 116), ("band.style.house", 246),
    ("band.tone.", 116), ("band.style.title", 380), ("band.style.locked", 580), ("band.style.parts", 300), ("band.style.rendering", 580),
    ("game.title", (960 - 40) // 5),  # 타이틀 제목은 5배(60px) 글자: 논리 폭 960에서 양쪽 20씩 남긴다 (TitleScreen)
    ("menu.new_game_confirm", 940), ("menu.no_save", 940), ("pause.to_title_confirm", 940), ("pause.leave_confirm", multi(3, 320)), ("band.pause.hint", multi(4, 252)), ("band.pause.restart_confirm", multi(3, 320)), ("band.pause.leave_confirm", multi(3, 320)), ("band.pause.", 212), ("shepherd.pick.title", 320), ("shepherd.pick.male", 128), ("shepherd.pick.female", 128),
    # 저장 칸 고르기 화면(UI/SaveSlotScreen): 판 520 - 칸 여백 20 - 글 여백 16 = 484. 이름 줄은 오른쪽 저장 시각(16글자 ≈ 100) 자리를 뺀다.
    ("save.menu", 212), ("save.title_", 500), ("save.auto_note", 500), ("save.overwrite_confirm", 500), ("save.load_confirm", 500), ("save.menu_load", 212), ("save.done", 500), ("save.just_saved", 140), ("save.failed", 500),
    ("save.auto", 120), ("save.slot", 370), ("save.empty", 484), ("save.broken", 484), ("save.summary", 484), ("save.action_", 120),
    ("goal.head", 220), ("goal.", multi(3, 222)),
    ("help.menu", 196), ("help.title", 240), ("help.empty", 268), ("help.name.", 226),
    ("menu.", 196), ("pause.title", 240), ("pause.focus_lost", 290), ("pause.", 212),
    ("options.tab.", TAB - 8),
    ("options.title", 200),
    ("options.keys.reset", TWO_COL_LABEL), ("options.keys.group_", TWO_COL_LABEL), ("options.keys.notes.help", multi(2, INNER)), ("options.keys.count.note", multi(2, INNER)),
    ("options.keys.notes", 180), ("options.keys.count", 56), ("options.keys.rebind_prompt", 280),
    ("options.keys.", multi(2, INNER)), ("options.vsync_note", multi(2, INNER)), ("options.resolution_note", multi(2, 372)),
    ("options.audio_offset.note", multi(2, INNER)), ("options.note_hit.note", multi(2, INNER)), ("options.reset.note", multi(2, INNER)), ("options.lyricplace.note", multi(2, 372)), ("options.lyricplace.off", multi(2, INNER)), ("options.tutorial.note", multi(2, INNER)),
    ("options.audio_offset.help", multi(2, 372)), ("options.audio_offset.result", 380), ("options.audio_offset.apply", 100), ("options.audio_offset.keep", 100), ("options.audio_offset.same", 380), ("options.audio_offset.stop", 380),
    # 선택지 목록 창(UI/Logic/ChoiceListLayout.cs): 줄 글 372 - 굴림막대 14 - 여백. 설명은 두 줄 372.
    ("options.pick.now", 58), ("options.pick.monitor", 150), ("options.pick.cancel", 170), ("options.backdrop.note", multi(2, 372)),
    ("options.backdrop", 280), ("options.back", 90), ("options.on", 120), ("options.off", 120), ("options.window_mode.", 280),
    ("options.frame_limit.value", 120), ("options.volume.value", 120), ("options.audio_offset.value", 64), ("options.audio_offset.zero", 88), ("options.audio_offset.test", 88),
    ("options.", ONE_COL_LABEL),
    ("action.move", TWO_COL_LABEL), ("action.sneak", TWO_COL_LABEL), ("action.play", TWO_COL_LABEL), ("action.rhythm", TWO_COL_LABEL), ("action.call_song", TWO_COL_LABEL),
    *((k, TWO_COL_LABEL) for k in ("action.map", "action.party", "action.dex", "action.go_home", "action.ranch", "action.stage", "action.cabin", "action.journal", "action.music")),
    ("action.switch_instrument", TWO_COL_LABEL), ("action.interact", TWO_COL_LABEL), ("action.cheer", TWO_COL_LABEL), ("action.instrument", TWO_COL_LABEL),
    ("action.", 90),  # 키 안내 줄의 짧은 동작 글 (다섯 개가 한 줄에 들어가야 한다)
    ("ui.", multi(2, INNER)),
    ("tutorial.card_title", 400), ("tutorial.ok", 196), ("tutorial.start", 196), ("tutorial.skip", 196),
    # 도움말 카드(TutorialCardScreen): 창 560 - 여백 24씩 = 본문 512, 높이는 글을 재서 늘린다.
    # 쓰임 카드는 문장이 많아 길다. 카드 높이는 글을 재서 늘리므로 10줄까지 둔다.
    ("tutorial.once.companion", multi(12, 512)), ("tutorial.once.b_workshop", multi(12, 512)), ("tutorial.once.b_ranch", multi(12, 512)), ("tutorial.once.b_nursery", multi(12, 512)), ("tutorial.once.b_stage", multi(12, 512)), ("tutorial.once.b_cabin", multi(12, 512)), ("tutorial.once.cabin_rest", multi(12, 512)), ("tutorial.once.b_board", multi(12, 512)), ("tutorial.once.b_peddler", multi(12, 512)), ("tutorial.once.song", multi(10, 512)), ("tutorial.once.pole", multi(10, 512)), ("tutorial.once.hidden", multi(3, 512)),
    ("tutorial.once.", multi(6, 512)), ("tutorial.welcome", multi(6, 512)),
    ("tutorial.", multi(2, 380)),
    # 이야기 장면(StoryScreen): 창 600, 본문 여백 28씩 = 본문 544(낱말 줄바꿈 여유 4를 빼 540), 제목 한 줄, 버튼 200.
    # 본문은 CalcHeight로 재서 창을 늘리므로 여섯 줄까지 본다.
    ("story.title", 600 - 60), ("story.next", 196), ("story.begin", 196), ("story.continue", 196), ("story.skip", 120),
    ("story.film.", multi(2, 860)),  # 도입 장면 자막: 화면 아래 한두 줄(StoryFilmScreen.CaptionMaxW)
    ("story.", multi(6, 540)),
    ("credits.title", 600), ("credits.maker", 600), ("credits.line.", multi(2, 608)),
    # 마을 창 (Scripts/Village/Panels). 창 너비 640, 내용 종이 620, 굴려 보기 막대 16을 뺀 카드 너비 592 기준.
    # 칸 너비를 바꾸면 여기도 고친다. 버튼은 (버튼 너비 - 안쪽 여백 8).
    # 의뢰 게시판 창(RequestPanel): 카드 592 - 그림 칸 62 - 버튼 104 - 여백 8 = 글 칸 418, 진행 "8/8" 자리 40을 뺀 목표 글 378.
    ("village.board.give", 96 - 8), ("village.board.drop_confirm", 96 - 8), ("village.board.swap_help", 580), ("village.board.swap_used", 580), ("village.board.swap", 96 - 8),
    ("village.friend.intro", 584), ("village.friend.up_gift", 250), ("village.friend.up", 150), ("village.friend.value", 200), ("village.friend.next_gift", 200), ("village.friend.gift_all", 500), ("village.friend.story_", 282), ("village.friend.thanks", 330), ("village.friend.got_gift", 300), ("village.tab.friends", 200),
    ("village.board.empty", 572), ("village.board.done", 580), ("village.board.name", 254),
    ("request.giver.", 418), ("request.", 378),
    # 장터 창(PeddlerPanel): 카드 592 - 그림 칸 52 - 버튼 104 - 여백 8 = 글 칸 428.
    ("village.peddler.away", 572), ("village.peddler.help", 580), ("village.peddler.sold", 96), ("village.peddler.name", 254),
    ("village.peddler.", 428),
    # 수집 기록 탭: 카드 592 - 그림 칸 41 - 버튼 104 - 여백 8 = 439, 진행 "11/11" 자리 44를 뺀 이름 칸 395.
    ("milestone.", 395), ("village.board.all_claim", 180 - 8), ("village.board.claim", 96 - 8), ("village.board.claimed", 96), ("village.tab.requests", 300), ("village.tab.milestones", 300),
    # 마을 이웃 말풍선(VillageScreen.DrawBubble): 너비 240, 세 줄까지. 말 걸기 안내는 키 그림 칸 한 줄.
    ("neighbor.", multi(3, 240)), ("village.prompt.talk", 300),
    ("village.close_short", 80), ("village.close", 84 - 8), ("village.cost", 240),
    # 공방 악보 탭(SongSection): 카드 592 - 안쪽 여백 20 = 572, 버튼 84.
    # 마을 위 정보 줄(VillageTopBar): 재료 이름을 뺀 줄이 좁은 화면 960에서도 넘치지 않게 할 일 글은 짧게.
    ("village.hud.new_song", 170),
    ("village.song.write", 84 - 8), ("village.song.known", 200), ("village.song.", 572),
    ("village.workshop.craft", 84 - 8), ("village.workshop.flute", 420),
    ("village.workshop.needs_level", 420), ("village.workshop.grade", 420), ("village.workshop.range_next", 420), ("village.workshop.version_next", 200),
    # 목동 레벨(Progress/ShepherdLevelHud·ShepherdLevelScreen): 칸 이름 66, 레벨 업 판 글 236 - 44 = 192(두 줄),
    # 레벨 창 경험치 얻는 곳 이름 180·값 88, 레벨별 표 이름 314 - 62 - 70 = 182(한 줄 = 같은 레벨 둘을 " · "로 묶음).
    ("level.chip", 80), ("level.up.opened", multi(2, 192)), ("level.up", 192),
    ("level.unlock.", 182), ("level.window.level", 230), ("level.window.title", 600), ("level.window.close", 112),
    ("level.window.", 260), ("level.src.tame_value", 88), ("level.src.first_value", 88), ("level.src.concert_value", 88), ("level.src.", 180),
    # 지도 잠긴 카드(MapScreen.DrawLockedCard): 카드 460 - 조건 줄 여백 90 = 370, 진행 칸 "지금 Lv4" 60, "열 조건 2/3" 120.
    # 새 지도 창 지역 줄 아래 글(Habitat/RegionMapPanel): 가운데 판 314 - 줄 여백 36 - 점 자리 32 - 오른쪽 10 = 236, "내 위치" 몫을 빼 200.
    # 테마 칸 줄(186 - 여백 26 = 160), 지역 이야기 줄(정보 판 420 - 28 - 20 = 372, 두 줄)
    ("map.region.theme_met", 160), ("zone.*.story", multi(2, 372)),
    ("map.region.home_title", 294), ("map.region.home_sub", 294), ("map.region.home_confirm", 294), ("map.region.stay_", 294), ("map.region.here_sub", 294), ("map.region.home", 200),
    ("map.region.need.", 200), ("map.region.visited", 200), ("map.region.night_song", 110), ("map.region.not_visited", 200), ("map.region.unknown", 200),
    ("map.unlock.count", 120), ("map.unlock.level_now", 80), ("map.unlock.no_instrument", 120), ("map.unlock.opened", 900), ("map.unlock.cant_go", 900),
    ("map.unlock.", 370), ("zone.side.habitat_locked", 600),
    ("village.workshop.upgrade", 84 - 8), ("village.workshop.grade_max", 300),
    ("instrument.grade.", 90),
("village.shop.instruments", 580),
    # 아침 창(MorningReportWindow.cs): 왼쪽 칸 210, 오른쪽 칸 300(제목 270, 아래 글 두 줄 272)
    ("band.result.band", 180), ("village.report.ranch_title", 160), ("village.report.hatched_title", 180), ("village.report.gifts_title", 270),
    ("village.report.gifts_why", multi(2, 272)), ("village.report.bonus_", 130), ("village.report.bonus", 130), ("village.report.none", multi(4, 260)),
    # 목장 "일 맡기기" 탭(WorkSection.cs): 왼쪽 칸 안 카드 338(그림 자리 빼고 256), 오른쪽 칸 236(카드 글 158)
    ("ranch.work.energy_help", 590), ("ranch.work.energy_fill", 590), ("ranch.work.energy", 110), ("ranch.work.tab", 68), ("ranch.work.stations", 200), ("ranch.work.build_title", 200),
    ("ranch.work.slots", 320), ("ranch.work.next", 320), ("ranch.work.cost", 60), ("ranch.work.build", 58 - 8), ("ranch.work.short", 228),
    ("ranch.work.carry_what", 228), ("ranch.work.song_what", 228), ("ranch.work.makes", 228), ("ranch.work.store", 90),
    ("ranch.work.pick_hint", 216), ("ranch.work.pick", 216), ("ranch.work.none", multi(4, 216)), ("ranch.work.others", 216),
    ("ranch.work.skill", 74), ("ranch.work.companion", 158), ("ranch.work.here", 158), ("ranch.work.busy", 158), ("ranch.work.free", 158),
    ("ranch.work.st_", 185), ("ranch.work.", 110), ("village.reason.part", 580),
    ("village.ranch.companion_", 96 - 8), ("village.ranch.resting", 96 - 8),
    ("village.ranch.sell_confirm", 150 - 8), ("village.ranch.sell", 150 - 8),
    ("village.ranch.stats", 268), ("village.ranch.wants", 268), ("village.ranch.happy", 268),
    ("village.ranch.full_produce", 250), ("village.ranch.exp_gain", 90), ("village.ranch.grew", 240), ("village.ranch.header", 380), ("village.ranch.tonight", 150),
    ("village.ranch.income_day", 90), ("village.ranch.empty", 580),
    # 목장 저녁 연주 칸(RanchPanel.DrawSerenade): 제목 + 악기 버튼 셋(134, 아이콘 몫 14+12), 결과·설명은 온 줄(592 - 16).
    ("village.serenade.title", 96), ("village.serenade.button", 134 - 8 - 14 - 12),
    ("village.serenade.done", 576), ("village.serenade.help", 576),
    ("village.build", 170 - 8), ("village.upgrade", 170 - 8), ("village.nursery.breed", 150 - 8),
    ("village.nursery.help", 580), ("village.nursery.egg_row", 570), ("village.nursery.eggs", 580),
    ("village.reason.", 464),  # 이유 글은 온 줄(부화장 짝 카드가 가장 좁다: 592 - 128)
    # 옷장 화면(WardrobeSection.cs·WardrobeLayout.cs): 카드 112 - 14, 오른쪽 액자 안 254, 색 이름표 48(넘치면 GladeGui.Fit이 조금 줄인다), 사기 단추 164 - 36
    ("wardrobe.wearing", 90), ("wardrobe.owned", 98), ("wardrobe.set.", 98), ("wardrobe.about.", 254), ("wardrobe.item.", 254), ("wardrobe.lock.title", 254),
    ("wardrobe.part.", 60), ("wardrobe.color.", 80), ("wardrobe.msg.", 254), ("wardrobe.reset", 84 - 6), ("wardrobe.threads", 90), ("wardrobe.hint", 240),
    ("wardrobe.buy", 164 - 36), ("wardrobe.wear", 218), ("wardrobe.worn", 244), ("wardrobe.list", 238), ("wardrobe.look", 254), ("wardrobe.colors", 254), ("wardrobe.contents", 254),
    ("wardrobe.back", 120), ("wardrobe.open", 160), ("wardrobe.title", 220), ("wardrobe.cart", 254), ("wardrobe.toast.", 580),
    # 오두막 달밤 화면·상점 진열대(CabinRoomView·CabinShopView·CabinLayout): 달 안 280, 자고 나면 종이 198, 선반 표 144 - 14(단계 점 42 빼고), 액자 안 214
    ("cabin.day_time", 300), ("cabin.now", 35), ("cabin.left", 280), ("cabin.sleep_again", 270), ("cabin.sleep_note", 280), ("promise.soso.", 280), ("promise.narae.", 280), ("cabin.after", 190), ("cabin.no_produce", 198), ("cabin.leave", 120),
    # 달 아래 시간 보내기 종이: 오른쪽 안내 172, 확인 쪽지 276
    ("cabin.rest_skip", 276), ("cabin.rest_", 172),
    ("shop.shelf.", 200), ("shop.tag.", 80), ("shop.buy", 160), ("shop.short", 214), ("shop.note.", 500), ("shop.toast.", 580),
    ("village.cabin.sleep_confirm", 580), ("village.cabin.sleep", 580), ("village.cabin.dex", 580),
    ("village.cabin.", 576),
    ("village.tab.", 300),  # 탭은 글 너비에 맞춰 늘어난다
    ("village.level", 60),  # 괴물 카드 이름 옆 레벨
    ("village.now", 40), ("village.next", 40),
    ("building.ranch.effect.", 510), ("building.workshop.effect.", 510), ("building.nursery.effect.", 510),
    ("shop.section.", 576), ("shop.tier", 472), ("shop.state.", 136),  # 상점 갈래 제목·단계 이름·상태 글(버튼 96 + 40)
    ("item.", 472),  # 상점 카드 이름·설명 (카드 592 - 버튼 104 - 여백 16)
    # 부화장 고르기 카드 이름 칸 (+ " ★"): 괴물 이름만 (설명·능력은 도감 화면이 맞춘다)
    ("monster.mouse.name", 140),
    ("monster.fox.name", 140),
    ("monster.bird.name", 140),
    ("monster.bear.name", 140),
    ("monster.toad.name", 140),
    ("monster.bat.name", 140),
    ("monster.turtle.name", 140),
    ("monster.deer.name", 140),
    ("monster.wolf.name", 140),
    ("monster.boar.name", 140),
    ("monster.snake.name", 140),
    ("food.", 82 - 8 - 14 - 12),  # 먹이 버튼은 "아이콘 + 이름 + 값(한 자리)"
    # 달래기 창 (Scripts/Calming/CalmHud.cs): 노트 길 양옆 세로 칸 안쪽 너비 = SideWidth 196 - 20 = 176.
    # 칸 너비를 바꾸면 여기도 고친다.
    ("calm.help", multi(4, CALM_SIDE)), ("calm.ready_help", multi(4, CALM_SIDE)), ("calm.press_start", 38 * 4), ("calm.react.", 232 - 34), ("calm.countin", multi(4, CALM_SIDE)),
    # 장 양옆 유리관 게이지 이름(CalmCabinet.GaugeLabelWidth 48), 무대 스피커 이름 칸(42 - 테 2).
    ("calm.calm", 48), ("calm.alert", 48), ("calm.bpm", 40), ("calm.combo_label", 40),
    ("calm.combo", CALM_SIDE * 2 // 3), ("calm.harmony", CALM_SIDE),  # 콤보는 1.5배 글자
    ("calm.probe.", None),  # 악기 알아보기 창은 아래 가로 판 그대로
    ("mood.*.how", multi(2, CALM_SIDE)), ("mood.", CALM_SIDE),
    ("monster.*.name", CALM_SIDE * 11 // 12),  # 굵은 글자 몫
    ("instrument.*.name", CALM_SIDE),
]


def limit_for(key):
    for prefix, width in RULES:
        # "*"가 든 줄은 글자 무늬(예: monster.*.name)로 맞춘다.
        if "*" in prefix:
            if fnmatch.fnmatchcase(key, prefix):
                return width
        elif key == prefix or key.startswith(prefix):
            return width
    return None  # 다른 작업 줄기의 글은 그쪽 화면이 맞춘다


def main():
    fonts = {}
    for code in set(COLUMN_FONT.values()):
        f = TTFont(os.path.join(RES, "Fonts", "BodyFont-%s.ttf" % code))
        fonts[code] = (f.getBestCmap(), f["hmtx"], f["head"].unitsPerEm)

    def width(text, code):
        cmap, hmtx, upem = fonts[code]
        total = 0
        for ch in text:
            g = cmap.get(ord(ch))
            total += hmtx[g][0] if g else upem
        return total * PX / upem

    problems = []
    with open(os.path.join(RES, "Strings.txt"), encoding="utf-8") as f:
        for line in f:
            if line.startswith("#") or line.startswith("key\t"):
                continue
            cells = line.rstrip("\n").split("\t")
            if len(cells) < 2:
                continue
            key = cells[0]
            limit = limit_for(key)
            if limit is None:
                continue
            for col in (1, 2, 3, 4):
                text = cells[col] if col < len(cells) and cells[col] else (cells[2] if len(cells) > 2 else "")
                # 자리표시는 대략 키 이름·숫자 길이(4글자)로 본다
                sample = text.replace("\\n", "")
                for n in range(4):
                    sample = sample.replace("{%d}" % n, "0000")
                w = width(sample, COLUMN_FONT[col])
                if w > limit:
                    problems.append("%s (%s): %d > %d  %s" % (key, LANG_NAME[col], w, limit, text))
    # 노래 가사: 무대 창 미리 듣기 자리(왼쪽 칸 400 - 그림 76 - 여백 24 = 300)가 공연 화면보다 좁아 이것으로 잰다. 한 줄만 그려 넘치면 잘린다.
    with open(os.path.join(RES, "SongLyrics.txt"), encoding="utf-8") as f:
        for line in f:
            if line[0] in "#@\n":
                continue
            cells = line.rstrip("\n").split("\t")
            for col in (1, 2, 3, 4):
                w = width(cells[col], COLUMN_FONT[col])
                if w > LYRIC:
                    problems.append("가사 %s (%s): %d > %d  %s" % (cells[0], LANG_NAME[col], w, LYRIC, cells[col]))
    for p in problems:
        print("칸보다 긴 글:", p)
    sys.exit(1 if problems else 0)


if __name__ == "__main__":
    main()
