# Changelog

## v4 - 16/12/2026

### RepoQoL 3.0.1 (kiểm tra chồng chéo trước khi phát hành)
- Bỏ toàn bộ chữ ở góc trái màn hình: nút `REPO QoL`, bảng `TEAM`, legend AlwaysMap, HUD LateJoinSimple.
- Menu RepoQoL mở bằng `F6` (hoạt động cả khi ẩn nút), cửa sổ chuyển sang bên phải, không che minimap.
- Thêm marker **cosmic box trên minimap và bản đồ lớn** của AlwaysMap (hình thoi theo độ hiếm, có nhãn trên bản đồ lớn).
- Marker cosmetic trên màn hình chỉ vẽ khi hộp ở trong tầm nhìn, không còn dán chữ ra mép màn hình.
- Sửa log ngắt kết nối bình thường không còn ghi mức Error.
- Sửa giá trị shotgun về x2 đúng yêu cầu (config cũ đang để x4).

### Config / tối ưu
- AlwaysMap: minimap góc trên trái (`Horizontal 0.01`, `Vertical 0.02`), render `512px`, size `400`, refresh `10`, tắt legend/hints, bật đầy đủ marker tài nguyên.
- LateJoinSimple: tắt HUD góc trái (`ShowHud=false`), tắt âm thanh/update check/boombox.
- RepoQoL: tắt fallback shop built-in (dùng MoreShopItems), tắt nút menu + bảng TEAM mặc định.
- NoItemSpawnLimit: giảm log xuống mức Warning.
- Kiểm tra lại: 10 plugin khớp fingerprint `4401FC5942A1`, shop + late join + vô hạn đạn + buff đội + cosmic box hoạt động đúng cấu hình.

### Công cụ
- Thêm repo GitHub-ready: source RepoQoL, configs, script đóng gói, publish và update từ GitHub Releases.
- Không có cơ chế tự động bật game.

### Rà soát chồng chéo (16/12/2026)
- Tắt patch súng built-in của RepoQoL (`Infinite ammo (guns)=false`) để không trùng InfiniteAmmo 1.2.0 (mod ngoài lo súng); RepoQoL vẫn lo pin tool/orb + stamina.
- REPOInfoKit: tắt `GunBatteryEnabled` (trùng InfiniteAmmo/RepoQoL) và `DamageBoost.ShopItem=false` (tránh đổi tên gói nâng cấp khi DamageBoost đang tắt).
- Drop vật phẩm của RepoQoL chỉ chọn item thật (`physicalItem`, không disabled, prefab hợp lệ, có ResourcePath) để không rơi item vô hình/không spawn được.
- Đã đối chiếu: MoreShopItems + NoItemSpawnLimit đúng cặp; NoOrbLimit (drop orb) + RepoQoL orb battery bổ trợ; cosmetic boxes spawn sau valuables nên không chiếm chỗ đồ; không còn mod trùng (EnemyDrops/MonsterHealthBars/SessionKit đã tắt).
- Fingerprint giữ nguyên: 4401FC5942A1.

### 16/12/2026 - Bật thanh quái bên phải
- REPOInfoKit EnemyBar: `Enabled=true`, `Corner=TopRight`, `ShowStats=false` (danh sách quái bên phải gọn: tên + thanh máu). RepoQoL built-in vẫn vẽ thanh máu trên đầu quái.
- Fingerprint giữ nguyên 4401FC5942A1.

## v4.1 - 18/12/2026 (RepoQoL 3.2.0)
- Cosmic boxes: 12 hộp/màn, kế hoạch đảm bảo >= 4 UltraRare; token nhận được x3.
- Fallback spawner: map/mod map thiếu cosmetic setups hoặc hết volume vẫn spawn đủ 12 hộp (dùng prefab vanilla 'Cosmetic World Object - Common/Uncommon/Rare/Ultra Rare' + ValuableVolume/LevelPoint).
- Fingerprint mới: 8590BC2C2144.

## 18/12/2026 - RepoQoL 3.3.0
- 20 hộp cosmetic mỗi màn, vẫn đảm bảo >= 4 UltraRare; mỗi hộp nhận 5 token.
- Thêm HUONG_DAN_NHANH.txt + CAP_NHAT.cmd/CAP_NHAT.ps1 (1 nút tự cập nhật từ GitHub Release) vào zip.
- Fingerprint giữ nguyên 8590BC2C2144.

