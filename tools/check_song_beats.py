#!/usr/bin/env python3
"""녹음 곡(SongRecordings)의 박이 악보와 처음부터 끝까지 맞는지 구간마다 잰다. 녹음 곡을 넣거나 바꾼 뒤 PC·클라우드에서 손으로 돌린다.

왜: "별보다 크게"는 앞부분만 보고 맞다고 여겨 넣었는데, 중간부터 박이 0.2초쯤 미끄러져 노트가 노래와 안 맞았다.
쓰는 법: python3 tools/check_song_beats.py [녹음 이름 일부]   (ffmpeg, numpy, scipy 필요. 자동 검사에는 넣지 않았다)
재는 법: 박 32개씩 묶어 소리가 새로 시작되는 세기를 한 박 길이로 접는다. 봉우리가 박 자리(0)나 반 박에서 벗어난 만큼이 어긋남이다.
"""
import re
import subprocess
import sys
from pathlib import Path

import numpy as np
import scipy.signal as ss

ROOT = Path(__file__).resolve().parent.parent
SCORES = ROOT / "Assets/_Project/Scripts/Village/Logic/BandScoreRecordedSongs.cs"
RATE = 24000
HOP = 48
BLOCK = 32
LIMIT_MS = 25  # 이보다 어긋나면 귀와 손에 느껴진다
CLEAR = 2.0  # 봉우리가 이보다 흐리면 북이 없는 조용한 구간이라 판단하지 않는다


def onset(sound, low, high):
    f, _, z = ss.stft(sound, RATE, nperseg=512, noverlap=512 - HOP)
    level = np.log1p(200 * np.abs(z[(f >= low) & (f < high)]))
    rise = np.maximum(0, level[:, 4:] - level[:, :-4]).mean(0)
    return np.r_[0, 0, rise, 0, 0]


def bar_times(name):
    """빠르기가 흔들리는 곡이면 악보에 적힌 마디 시각(초), 아니면 None. 표 이름은 녹음 이름에서 _song을 뺀 것 + BarSeconds."""
    table = "".join(w.capitalize() for w in name.replace("_song", "").split("_")) + "BarSeconds"
    for path in SCORES.parent.glob("BandScore*.cs"):
        found = re.search(r"double\[\] " + table + r"\s*=\s*\{([^}]*)\}", path.read_text(encoding="utf-8"))
        if found:
            return np.array([float(x) for x in re.findall(r"[\d.]+", found.group(1))])
    return None


def offsets(sound, bpm, bars=None):
    if bars is not None:
        bpm = 60 * 4 * (len(bars) - 1) / (bars[-1] - bars[0])
    beat = 60 / bpm
    size = int(beat * RATE / HOP)
    phase = np.arange(size) / size - 0.25
    curve = onset(sound, 160, 11000)
    total = int(len(sound) / RATE / beat) if bars is None else (len(bars) - 1) * 4
    for start in range(0, total - BLOCK + 1, BLOCK):
        beats = np.arange(start, start + BLOCK)
        # 박마다 시작 시각: 고른 곡은 박 번호 × 박 길이, 흔들리는 곡은 마디 시각 사이를 넷으로 나눈 자리
        begin = beats * beat if bars is None else np.interp(beats / 4, np.arange(len(bars)), bars)
        at = ((begin[:, None] + phase * beat) * RATE / HOP).astype(int)
        fold = np.where((at >= 0) & (at < len(curve)), curve[at.clip(0, len(curve) - 1)], 0).sum(0)
        peak = fold.argmax()
        off = (peak / size - 0.25 + 0.25) % 0.5 - 0.25  # 반 박 자리의 봉우리도 맞는 것으로 본다
        yield begin[0], off * beat * 1000, fold.max() / (np.median(fold) + 1e-9)


def main():
    only = sys.argv[1] if len(sys.argv) > 1 else ""
    songs = re.findall(r'RecordedSong\("(\w+)", "([^"]+)", ([\w.]+)', SCORES.read_text(encoding="utf-8"))
    bad = 0
    for name, title, bpm in songs:
        path = ROOT / "SongRecordings" / (name + ".ogg")
        if only not in name or not path.exists():
            continue
        raw = subprocess.run(["ffmpeg", "-v", "error", "-i", str(path), "-ac", "1", "-ar", str(RATE), "-f", "f32le", "-"],
                             check=True, capture_output=True).stdout
        bars = bar_times(name)
        rows = list(offsets(np.frombuffer(raw, dtype="<f4"), 0 if bars is not None else float(bpm), bars))
        wrong = [r for r in rows if r[2] >= CLEAR and abs(r[1]) > LIMIT_MS]
        quiet = [r for r in rows if r[2] < CLEAR]
        bad += len(wrong)
        print(f"{title}({name}): 구간 {len(rows)}개 중 어긋남 {len(wrong)}, 흐려서 못 잰 곳 {len(quiet)}")
        for at, off, clear in wrong + quiet:
            print(f"    {int(at // 60)}분 {int(at % 60)}초부터: {off:+.0f}ms, 또렷함 {clear:.1f}")
    return 1 if bad else 0


if __name__ == "__main__":
    sys.exit(main())
