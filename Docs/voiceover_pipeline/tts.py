import asyncio, json, subprocess, re, os, edge_tts
FF = r"C:\Users\VICTUS\AppData\Roaming\Python\Python312\site-packages\imageio_ffmpeg\binaries\ffmpeg-win-x86_64-v9.0.2.exe"
VOICE = os.environ.get("VOICE", "en-US-ChristopherNeural")
segs = json.load(open("segments.json", encoding="utf-8-sig"))
os.makedirs("seg", exist_ok=True)

def dur(p):
    out = subprocess.run([FF, "-i", p], capture_output=True, text=True).stderr
    h, m, s = re.search(r"Duration: (\d+):(\d+):([\d.]+)", out).groups()
    return int(h)*3600 + int(m)*60 + float(s)

async def gen(i, s, rate):
    mp3 = f"seg/s{i:02d}.mp3"
    for attempt in range(6):
        try:
            await edge_tts.Communicate(s["text"], VOICE, rate=f"{rate:+d}%", pitch="-4Hz", connect_timeout=30, receive_timeout=90).save(mp3)
            break
        except Exception as e:
            print("retry", i, attempt, type(e).__name__, flush=True)
            await asyncio.sleep(3)
    else:
        raise RuntimeError("TTS failed")
    wav = f"seg/s{i:02d}.wav"
    # trim leading/trailing silence, 48k stereo
    subprocess.run([FF, "-y", "-loglevel", "error", "-i", mp3, "-af",
        "silenceremove=start_periods=1:start_threshold=-50dB,areverse,silenceremove=start_periods=1:start_threshold=-50dB,areverse",
        "-ar", "48000", "-ac", "2", wav], check=True)
    return wav, dur(wav)

async def main():
    for i, s in enumerate(segs):
        slot = s["end"] - s["start"]
        rate = -8
        while True:
            wav, d = await gen(i, s, rate)
            if d <= slot - 0.3 or rate >= 14:
                break
            rate += 4
        s["rate"], s["dur"], s["wav"] = rate, round(d, 2), wav
        print(i, s["scene"], f"slot={slot:.1f} dur={d:.2f} rate={rate}", "OVER" if d > slot else "")
    json.dump(segs, open("segments_timed.json", "w"), indent=1)
asyncio.run(main())
