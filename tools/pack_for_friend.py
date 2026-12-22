from pathlib import Path
from zipfile import ZipFile, ZIP_DEFLATED
import hashlib
import os
import time

GAME = Path(r"C:\Program Files (x86)\Steam\steamapps\common\REPO")
BE = GAME / "BepInEx"
OUT = Path(r"C:\Users\MEGEN\WorkBuddy AI\2026-12-09-19-55-35\output")
OUT.mkdir(parents=True, exist_ok=True)
ZIP = OUT / "REPO_GuiBan_2026-12-16_v4.zip"
OVERRIDE_DLL = os.environ.get("REPOQOL_DLL")
CONFIG_DIR = Path(os.environ.get("REPO_CONFIG_DIR", str(BE / "config")))

DROPSTOP = [".doorstop_version", "doorstop_config.ini", "winhttp.dll"]
PLUGINS = [
    "AlwaysMap-1.5.2", "InfiniteAmmo-1.2.0", "LateJoinSimple", "MorePlayersSimple",
    "MoreShopItems_Updated-4.3.2", "MoreUIPanel", "NoItemSpawnLimit",
    "NoOrbLimit-1.1.0", "REPOInfoKit-0.1.0", "RepoQoL",
    "ShrinkCart-0.3.2", "ScalerCore-1.1.1", "REPOConfig-1.2.7", "MenuLib-2.6.0",
]
CFGS = [
    "BepInEx.cfg", "dev.repoqol.cfg", "com.yanyan.repo.alwaysmap.cfg",
    "trann.infokit.cfg",
    "com.reponoorblimit.host.cfg", "Jettcodey.MoreShopItems.cfg",
    "cn_xc.LateJoinSimple.cfg", "cn_xc.MoreUIPanel.cfg",
    "dyxc666.MorePlayersSimple.cfg", "HeroHanex.NoItemSpawnLimit.cfg",
]

QUICK_GUIDE = """============================================================
 HUONG DAN NHANH - REPO MOD PACK (v4, 18/12/2026)
============================================================
LAN DAU (hoac khi co ban moi):
  1. Tat game REPO va tat Steam.
  2. Mo thu muc game: Steam > REPO > chuot phai > Quan ly > Duyet file cuc bo
  3. Xoa 4 thu neu co: BepInEx, winhttp.dll, doorstop_config.ini, .doorstop_version
  4. Giai nen file REPO_GuiBan_2026-12-16_v4.zip THANG vao day (Extract here)
  5. Mo game. Xong.

LAN SAU (cap nhat tu dong, 1 nut):
  - Tat game, roi bam dup vao CAP_NHAT.cmd trong thu muc game.
  - No tu tai ban moi nhat tren GitHub va cai lai. Xong.

KIEM TRA NHANH:
  - Mo BepInEx\\LogOutput.log, tim dong: Content fingerprint: __FP__
  - Ca 2 ben phai giong nhau; khac thi cai lai zip moi nhat.

CO GI MOI:
  - 20 hop cosmetic moi man, it nhat 4 hop UltraRare, token nhan theo setting cua host (ai co mod cung nhan).
  - Da kem ShrinkCart 0.3.2 + ScalerCore + REPOConfig + MenuLib de choi chung voi ban be cai ShrinkCart (khong con bi kick).
  - Quai chet roi vat pham 100%, vat pham roi tren san (ca quai bay/tren tran).
  - Minimap goc duoi trai net cao (512px); cosmic box CHI hien tren minimap + ban do lon (M).
  - Ban nhe: giam do phan giai map xuong refresh 2fps va giam tan suat quet item/cart cua map (4s/lan) de het giat.
  - Thanh mau quai DA TAT mac dinh (F7 neu muon bat lai); shotgun ONE-SHOT ca Super Moon; vo han dan/pin (moi nguoi ke ca khong cai mod); drop 100%; orb khong no.
  - F6 mo menu RepoQoL; F7 bat/tat bang quai ben phai; F4 an/hien minimap; M ban do lon; F1 menu late join.
============================================================
"""

CAP_NHAT_CMD = """@echo off
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0CAP_NHAT.ps1"
"""

