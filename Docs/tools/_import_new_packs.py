import pathlib
import re
import shutil
import tarfile

packages = [
    (
        r"C:\Users\VICTUS\AppData\Roaming\Unity\Asset Store-5.x\Alstra Infinite\3D ModelsVehiclesSea\Boats - PolyPack.unitypackage",
        "BoatsPolyPack",
    ),
    (
        r"C:\Users\VICTUS\AppData\Roaming\Unity\Asset Store-5.x\Floreswa\3D ModelsCharactersAnimalsFish\Low Poly Fish.unitypackage",
        "LowPolyFish",
    ),
    (
        r"C:\Users\VICTUS\AppData\Roaming\Unity\Asset Store-5.x\Nick Veselov NVJOB\3D ModelsCharactersAnimals\Simple Boids Flocks of Birds Fish and Insects.unitypackage",
        "SimpleBoids",
    ),
    (
        r"C:\Users\VICTUS\AppData\Roaming\Unity\Asset Store-5.x\Lylek Games\3D ModelsEnvironments\Island Assets.unitypackage",
        "IslandAssets",
    ),
]

root = pathlib.Path(r"C:\Users\VICTUS\Desktop\Gamoraa\My project\Assets\Art\Environment")
root.mkdir(parents=True, exist_ok=True)
invalid = re.compile(r'[<>:"|?*]')

for pkg_path, folder_name in packages:
    dest = root / folder_name
    if dest.exists():
        shutil.rmtree(dest, ignore_errors=True)
    dest.mkdir(parents=True, exist_ok=True)
    tmp = dest / "_tmp_extract"
    if tmp.exists():
        shutil.rmtree(tmp, ignore_errors=True)
    tmp.mkdir(exist_ok=True)
    print("EXTRACTING", folder_name, flush=True)
    with tarfile.open(pkg_path, "r:gz") as tar:
        tar.extractall(tmp)
    count = 0
    skipped = 0
    for guid_dir in tmp.iterdir():
        if not guid_dir.is_dir():
            continue
        pathname_file = guid_dir / "pathname"
        asset_file = guid_dir / "asset"
        meta_file = guid_dir / "asset.meta"
        if not pathname_file.exists() or not asset_file.exists():
            continue
        rel = pathname_file.read_text(encoding="utf-8", errors="ignore").strip().splitlines()[0].strip().replace("\\", "/")
        if rel.lower().startswith("assets/"):
            rel = rel[7:]
        rel = rel.replace("\x00", "")
        parts = []
        for part in rel.split("/"):
            part = invalid.sub("_", part).rstrip(". ")
            if part in ("", ".", ".."):
                continue
            parts.append(part)
        if not parts:
            skipped += 1
            continue
        out_path = dest.joinpath(*parts)
        try:
            out_path.parent.mkdir(parents=True, exist_ok=True)
            if out_path.exists() and out_path.is_dir():
                skipped += 1
                continue
            shutil.copy2(asset_file, out_path)
            if meta_file.exists():
                shutil.copy2(meta_file, str(out_path) + ".meta")
            count += 1
        except Exception as e:
            skipped += 1
            print("SKIP", rel, "->", e)
    shutil.rmtree(tmp, ignore_errors=True)
    print(f"DONE {folder_name} files={count} skipped={skipped}", flush=True)

print("ALL DONE", flush=True)