### 18/12/2026 - Minimap ve goc duoi trai
- AlwaysMap `Vertical position = 0.97` (goc duoi trai), giu `Horizontal position = 0.01`, size 400, resolution 512.
- Fingerprint giu nguyen 8590BC2C2144.

## 18/12/2026 - RepoQoL 3.4.0
- Thêm phím F7 bật/tắt bảng quái bên phải (InfoKit EnemyBar) cho từng người chơi; trạng thái lưu vào config InfoKit từng máy; cũng có nút trong menu F6.
- Fingerprint mới: 99FC2BA80452.

## 18/12/2026 - RepoQoL 3.5.0 (fix drop vat pham)
- Vat pham roi tu quai duoc dat tren mat san (raycast xuong Default), lech ra khoi xac quai 0.55m, day nhe len tren de de thay; quai bay/tran nha khong con roi vao tran/tuong.
- Fingerprint moi: 561A668DF34C.

## 18/12/2026 - RepoQoL 3.6.0 (vo han dan cho ca nguoi khong cai mod)
- Them [9. Team buffs] Team infinite ammo/battery (host) = true: host giu moi ItemBattery luon 100% va dong bo RPC pin cho ca phong; khong can client cai mod van ban sung vo han (vi ban sung do host xu ly).
- Fingerprint moi: D7D93B9822B4.

## 18/12/2026 - RepoQoL 3.7.0
- Fix drop vat pham: quai chet roi dung tren san gan xac (ca quai bay / tren tran), khong ban vang vao tuong/hom; giam luc nem.
- Token multiplier do host dieu khien: host phat setting vao phong, client co RepoQoL nhan dung he so host dat (vd x20).
- Fingerprint moi: BC0318048E30.

## 20/12/2026 - RepoQoL 3.8.0 + tich hop ShrinkCart
- Tich hop ShrinkCart 0.3.2 + ScalerCore 1.1.1 + REPOConfig 1.2.7 + MenuLib 2.6.0 vao pack (14 plugin) de khong con xung dot/kick khi choi voi ban be cai ShrinkCart.
- Tat thanh mau mod mac dinh: InfoKit EnemyBar=false, RepoQoL built-in health bars=false (F7 van bat/tat duoc InfoKit bar).
- Cosmic box chi hien tren minimap + ban do lon (M); tat marker tren man hinh.
- Shotgun one-shot ca Super Moon (enemyKill + damage lon).
- Fix vat pham roi: raycast moi layer, bo qua collider quai/nguoi/vat the, spread quanh xac, tranh xep cung cho o mot so map.
- Fingerprint moi: E219467618D1.

## 21/12/2026 - Giam tai cho may yeu (giu map 512)
- Boxes per level 20 -> 12; tat Enemy drops random item (bat lai F6 neu can).
- AlwaysMap: giu Map render resolution=512, refresh 10->5, Map size 400->320, Show labels=false.
- MoreShopItems: Health-Packs 15->5, Upgrades 5->3, Orbs 5->2, Crystals 10->4, Drones/Trackers 5->2, Guns/Melee 5->3, Grenades/Mines/Launchers 5->2.
- ShrinkCart: scan interval 0.15-1 -> 0.5-2s; them cfg vao pack.
- Fingerprint giu nguyen E219467618D1.

### 21/12/2026 - Hoan tac giam tai mod
- Giu nguyen gameplay goc cua pack: Boxes per level=20, Enemy drops=true, MoreShopItems counts goc, ShrinkCart scan 0.15-1s, AlwaysMap refresh 10/size 400/labels=true, Map render resolution=512.
- Huong den may yeu: cau hinh Windows/vendor/NVIDIA + RAM.

## 22/12/2026 - RepoQoL 3.9.0: ban nhe cho AlwaysMap
- AlwaysMap Map refresh rate 10 -> 2 fps (giu Map render resolution=512, size 400, labels=true).
- RepoQoL 3.9.0 them throttle: AlwaysMap MapExtras.Scan (quet ItemAttributes/PhysGrabCart) va VanillaMapRenderer.Scan (quet MeshRenderer toan map) chi chay moi 4s/lan (config AlwaysMap scan interval (s)=4, chinh 2-15s).
- Cac config khac giu nguyen (20 hop, drop 100%, shop goc, ShrinkCart goc).
- Fingerprint moi: 1CBED7A692E3.
