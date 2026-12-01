# Đề xuất làm code dễ đọc hơn (chưa áp dụng)

Nguyên tắc đặt tên: **động từ + đối tượng**, đọc tên là biết hàm làm gì. Tiền tố `On` chỉ dùng
cho hàm *phản ứng* khi có chuyện xảy ra (như `OnClickPause`), không dùng cho lệnh.

## 1. Đổi tên hàm

Không hàm nào dưới đây được gán vào nút trong Inspector, nên đổi tên không làm đứt prefab.

| Lớp | Tên hiện tại | Tên đề xuất | Hàm thật sự làm gì |
|---|---|---|---|
| `GameManager` | `OnInit` | `GoToMainMenu` | Về menu chính |
| `GameManager` | `OnPause` | `PauseGame` | Mở popup Pause và dừng giờ |
| `GameManager` | `OnResume` | `ResumeGame` | Chơi tiếp |
| `GameManager` | `OnFinish` | `WinLevel` | Chuyển sang trạng thái thắng |
| `GameManager` | `OnLose` | `LoseLevel` | Chuyển sang trạng thái thua |
| `LevelManager` | `OnPlay` | `PlayNextLevel` | Vào level đang tới |
| `LevelManager` | `OnLoadLevel` | `BuildLevel` | Dựng bàn chơi và đặt lại đồng hồ |
| `LevelManager` | `OnDespawn` | `ClearLevel` | Dọn bàn chơi |
| `LevelManager` | `OnInit` | `ShowLevelScreen` | Mở HUD và đặt cá về điểm đầu |
| `LevelManager` | `OnReplay` | `ReplayLevel` | Chơi lại level |
| `LevelManager` | `OnWin` | `CompleteLevel` | Level vừa được thắng |
| `WinChest` | `Decide` | `RollForWin` | Quyết định lần thắng này có rương không |
| `WinChest` | `Keep` | `GrantToPlayer` | Đưa rương cho người chơi |
| `MenuPlayerProgress` | `GrantCompletionCoins` | `AddCoins` | Cộng xu (bể cá cũng dùng) |
| `GridMap` | `MarkCurrentCell` | `VisitCurrentCell` | Đánh dấu ô, cứu cá, cập nhật băng |
| `GridMap` | `RefreshFinish` | `UpdateFinishGate` | Mở cổng; đứng ở cổng mở thì thắng |
| `GridMap` | `UpdateRoute` | `TryExtendOrUndoRoute` | Đi thêm một ô hoặc lùi một ô |
| `GridMap` | `EnterTile` | `ActivateTileUnderShark` | Kích hoạt dòng chảy hoặc hang |
| `Gameplay` | `RefreshTutorial` | `RefreshLevelHud` | Cập nhật tên level, intro, số cá, đồng hồ |
| `UICanvas` | `OnInit` | `LinkChildPopups` | Nối popup con với màn cha |

## 2. Đổi tên lớp

| Hiện tại | Đề xuất | Lý do |
|---|---|---|
| `GameplayLifeWarning` | `GameplayConfirmPopup` | Nó còn là popup mua power-up, không chỉ cảnh báo tim |

Khi đổi, giữ nguyên file `.meta` để prefab không mất script.

## 3. Dọn code thừa

| Mục | Hiện trạng |
|---|---|
| `GameManager.OnPlay` | Không nơi nào gọi |
| `LevelManager.OnRestart` | Chỉ gọi lại `OnReplay`; dùng một tên là đủ |
| `AnimationControl/`, `CompareTag/`, `ScriptableObject/Character.cs` | Code mẫu, không prefab, scene hay asset nào dùng |
| `Pooling/` | Không prefab, scene hay code game nào dùng. Giữ lại nếu bạn định dùng pooling sau này |

## 4. Chú thích

Thêm vài dòng đầu file cho những lớp chưa có: `GameManager`, `LevelManager`, `LoadingManager`,
`UIManager`, `UICanvas`, `SoundManager`, `Gameplay`, `Win`, `Lose`, `Mainmenu`, `Player`,
`MenuCatalog`, `MenuPlayerProgress`.

## Cách làm cho an toàn

1. Commit code hiện tại trước, để có thể quay lại.
2. Đổi theo từng nhóm, compile sau mỗi nhóm.
3. Cập nhật [CodeGuide.md](CodeGuide.md) theo tên mới.
4. Chơi thử một vòng: vào level, thắng, thua, pause, về menu.
