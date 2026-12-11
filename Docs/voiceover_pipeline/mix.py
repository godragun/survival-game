import json, subprocess, os
FF = r"C:\Users\VICTUS\AppData\Roaming\Python\Python312\site-packages\imageio_ffmpeg\binaries\ffmpeg-win-x86_64-v9.0.2.exe"
SRC = r"C:\Users\VICTUS\Downloads\gamora team zeus .mp4"
OUT = r"..\\"
DUR = 402.1
segs = json.load(open("segments_timed.json"))

# 1) Voiceover-only WAV on the video timeline (fade edges to avoid clicks)
inputs, parts = [], []
for i, s in enumerate(segs):
    inputs += ["-i", s["wav"]]
    d = s["dur"]
    ms = int(s["start"] * 1000)
    parts.append(f"[{i}:a]afade=t=in:d=0.04,afade=t=out:st={max(d-0.12,0):.2f}:d=0.12,adelay={ms}|{ms}[v{i}]")
mix = "".join(f"[v{i}]" for i in range(len(segs)))
fc = ";".join(parts) + f";{mix}amix=inputs={len(segs)}:normalize=0,apad,atrim=0:{DUR},loudnorm=I=-16:TP=-1.5:LRA=7[vo]"
subprocess.run([FF, "-y", "-loglevel", "error", *inputs, "-filter_complex", fc, "-map", "[vo]",
                "-ar", "48000", "-ac", "2", "-c:a", "pcm_s16le", OUT + "LAST_SIGNAL_Voiceover.wav"], check=True)

# 2) Final mix: duck original game audio under narration (sidechain), keep peaks of SFX, normalise
fc2 = ("[1:a]aformat=channel_layouts=stereo,asplit=2[vo1][vo2];"
       "[0:a]aformat=channel_layouts=stereo,volume=0.9[game];"
       "[game][vo1]sidechaincompress=threshold=0.03:ratio=6:attack=40:release=450:makeup=1[duck];"
       "[duck][vo2]amix=inputs=2:normalize=0:weights='1 1.15',"
       "acompressor=threshold=0.35:ratio=2.5:attack=10:release=200,loudnorm=I=-14:TP=-1.0:LRA=9,alimiter=limit=0.95[a]")
subprocess.run([FF, "-y", "-loglevel", "error", "-i", SRC, "-i", OUT + "LAST_SIGNAL_Voiceover.wav",
                "-filter_complex", fc2, "-map", "0:v", "-map", "[a]",
                "-c:v", "copy", "-c:a", "aac", "-b:a", "320k", "-ar", "48000", "-movflags", "+faststart",
                OUT + "LAST_SIGNAL_Gameplay_With_Voiceover.mp4"], check=True)

# 3) SRT, split long lines into ~2 cues by sentence for readability
def ts(t):
    h = int(t // 3600); m = int(t % 3600 // 60); s = t % 60
    return f"{h:02d}:{m:02d}:{int(s):02d},{int(round((s-int(s))*1000)):03d}"
import re
cues = []
for s in segs:
    sent = re.split(r"(?<=[.!?])\s+", s["text"].strip())
    total = sum(len(x) for x in sent)
    t = s["start"]
    for x in sent:
        d = s["dur"] * len(x) / total
        cues.append((t, t + d, x)); t += d
with open(OUT + "LAST_SIGNAL_Subtitles.srt", "w", encoding="utf-8") as f:
    for n, (a, b, x) in enumerate(cues, 1):
        f.write(f"{n}\n{ts(a)} --> {ts(b)}\n{x}\n\n")
print("done", len(cues), "cues")
