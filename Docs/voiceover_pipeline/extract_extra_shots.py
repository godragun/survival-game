"""Extract denser combat frames from the gameplay video into build/shots."""
from __future__ import annotations

import cv2
from pathlib import Path

VIDEO = Path(__file__).resolve().parent.parent / "LAST_SIGNAL_Gameplay_With_Voiceover.mp4"
OUT = Path(__file__).resolve().parent / "shots"

# Named outputs for the documentation galleries
NAMED = {
    # Quarantine zombie fight (47–61s)
    "zb_fight_05.jpg": 48.2,
    "zb_fight_06.jpg": 51.0,
    "zb_fight_07.jpg": 54.0,
    "zb_fight_08.jpg": 57.5,
    # Gate guardians (242–272s)
    "guard_fight_04.jpg": 248.0,
    "guard_fight_05.jpg": 255.0,
    "guard_fight_06.jpg": 265.0,
    # Dungeon infected (274–303s)
    "dung_zombie_04.jpg": 278.0,
    "dung_zombie_05.jpg": 286.0,
    "dung_zombie_06.jpg": 295.0,
    # Drakes / Hall of the Dead (303–333s)
    "drake_fight_04.jpg": 308.0,
    "drake_fight_05.jpg": 318.0,
    "drake_fight_06.jpg": 328.0,
    # Ancient Dragon Chamber (334–367s)
    "dragon_fight_06.jpg": 336.0,
    "dragon_fight_07.jpg": 342.0,
    "dragon_fight_08.jpg": 348.0,
    "dragon_fight_09.jpg": 354.0,
    "dragon_fight_10.jpg": 360.0,
}


def main() -> None:
    cap = cv2.VideoCapture(str(VIDEO))
    if not cap.isOpened():
        raise SystemExit(f"cannot open {VIDEO}")
    fps = cap.get(cv2.CAP_PROP_FPS) or 30.0
    n = int(cap.get(cv2.CAP_PROP_FRAME_COUNT))
    dur = n / fps
    print(f"video {VIDEO.name}: {dur:.1f}s @ {fps} fps")
    OUT.mkdir(parents=True, exist_ok=True)
    for name, t in NAMED.items():
        if t >= dur - 0.05:
            print("skip past end", name, t)
            continue
        cap.set(cv2.CAP_PROP_POS_MSEC, t * 1000.0)
        ok, frame = cap.read()
        if not ok:
            print("fail", name, t)
            continue
        path = OUT / name
        cv2.imwrite(str(path), frame, [int(cv2.IMWRITE_JPEG_QUALITY), 92])
        print("wrote", name, f"@{t}s", frame.shape[1], "x", frame.shape[0])
    cap.release()
    print("done")


if __name__ == "__main__":
    main()
