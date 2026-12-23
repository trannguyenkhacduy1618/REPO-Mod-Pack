# R.E.P.O. Mod Pack (v4 - 16/12/2026)

Bộ mod R.E.P.O. dùng chung cho nhóm bạn (host + bạn bè), gồm mod tự làm **RepoQoL 3.8.0** và các mod tải trên mạng đã được cấu hình tối ưu, khóa fingerprint để vào phòng không bị kick.

- **Fingerprint bản v4:** `D7D93B9822B4` (10 thư mục plugin)
- **File cài đặt:** `dist/REPO_GuiBan_2026-12-16_v4.zip` (21.2 MB)
- **Hướng dẫn ngắn cho bạn bè:** file `HUONG_DAN.txt` nằm trong zip

## Có gì trong bản v4

| Mod | Vai trò |
|---|---|
| **RepoQoL 3.8.0** (tự làm) | Quái chết rơi 1 vật phẩm 100%; **chỉ shotgun x2 sát thương**, vũ khí khác giữ gốc; orb không phát nổ; vô hạn đạn/pin/stamina; chống quái spawn gần xe/phòng người chơi; 20 hộp cosmetic mỗi màn (ít nhất 4 UltraRare), token nhân theo cài đặt của host (host đặt bao nhiêu thì mọi người có mod nhận bấy nhiêu); thanh máu quái; **hiện vị trí cosmic box trên minimap + bản đồ lớn** (hình thoi theo độ hiếm); cả đội dùng chung buff nâng cấp với host; đã bỏ toàn bộ chữ ở góc trái màn hình |
| **AlwaysMap 1.5.2** | Minimap **góc dưới trái**, độ nét cao (render 512px, size 400), hiện quái / đồ loot / xe đẩy / đồng đội / tên + giá; F4 ẩn hiện, F5 chỉnh, M bản đồ lớn |
| **LateJoinSimple 1.0.6** | Vào giữa ván (chủ phòng bật/tắt bằng O); đã tắt HUD góc trái, F1 mở cài đặt |
| **MorePlayersSimple** | Giới hạn phòng (private 6 / public 20) |
| **MoreUIPanel** | Thư viện giao diện đi kèm LateJoinSimple |
| **NoOrbLimit 1.1.0** | Quái chết luôn rơi orb, không giới hạn |
| **MoreShopItems 4.3.2** | Shop nhiều đồ + thêm kệ |
| **NoItemSpawnLimit** | Bắt buộc cho MoreShopItems (đồ mua xếp được vào xe) |
| **REPOInfoKit 0.1.0** | Nâng cấp khởi đầu cấp 1 + hiện tiền; **thanh quái bên phải đã tắt mặc định** (F7 bật/tắt nếu muốn xem) |
| **InfiniteAmmo 1.2.0** | Súng không tốn đạn |
| **ShrinkCart 0.3.2** | Thu nhỏ đồ khi cho vào xe đẩy (host phải có; đã kèm sẵn trong pack) |
| **ScalerCore 1.1.1 / REPOConfig 1.2.7 / MenuLib 2.6.0** | Thư viện bắt buộc của ShrinkCart |

## Cài đặt (bạn bè)

> **Bản ngắn gọn nhất:** xem `HUONG_DAN_NHANH.txt` (có trong zip). Sau lần cài đầu, chỉ cần bấm đúp `CAP_NHAT.cmd` trong thư mục game để tự cập nhật.

1. Tắt game và tắt hẳn Steam.
2. Mở thư mục game (Steam > REPO > Quản lý > Duyệt file cục bộ).
3. Xóa 4 thứ nếu có: `BepInEx`, `winhttp.dll`, `doorstop_config.ini`, `.doorstop_version`.
4. Giải nén `REPO_GuiBan_2026-12-16_v4.zip` **thẳng** vào thư mục game (có `REPO.exe`), chọn "Extract here".

Kiểm tra khớp mod: mở `BepInEx/LogOutput.log`, tìm dòng `Content fingerprint: D7D93B9822B4`. Host và người chơi phải giống nhau.

