import pathlib
import re
import shutil
import tarfile

src = pathlib.Path(
    r"C:\Users\VICTUS\Desktop\Gamoraa\My project\Assets\Art\Environment\IslandAssets\Island\URP\Island_2019.3.15_URP.unitypackage"
)
dest = pathlib.Path(r"C:\Users\VICTUS\Desktop\Gamoraa\My project\Assets\Art\Environment\IslandAssetsURP")
if dest.exists():
    shutil.rmtree(dest, ignore_errors=True)
dest.mkdir(parents=True, exist_ok=True)
tmp = dest / "_tmp"
if tmp.exists():
    shutil.rmtree(tmp, ignore_errors=True)
tmp.mkdir()
print("EXTRACTING Island URP", flush=True)
with tarfile.open(src, "r:gz") as tar:
    tar.extractall(tmp)
invalid = re.compile(r'[<>:"|?*]')
count = 0
for guid_dir in tmp.iterdir():
    if not guid_dir.is_dir():
        continue
    pf = guid_dir / "pathname"
    af = guid_dir / "asset"
    mf = guid_dir / "asset.meta"
    if not pf.exists() or not af.exists():
        continue
    rel = pf.read_text(encoding="utf-8", errors="ignore").strip().splitlines()[0].strip().replace("\\", "/")
    if rel.lower().startswith("assets/"):
        rel = rel[7:]
    parts = [invalid.sub("_", p).rstrip(". ") for p in rel.split("/") if p not in ("", ".", "..")]
    if not parts:
        continue
    out = dest.joinpath(*parts)
    try:
        out.parent.mkdir(parents=True, exist_ok=True)
        if out.exists() and out.is_dir():
            continue
        shutil.copy2(af, out)
        if mf.exists():
            shutil.copy2(mf, str(out) + ".meta")
        count += 1
    except Exception as e:
        print("SKIP", rel, e)
shutil.rmtree(tmp, ignore_errors=True)
print("DONE files", count, flush=True)