CAP_NHAT_PS1 = """$ErrorActionPreference = "Stop"
$repo = "trannguyenkhacduy1618/REPO-Mod-Pack"
$game = $PSScriptRoot
if (-not (Test-Path (Join-Path $game "REPO.exe"))) {
    $candidates = @("C:\\Program Files (x86)\\Steam\\steamapps\\common\\REPO", "C:\\Program Files\\Steam\\steamapps\\common\\REPO")
    $found = ""
    foreach ($c in $candidates) { if (Test-Path (Join-Path $c "REPO.exe")) { $found = $c; break } }
    if ($found -eq "") { throw "Khong thay REPO.exe. Hay dat file nay vao thu muc game REPO." }
    $game = $found
}
$proc = Get-Process -Name "REPO" -ErrorAction SilentlyContinue
if ($proc) { throw "REPO.exe dang chay. Hay tat game truoc khi cap nhat." }
Write-Host "Dang kiem tra ban moi tren GitHub..."
$headers = @{ "User-Agent" = "REPO-Mod-Pack-Updater" }
$release = Invoke-RestMethod -Uri "https://api.github.com/repos/$repo/releases/latest" -Headers $headers
$asset = $release.assets | Where-Object { $_.name -like "REPO_GuiBan_*.zip" } | Select-Object -First 1
if ($null -eq $asset) { throw "Khong tim thay file zip trong Release moi nhat." }
$tmp = Join-Path $env:TEMP ("REPO_Update_" + (Get-Date -Format "yyyyMMdd_HHmmss"))
New-Item -ItemType Directory -Force -Path $tmp | Out-Null
$zip = Join-Path $tmp $asset.name
Write-Host "Dang tai $($asset.name) ..."
Invoke-WebRequest -Uri $asset.browser_download_url -OutFile $zip -Headers $headers -UseBasicParsing
$backup = Join-Path $game ("_ModBackup_" + (Get-Date -Format "yyyyMMdd_HHmmss"))
New-Item -ItemType Directory -Force -Path $backup | Out-Null
foreach ($t in @("BepInEx", "winhttp.dll", "doorstop_config.ini", ".doorstop_version")) {
    $p = Join-Path $game $t
    if (Test-Path $p) { Move-Item -Path $p -Destination (Join-Path $backup $t) -Force }
}
Write-Host "Dang giai nen ban moi..."
Expand-Archive -Path $zip -DestinationPath $game -Force
Write-Host ""
Write-Host "CAP NHAT XONG! Mo game de choi."
Write-Host "Ban cu duoc sao luu tai: $backup"
Read-Host "Nhan Enter de dong"
"""

README = """============================================================
 R.E.P.O. - BO MOD DAY DU  (ban 16/12/2026 - v4)
============================================================

CACH CAI (3 buoc):
  1. TAT GAME va TAT STEAM (Steam phai tat han o khay he thong).
  2. Vao thu muc game:  Steam > REPO > chuot phai > Quan ly > Duyet file cuc bo
     Xoa 4 thu nay neu co:  BepInEx   winhttp.dll   doorstop_config.ini   .doorstop_version
     (Xoa sach BepInEx de khong con mod cu -> khong bi lech fingerprint.)
  3. Giai nen file zip NAY THANG VAO thu muc game (co REPO.exe).
     Chon "Extract here", khong tao thu muc con.

  Xong. Mo game la chay. Mod KHONG tu bat game.

------------------------------------------------------------
CO GI TRONG DAY (14 mod)
------------------------------------------------------------
  RepoQoL 3.9.0          (mod rieng)
                         - quai chet roi 1 vat pham 100%
                         - shotgun ONE-SHOT moi quai (ke ca Super Moon), vu khi khac goc
                         - orb khong phat no
                         - sung/tool khong ton pin, bat tu vo han, stamina vo han (moi nguoi duoc huong)
                         - chong quai spawn gan xe / trong phong nguoi choi
                         - 20 hop my pham moi man (it nhat 4 UltraRare), token nhan theo setting cua host
                         - thanh mau quai DA TAT mac dinh (F7 bat/tat bang quai ben phai neu muon)
                         - HIEN VI TRI COSMIC BOX CHI TREN MINI-MAP va BAN DO LON (M), khong marker tren man hinh
                           (hinh thoi: trang=Common, xanh la=Uncommon,
                            xanh duong=Rare, hong tim=UltraRare)
                         - ca doi dung chung buff/nang cap voi host (host tu dong chia)
                         - KHONG con chu goc trai man hinh (da tat nut REPO QoL,
                           bang TEAM, HUD LateJoin, legend cua map)
                         - F6 mo menu RepoQoL (cua so nam ben phai, khong che map)
  AlwaysMap 1.5.2        mini-map goc DUOI TRAI, do net cao (512px, size 400):
                         quai, DO/LOOT, xe day, dong doi, ten + gia tung mon.
                         F4 an/hien, F5 di chuyen/chinh, M ban do lon
                         (ban do lon cung co cosmic box + teleport)
  LateJoinSimple 1.0.6   vao giua van (chi chu phong can); F1 mo cai dat, O mo/dong phong
  MorePlayersSimple      gioi han nguoi choi (di kem LateJoinSimple)
  MoreUIPanel            thu vien giao dien (di kem LateJoinSimple)
  ShrinkCart 0.3.2       thu nho vat pham/vali khi cho vao xe day (host phai co -> da kem san)
  ScalerCore 1.1.1       thu vien scale bat buoc cua ShrinkCart
  REPOConfig 1.2.7       menu chinh config trong game (bat buoc cua ShrinkCart)
  MenuLib 2.6.0          thu vien UI bat buoc cua REPOConfig
  NoOrbLimit 1.1.0       quai chet luon roi orb, khong gioi han
  MoreShopItems 4.3.2    shop nhieu do + them ke
  REPOInfoKit 0.1.0      nang cap khoi dau cap 1 + hien tien
  InfiniteAmmo 1.2.0     sung khong ton dan
  NoItemSpawnLimit       bat buoc cho MoreShopItems (do mua duoc xep vao xe)

------------------------------------------------------------
PHIM TAT
------------------------------------------------------------
  F1  menu LateJoinSimple        F2  sua giao dien (MoreUIPanel)
  F4  an/hien mini-map           F5  di chuyen/chinh mini-map
  M   ban do lon (bam vao do de teleport)
  F6  menu RepoQoL (cosmetic map marker, chia buff doi, ...)
  F7  bat/tat bang quai ben phai (ai muon xem thi xem)
  B   mute am thanh (phim goc cua game)
  O   (chi chu phong) mo/dong phong cho nguoi vao giua van
  Giu Alt trai = hien chuot de bam nut

------------------------------------------------------------
NEU BI KICK / KHONG VAO DUOC
------------------------------------------------------------
  Mo file:  BepInEx\\LogOutput.log
  Tim dong: Content fingerprint: XXXXXXXXXXXX
  Chu phong va nguoi choi phai GIONG NHAU.
  Ban v4 nay co fingerprint: __FP__
  Khac nhau = 2 ben cai khac bo mod -> xoa sach BepInEx roi giai nen lai zip nay.

------------------------------------------------------------
MUON TAT MOD / CHINH MINI-MAP
------------------------------------------------------------
  Xoa thu muc tuong ung trong BepInEx\\plugins
  (vi du xoa RepoQoL la mat drop 100% / shotgun x2).
  Vi tri mini-map: BepInEx\\config\\com.yanyan.repo.alwaysmap.cfg
    Vertical position = 0.97  (goc duoi trai; doi 0.02 neu muon goc tren trai)
    Horizontal position = 0.01
    Map size = 400, Map render resolution = 512
============================================================
"""