## Cập nhật qua GitHub

Repo này được thiết kế để cập nhật nhanh bằng GitHub Releases.

### Cách 1: tự động (khuyên dùng)

```bat
tools\update_from_github.cmd -Repo "trannguyenkhacduy1618/REPO-Mod-Pack"
```

(hoặc `powershell -ExecutionPolicy Bypass -File tools\update_from_github.ps1 -Repo "trannguyenkhacduy1618/REPO-Mod-Pack"`)

Script sẽ tải bản zip mới nhất từ GitHub Releases, kiểm tra game đang không chạy, sao lưu bản cũ vào `_ModBackup_<thời gian>` rồi giải nén đè vào thư mục game.

### Cách 2: thủ công

Vào mục **Releases** của repo, tải file `REPO_GuiBan_*.zip` mới nhất rồi làm lại 4 bước cài đặt ở trên.

### Đăng repo lên GitHub lần đầu

Repo đã được `git init` + commit sẵn ở máy. Cần một GitHub token (quyền `repo`) hoặc dùng GitHub Desktop:

```bat
set GITHUB_TOKEN=ghp_...
tools\publish_github.cmd -RepoName "REPO-Mod-Pack"
```

Script tạo repo (nếu chưa có), tự điền đúng tên repo vào README/script update, push nhánh `main`, tạo Release `v4` và upload file zip.

Kiểm tra lại gói trước khi phát hành:

```bat
python tools\verify_pack.py
```

Build lại RepoQoL (cần cài game REPO bản Steam mặc định):

```bat
RepoQoL\build.cmd
```

## Phím tắt

| Phím | Chức năng |
|---|---|
| `F1` | Menu LateJoinSimple |
| `F2` | Chỉnh giao diện MoreUIPanel |
| `F4` | Ẩn/hiện minimap |
| `F5` | Chỉnh vị trí/kích thước minimap |
| `M` | Bản đồ lớn (có cosmic box + teleport) |
| `F6` | Menu RepoQoL (cửa sổ bên phải, không che minimap) |
| `F7` | Bật/tắt bảng quái bên phải (ai muốn xem thì xem, lưu riêng từng máy) |
| `O` | Chủ phòng mở/đóng phòng giữa ván |
| `B` | Mute âm thanh (phím gốc game) |

## Ghi chú kỹ thuật

- **Không tự bật game.** Các script trong repo không khởi chạy `REPO.exe`.
- RepoQoL tính fingerprint từ tên + tổng byte các thư mục trong `BepInEx/plugins`; vì vậy khi thêm/bớt/sửa file trong plugin phải đóng gói lại và cập nhật cả 2 phía.
- Cosmic box trên bản đồ: RepoQoL đọc instance `AlwaysMap.Plugin` qua reflection và vẽ đè lên minimap/bản đồ lớn bằng đúng phép chiếu của AlwaysMap (không patch vào DLL của AlwaysMap). Màu: trắng = Common, xanh lá = Uncommon, xanh dương = Rare, hồng tím = UltraRare.
- Đã tắt chữ góc trái: nút `REPO QoL`, bảng `TEAM`, HUD LateJoinSimple, legend của AlwaysMap; marker cosmetic trên màn hình chỉ vẽ khi hộp nằm trong tầm nhìn (không dán chữ ra mép màn hình).
- Minimap mặc định ở **góc dưới trái** (`Vertical position = 0.97`); muốn lên góc trên trái thì đổi thành `0.02` trong `configs/com.yanyan.repo.alwaysmap.cfg`.

## Cấu trúc repo

```
RepoQoL/            mã nguồn + csproj + build.cmd/build.ps1
configs/            toàn bộ config đang dùng (BepInEx + 10 mod)
tools/              đóng gói, kiểm tra gói, publish GitHub, update từ GitHub
dist/               zip phát hành cho bạn bè
HUONG_DAN.txt       hướng dẫn ngắn (bản trong zip)
VERSION.json        phiên bản + fingerprint
CHANGELOG.md        lịch sử thay đổi
```
