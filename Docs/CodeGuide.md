# Hướng dẫn đọc code — A Mother's Ocean

Mỗi mục gồm: **Nói ngắn** (câu để giải thích cho người khác), **Luồng chạy** (hàm nào gọi hàm
nào) và **Chỉnh ở đâu**. Đường dẫn file tính từ `Assets/_Game/Scripts/`.

## Mục lục

1. [Bức tranh chung](#1-bức-tranh-chung)
2. [Mở game và chuyển màn](#2-mở-game-và-chuyển-màn)
3. [Popup và màn hình UI](#3-popup-và-màn-hình-ui)
4. [Level, map và độ khó](#4-level-map-và-độ-khó)
5. [Di chuyển và đường đã đi](#5-di-chuyển-và-đường-đã-đi)
6. [Các ô đặc biệt](#6-các-ô-đặc-biệt)
7. [Thắng level](#7-thắng-level)
8. [Đồng hồ, thua và tim](#8-đồng-hồ-thua-và-tim)
9. [Power-up](#9-power-up)
10. [Hướng dẫn và intro level khó](#10-hướng-dẫn-và-intro-level-khó)
11. [Menu, shop, skin](#11-menu-shop-skin)
12. [Rương quà](#12-rương-quà)
13. [Bể cá mập con](#13-bể-cá-mập-con)
14. [Hoàn thành tất cả level](#14-hoàn-thành-tất-cả-level)
15. [Âm thanh, rung, Settings và Pause](#15-âm-thanh-rung-settings-và-pause)
16. [Xử lý lỗi](#16-xử-lý-lỗi)
17. [Công cụ trong Editor](#17-công-cụ-trong-editor)
18. [Dữ liệu lưu trên máy](#18-dữ-liệu-lưu-trên-máy)
19. [Muốn sửa gì thì mở file nào](#19-muốn-sửa-gì-thì-mở-file-nào)

## 1. Bức tranh chung

**Nói ngắn:** game có vài "quản lý" duy nhất, mỗi cái lo một việc. Màn hình UI là prefab do
`UIManager` mở. Bàn chơi do `GridMap` dựng từ dữ liệu chữ trong `LevelData`.

| Quản lý | Lo việc gì | File |
|---|---|---|
| `GameManager` | Trạng thái game: menu, đang chơi, tạm dừng, thắng, thua | `Manager/GameManager.cs` |
| `LevelManager` | Level hiện tại, đồng hồ, thưởng khi thắng | `Manager/LevelManager.cs` |
| `LoadingManager` | Màn che loading khi chuyển cảnh | `Manager/LoadingManager.cs` |
| `UIManager` | Mở, đóng popup và nút Back | `UIManager/UIManager.cs` |
| `SoundManager` | Nhạc và tiếng động | `Manager/SoundManager.cs` |
| `ErrorHandler` | Bắt lỗi và báo cho người chơi | `Manager/ErrorHandler.cs` |

Gọi một quản lý bằng `TênLớp.Ins`, ví dụ `SoundManager.Ins` (xem `Singleton/Singleton.cs`).

| Thư mục | Nội dung |
|---|---|
| `Manager/` | Các quản lý và hằng số |
| `Map/` | Bàn chơi, ô, hiệu ứng trên bàn |
| `Player/` | Cá mẹ |
| `Camera/` | Camera, khung dọc, vùng an toàn |
| `UIManager/Panel/` | Popup và màn hình trong lúc chơi |
| `UIManager/Menu/` | Các trang ở menu chính |
| `ScriptableObject/` | Định nghĩa dữ liệu chỉnh trong Inspector |
| `MapAI/Editor/`, `Tool build map/Editor/` | Công cụ làm map, chỉ chạy trong Editor |

## 2. Mở game và chuyển màn

**Nói ngắn:** mở game thì vào menu. Mỗi lần chuyển cảnh, một màn che đóng lại, game chuẩn bị
phía sau rồi mở ra.

**Vào menu**
1. `GameManager.Start` gọi `GameManager.OnInit`.
2. `LoadingManager.LoadMainMenu` đóng màn che, mở `Mainmenu`.
3. `MenuVideoLoader` chờ video nền; quá lâu thì dùng ảnh tĩnh.
4. `LoadingManager.RevealScene` mở màn che và phát nhạc.

**Vào level**
1. `Mainmenu.OnClickPlay` gọi `LevelManager.OnPlay`.
2. `LoadingManager.LoadGameplay` đóng màn che.
3. `LevelManager.OnDespawn` dọn bàn cũ, `LevelManager.OnLoadLevel` dựng bàn mới.
4. `LevelManager.OnInit` gọi `GameManager.ShowGameplay` để mở HUD `Gameplay`.
5. `GridMap.PlayIntro` cho bàn chơi bung ra khi màn che mở.

**Chỉnh ở đâu:** tốc độ thanh loading và thời gian chờ video trên object `LoadingManager` trong
scene; hình tròn đóng mở ở `LoadingScreenFade`.

## 3. Popup và màn hình UI

**Nói ngắn:** mọi màn hình kế thừa `UICanvas`. Muốn mở màn nào thì gọi
`UIManager.Ins.OpenUI<TênMàn>()`.

- `UIManager.GetUI` tạo prefab ở lần đầu, những lần sau dùng lại.
- `UICanvas.Open` hiện màn và chạy animation mở; `UICanvas.CloseAnimated` đóng có animation.
- Nút Back của điện thoại gọi `BackKey` của màn trên cùng.
- Thêm màn mới: tạo lớp kế thừa `UICanvas`, tạo prefab, thêm vào `Ui Resources` của `UIManager`.

Hai thứ dùng chung: `PressableButton` (nút lún khi bấm) và `PopupDimFade` (nền tối hiện dần).

## 4. Level, map và độ khó

**Nói ngắn:** một level là vài hàng chữ, mỗi chữ là một ô, cộng với thời gian giới hạn.

| Ký tự | Ô |
|---|---|
| `.` | Ô trống |
| `S` / `F` | Điểm bắt đầu / cổng đích |
| `T` | Cá mập con |
| `1`–`9` | Cá con đóng băng, cần cứu đủ số cá khác |
| `X` | Đá |
| `O` | Xoáy nước (đổi chiều ống) |
| `\|` `-` | Ống một chiều thẳng |
| `A` `B` `C` `E` | Ống một chiều góc |
| `v` `>` `^` `<` | Dòng chảy |
| `a`–`d` / `w`–`z` | Cửa vào / cửa ra hang, cùng số thứ tự là một cặp |

- `LevelData` (`ScriptableObject/LevelData.cs`): hàng chữ, thời gian, có tặng rương không.
- `MapCode`: hỏi "ký tự này là ô gì".
- `GridMap.BuildMap` → `GridMap.BuildTile` → `MapPrefabSet.CreateTile`: biến chữ thành ô.
- `LevelDifficultyConfig`: level nào Easy, Hard, Super Hard; số xu và tỷ lệ rương từng mức.

**Chỉnh ở đâu:** asset trong `ScriptableObject/Map/` và `ScriptableObject/Data/`. Thêm level thì
thêm vào danh sách `Levels` của `LevelManager`.

## 5. Di chuyển và đường đã đi

**Nói ngắn:** người chơi vuốt, cá mẹ đi một ô nếu ô đó cho vào. Không được cắt qua đường đã
đi; vuốt ngược lại để lùi.

1. `GridMap.Update` → `GridMap.ReadMoveInput`.
2. `GridInputReader.ReadDirection` đổi cú vuốt thành hướng.
3. `GridMap.TryMove` hỏi `GridMap.BlockReason`: đá, đích còn khoá, cá đóng băng, ống sai chiều.
4. `GridMap.UpdateRoute` thêm ô vào đường đi, hoặc lùi bằng `GridMap.UndoLastRouteCell`.
5. `Player.MoveTo` cho cá bơi tới.
6. `GridMap.MarkCurrentCell` đánh dấu ô và cứu cá con nếu có.
7. `GridMap.RefreshFinish` mở cổng khi đủ cá; đứng ở cổng mở thì thắng.
8. `GridMap.EnterTile` kích hoạt dòng chảy hoặc hang.

Vệt bong bóng sau lưng cá là `PathWake` và `WakeLine`; ô đã đi tô mờ là `PathTrail`.

**Chỉnh ở đâu:** tốc độ bơi trên prefab `Player`; màu đường đi trên prefab `MapTemplate`.

## 6. Các ô đặc biệt

| Ô | Luật | Code chính |
|---|---|---|
| Đá | Chặn đường, phá được bằng búa | `BlockTile`, `GridMap.BreakBlock` |
| Ống một chiều | Chỉ qua theo chiều ống | `OneWayPath`, `GridMap.AllowsDirection` |
| Xoáy nước | Đi vào thì mọi ống đổi chiều | `RotateButton`, `GridMap.ActivateRotateButton` |
| Cá đóng băng | Tan khi đã cứu đủ cá khác, lùi lại thì đóng băng lại | `IceCover`, `GridMap.RefreshIce` |
| Dòng chảy | Cuốn cá đi tiếp; lùi thì tua lại cả đoạn | `ConveyorTile`, `GridMap.EnterConveyor` |
| Hang | Vào cửa này ra cửa kia | `TunnelTile`, `GridMap.EnterTunnel` |

`GridMap` là một lớp chia nhiều file theo chủ đề: `GridMap.Movement.cs`, `GridMap.Ice.cs`,
`GridMap.Tunnel.cs`, v.v.

## 7. Thắng level

**Nói ngắn:** tới cổng khi đã cứu hết cá, bàn chơi biến mất, màn Win hiện, bấm Claim để nhận
xu rồi sang level sau.

1. `GridMap.RefreshFinish` → `LevelManager.OnWin`.
2. `WinChest.Decide` quyết định có rương không.
3. `GameManager.OnFinish` → `GridMap.PlayWinTransition` → `GameManager.ShowWinResult` mở `Win`.
4. `Win.ShowReward` chạy intro; có rương thì `ChestReceiveEffect` chạy xong mới cho bấm.
5. `Win.OnClickNext` → `LevelManager.ClaimWinReward`: cộng xu, giữ rương, lưu tiến độ.
6. `Win.BeginPayout`, `WinCoinStream`: xu bay về ví.
7. `LevelManager.ContinueAfterWin`: level sau, hoặc màn hoàn thành.

Pháo hoa và tiếng nổ: `Win.PlayFireworks`.

## 8. Đồng hồ, thua và tim

**Nói ngắn:** đồng hồ chạy từ nước đi đầu tiên. Hết giờ thì thua; chơi lại tốn một tim; tim tự
hồi 10 phút một cái, kể cả khi tắt game.

**Thua**
1. `LevelManager.Update` trừ giờ; về 0 thì `GameManager.OnLose`.
2. `GridMap.PlayLoseTransition` → `Lose.Open` → `LoseMotion.Play`.
3. `Lose.OnClickReplay` trừ tim → `HeartBreak.Play` → `LevelManager.OnReplay`.

Hiệu ứng nền màn thua: `LoseAmbient`, `LoseTears`. Báo sắp hết giờ: `GameplayTimeWarning`.

**Tim:** `HeartRegen` lưu số tim và mốc giờ bắt đầu hồi. `MenuPlayerProgress.TrySpendLife` trừ
tim. Thời gian hồi là hằng số `SECONDS_PER_HEART` trong `HeartRegen`.

## 9. Power-up

**Nói ngắn:** có đóng băng thời gian (30 giây) và búa phá đá. Hết thì mời mua bằng xu.

- **Đóng băng:** `GameplayPowerUps.OnClickFreeze` → `LevelManager.CanActivateFreeze` →
  `GameplayPowerUps.PlayFreezeIntro` → `LevelManager.ActivateFreeze`.
- **Búa:** `GameplayPowerUps.OnClickHammer` → `LevelManager.BeginHammerSelection` → người chơi
  chạm một cục đá (`GridMap.ReadHammerInput`) → `GameplayPowerUps.PlayHammer` →
  `GridMap.BreakBlock`.
- **Hết vật phẩm:** `Gameplay.TryOfferPowerUp` → `GameplayLifeWarning.TryShowPowerUpPurchase`.

`GameplayLifeWarning` cũng là popup xác nhận chơi lại và về menu giữa màn.

## 10. Hướng dẫn và intro level khó

- **Tutorial trong màn:** `GameplayIntroPages.For` cho biết level nào có trang gì;
  `GameplayTutorial` chiếu bàn tay và ô cần nhìn. Level 1, 2, 3, 8, 9, 10.
- **How to Play:** nút TUTORIAL ở Settings và Pause mở `HowToPlay` 4 trang.
- **Level khó:** `Gameplay.StartLevelIntro` → `LevelIntroBanner.Play`; hiệu ứng ở `BannerWind`,
  `BannerAmbient`. Tutorial chạy sau khi banner tắt.

## 11. Menu, shop, skin

**Nói ngắn:** menu có 5 trang: quà, shop, nhà, skin, bể cá; bấm tab thì trang trượt ngang sang.

- `Mainmenu`: nút Play, xu, tim, và làm mới các trang.
- `MenuNavigationController`: đổi tab và trượt trang.
- `MenuCatalog` (asset): giá skin, power-up, tim, bảng rương.
- **Mua:** `MenuShopPage` kiểm tra đủ xu (thiếu thì `CoinShortageFeedback`) →
  `MenuPlayerProgress.TryBuyPowerUp` / `TryBuySkin` / `TryBuyLife` → `PurchaseRewardFlight`.
- **Skin:** `MenuSkinPage` → `MenuPlayerProgress.EquipSkin`; trong màn, `Player.ApplyEquippedSkin`
  mặc skin đó. Chấm đỏ báo skin mới: `MenuNewSkinBadge`.

## 12. Rương quà

**Nói ngắn:** rương có thể rơi khi thắng. Mở ở trang quà, nhận power-up hoặc tim, hiếm khi là
skin chưa có.

1. Rơi rương: `WinChest.Decide` (level càng khó tỷ lệ càng cao; trượt nhiều lần liên tiếp thì
   chắc chắn rơi).
2. Mở: `MenuGiftPage.OpenGift` → `ChestLootTable.Roll` → `MenuPlayerProgress.OpenChest`.
3. Phần thưởng được **lưu trước**, rồi mới chiếu `ChestOpenEffect`, nên tắt game giữa chừng
   không mất quà.

**Chỉnh ở đâu:** tỷ lệ rơi trong `LevelDifficultyConfig`; đồ trong rương ở `MenuCatalog`.

## 13. Bể cá mập con

**Nói ngắn:** cứ 10 level được một cá con, mỗi con cho 10 xu mỗi giờ, dồn tối đa 8 giờ.

- `BabyTank`: tính số cá và xu đang chờ. Đổi số ở các hằng số đầu file.
- `TankView`: hiện cá và nút Collect. `TankFish`: cá bơi. `TankCoinFlight`: xu bay.

## 14. Hoàn thành tất cả level

`LevelManager.AllLevelsCompleted` đúng khi số level đã thắng bằng số level hiện có. Khi đó
`AllClear` hiện sau lần Claim cuối và khi bấm Play; hiệu ứng ở `AllClearShow`. Bản cập nhật
thêm level thì người chơi tự được đi tiếp.

## 15. Âm thanh, rung, Settings và Pause

- Phát tiếng: `SoundManager.Ins.PlaySound(GameConstants.TÊN_TIẾNG)`. Thêm tiếng mới: thêm hằng
  trong `GameConstants` và thêm dòng cùng tên trong `Sound Entries` của `SoundManager`.
- Rung: `VibrationSettings.Vibrate` → `AndroidHaptics`.
- `OptionsPanel` chứa các nút chung; `Settings` (ở menu) và `Pause` (trong màn) kế thừa nó.
- Thoát app giữa màn: `GameManager.OnApplicationPause` tự mở Pause.

## 16. Xử lý lỗi

1. Code ném lỗi bằng `GameErrors.Create(GameError.X, "...")`.
2. `ErrorHandler` bắt, ghi file qua `ErrorLog`, mở popup `ErrorScreen`.
3. Bảng mã: [ErrorCodes.md](ErrorCodes.md).

## 17. Công cụ trong Editor

Menu `Tools > A Mother's Ocean`:

| Mục | Làm gì |
|---|---|
| Map Builder | Vẽ map bằng tay và lưu thành level (`MapBuilderWindow`) |
| AI Map Designer | Sinh và chấm độ khó map (`MapAiEditorWindow`, `MapAiGenerator`, `MapAiAnalyzer`) |
| Cheats | Đặt xu, đầy tim, reset level, reset đồ, thử lỗi |

Cách Map AI chấm điểm: [MapAiKnowledge.md](MapAiKnowledge.md).

## 18. Dữ liệu lưu trên máy

Tất cả lưu bằng `PlayerPrefs`.

| Khoá | Ý nghĩa |
|---|---|
| `CurrentLevel`, `CompletedLevels` | Level đang tới, level cao nhất đã thắng |
| `Coins` | Xu |
| `Lives`, `LivesRefillSinceUtc` | Tim và mốc giờ hồi |
| `PowerUp_<tên>` | Số power-up |
| `OwnedSkin_<id>`, `EquippedSkin`, `HasNewSkin` | Skin |
| `GiftChests`, `ChestMissStreak`, `ClaimedGiftLevel_<số>` | Rương |
| `TankBankedCoins`, `TankSinceUtc`, `TankCountedBabies`, `TankSeenBabies` | Bể cá |
| `MusicEnabled`, `SoundEnabled`, `VibrationEnabled` | Cài đặt |

## 19. Muốn sửa gì thì mở file nào

| Muốn sửa | Mở |
|---|---|
| Thời gian một level | Asset `Level_N` |
| Xu thưởng, tỷ lệ rương, level nào khó | `LevelDifficultyConfig` (asset) |
| Giá trong shop | `MenuCatalog` (asset) |
| Thời gian hồi tim | `HeartRegen` |
| Xu bể cá | `BabyTank` |
| Thời gian đóng băng | Hằng `FREEZE_DURATION` trong `GameplayPowerUps` |
| Chữ tutorial trong màn | `GameplayIntroPages` |
| Chữ How to Play | Prefab `HowToPlay` |
| Ảnh nền theo level | `LevelBackgroundSet` (asset) |