def add_tree(z, src, arc):
    n = 0
    for p in sorted(src.rglob("*")):
        if p.is_file():
            if p.name == "RepoQoL.dll" and arc.endswith("/RepoQoL") and OVERRIDE_DLL and os.path.isfile(OVERRIDE_DLL):
                z.write(OVERRIDE_DLL, arc + "/RepoQoL.dll")
            else:
                z.write(p, arc + "/" + p.relative_to(src).as_posix())
            n += 1
    return n


def fingerprint():
    root = BE / "plugins"
    parts = []
    for d in sorted(root.iterdir(), key=lambda p: p.name):
        if d.is_dir():
            size = sum(f.stat().st_size for f in d.rglob("*") if f.is_file())
            if d.name == "RepoQoL" and OVERRIDE_DLL and os.path.isfile(OVERRIDE_DLL):
                old = d / "RepoQoL.dll"
                if old.is_file():
                    size = size - old.stat().st_size + os.path.getsize(OVERRIDE_DLL)
            parts.append(f"{d.name}:{size}")
    parts.sort()
    return hashlib.md5("|".join(parts).encode("utf-8")).hexdigest()[:12].upper(), parts


def main():
    fp, parts = fingerprint()
    print("host fingerprint:", fp)
    for p in parts:
        print("  ", p)
    total = 0
    with ZipFile(ZIP, "w", ZIP_DEFLATED, compresslevel=6) as z:
        for f in DROPSTOP:
            p = GAME / f
            if p.is_file():
                z.write(p, f)
                total += 1
            else:
                print("  ! missing root file:", f)

        for sub in ("core", "patchers"):
            total += add_tree(z, BE / sub, "BepInEx/" + sub)

        for name in PLUGINS:
            d = BE / "plugins" / name
            if not d.is_dir():
                print("  ! missing plugin folder:", name)
                continue
            total += add_tree(z, d, "BepInEx/plugins/" + name)

        for c in CFGS:
            p = CONFIG_DIR / c
            if p.is_file():
                z.write(p, "BepInEx/config/" + c)
                total += 1
            else:
                print("  ! missing cfg:", c)

        icons = CONFIG_DIR / "InfoKit"
        if icons.is_dir():
            total += add_tree(z, icons, "BepInEx/config/InfoKit")

        z.writestr("HUONG_DAN.txt", README.replace("__FP__", fp))
        z.writestr("HUONG_DAN_NHANH.txt", QUICK_GUIDE.replace("__FP__", fp))
        z.writestr("CAP_NHAT.cmd", CAP_NHAT_CMD)
        z.writestr("CAP_NHAT.ps1", CAP_NHAT_PS1)
        z.writestr("PHIEN_BAN.txt",
                   "REPO Gui Ban v4 (18/12/2026)\n"
                   "RepoQoL 3.9.0\n"
                   "Fingerprint: " + fp + "\n"
                   "Plugins: " + ", ".join(parts) + "\n")
        total += 5

    print("entries:", total)
    print("size MB: %.1f" % (ZIP.stat().st_size / 1048576))
    print("file:", ZIP)


if __name__ == "__main__":
    t = time.time()
    main()
    print("took %.1fs" % (time.time() - t))
