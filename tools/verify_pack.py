"""Verify that dist zip matches VERSION.json and contains the expected config values."""
import hashlib
import json
import re
import sys
import zipfile
from collections import defaultdict
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]


def main():
    ver = json.loads((ROOT / "VERSION.json").read_text(encoding="utf-8"))
    zp = ROOT / "dist" / ver["zip"]
    if not zp.is_file():
        print("MISSING zip:", zp)
        return 1
    z = zipfile.ZipFile(zp)
    bad = z.testzip()
    if bad:
        print("CORRUPT entry:", bad)
        return 1
    sizes = defaultdict(int)
    for info in z.infolist():
        n = info.filename
        if n.startswith("BepInEx/plugins/"):
            p = n.split("/")
            if len(p) >= 3:
                sizes[p[2]] += info.file_size
    parts = sorted(f"{k}:{v}" for k, v in sizes.items())
    fp = hashlib.md5("|".join(parts).encode()).hexdigest()[:12].upper()
    print("zip fingerprint:", fp)
    print("VERSION.json   :", ver["fingerprint"])
    ok = fp == ver["fingerprint"] and len(parts) == ver["plugins"]
    if not ok:
        print("FINGERPRINT / PLUGIN COUNT MISMATCH")
        for p in parts:
            print("  ", p)
        return 1

    checks = [
        ("BepInEx/config/com.yanyan.repo.alwaysmap.cfg", {
            "Map render resolution": "512",
            "Map size": "320",
            "Vertical position": "0.97",
            "Horizontal position": "0.01",
            "Show marker legend": "false",
            "Show valuables": "true",
        }),
        ("BepInEx/config/dev.repoqol.cfg", {
            "Show settings button": "false",
            "Team loadout panel": "false",
            "Show cosmetic boxes on map": "true",
            "Show cosmetic box markers": "false",
            "Monster health bars (built-in)": "false",
            "Shotgun one-shot (all difficulties)": "true",
            "Team shares host upgrades (host)": "true",
            "Enemy drops a random item (host)": "false",
            "Drop chance %": "100",
        }),
        ("BepInEx/config/trann.infokit.cfg", {
            "Enabled": "false",
        }),
        ("BepInEx/config/cn_xc.LateJoinSimple.cfg", {
            "ShowHud": "false",
            "AllowLateJoin": "true",
        }),
    ]
    for cfg, wanted in checks:
        text = z.read(cfg).decode("utf-8-sig")
        for key, val in wanted.items():
            m = re.search(r"^" + re.escape(key) + r"\s*=\s*(.*?)\s*$", text, re.M)
            got = m.group(1) if m else None
            if got != val:
                print(f"CONFIG MISMATCH {cfg}: {key} = {got!r}, want {val!r}")
                ok = False
    if "HUONG_DAN.txt" not in z.namelist() or "PHIEN_BAN.txt" not in z.namelist():
        print("MISSING guide/version files in zip")
        ok = False
    print("entries:", len(z.namelist()), "| size MB: %.1f" % (zp.stat().st_size / 1048576))
    print("RESULT:", "OK" if ok else "FAILED")
    return 0 if ok else 1


if __name__ == "__main__":
    sys.exit(main())
