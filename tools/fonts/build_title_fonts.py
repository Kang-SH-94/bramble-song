"""역할: 메인 화면 메뉴 글(이어하기, 새로 시작 등)에 쓰는 명조 글꼴을 쓰는 글자만 남겨 만든다(로고와 같은 글꼴 갈래).
결과: Assets/_Project/Localization/Resources/Fonts/TitleFont-ko|ja|zh.ttf (영어는 ko 글꼴). LocFonts.TitleFor가 읽는다.
글꼴(모두 SIL OFL 1.1, licenses/fonts/): 한국어·영어 송명, 일본어 Shippori Mincho B1, 중국어 ZCOOL XiaoWei.
왜 글자를 골라 남기나: 통째로 넣으면 글꼴 하나가 2~15MB다(작업 규칙 1번 용량). 메뉴 글을 더하거나 고치면 다시 돌린다(check_fonts.py가 빠진 글자를 잡는다).
실행: python3 tools/fonts/build_title_fonts.py
"""
import re

import build_round_fonts as base

FONTS = {"ko": "songmyung/SongMyung-Regular.ttf", "ja": "shipporiminchob1/ShipporiMinchoB1-ExtraBold.ttf", "zh": "zcoolxiaowei/ZCOOLXiaoWei-Regular.ttf"}
KEYS = re.compile(r"^(menu\.(continue|new_game|options|credits|quit)|dev\.(songtest|bandtest)\.menu)$")

if __name__ == "__main__":
    base.build(FONTS, KEYS, " ", "TitleFont")
