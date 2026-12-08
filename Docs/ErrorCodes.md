# Bảng mã lỗi — A Mother's Ocean

Popup **OOPS!** hiện `Error code Exxx`. Tra mã đó trong bảng dưới.

| Nhóm | Ý nghĩa |
|---|---|
| E1xx | Level, map, tutorial, thao tác trên bàn chơi |
| E2xx | Màn hình và cách nối trong Unity |
| E3xx | Vật phẩm, skin, rương |
| E9xx | Lỗi thử nghiệm và lỗi bất ngờ |

Cột **Người chơi gặp** là điều dự kiến theo cách code chạy, chưa được thử từng lỗi.
Với mọi lỗi, nếu game bị kẹt thì bấm **MAIN MENU** trên popup.

## E1xx — Level, map, bàn chơi

| Mã | Lỗi | Khi nào xảy ra | Người chơi gặp | Cách sửa |
|---|---|---|---|---|
| E101 | Không có dữ liệu level kế tiếp | Bấm Play mà ô level đó trong `Level Manager > Levels` bị trống | Ở lại menu, không vào được level | Gán đủ `LevelData` vào danh sách Levels, không để ô trống |
| E102 | Dữ liệu level không hợp lệ | Mở một level không có trong danh sách | Bị đưa về menu | Kiểm tra danh sách Levels |
| E103 | Chưa gán Grid Map | `Level Manager > Level Map` bị trống | Bị đưa về menu, level nào cũng lỗi | Gán Grid Map trong scene |
| E104 | Chưa gán vật liệu lưới | Prefab GridMap thiếu Grid Material | Bị đưa về menu khi mở level | Gán Grid Material trên prefab GridMap |
| E105 | Thiếu ảnh nền | Đường dẫn trong `LevelBackgroundSet` không có ảnh trong `Resources` | Level không mở được | Thêm ảnh hoặc sửa đường dẫn |
| E106 | Thiếu cấu hình độ khó | `LevelDifficultyConfig` không có tier cho độ khó của level | Thắng xong không hiện được màn Win | Thêm đủ tier Easy, Hard, Super Hard |
| E111 | Loại tutorial không hợp lệ | Thêm loại focus mới mà code chưa xử lý | Tutorial không chạy | Bổ sung trường hợp đó trong `GridMap.Tutorial` |
| E112 | Tutorial thiếu cá con | Level 1 có trang tutorial về cá con nhưng map không có cá con (`T`) | Tutorial hoặc level bị kẹt | Thêm cá con vào map |
| E113 | Tutorial thiếu hang | Level 16 cần cửa vào `a`–`d` và cửa ra `w`–`z` | Tutorial hoặc level bị kẹt | Thêm cặp hang, hoặc đổi `GameplayIntroPages` |
| E114 | Tutorial thiếu ô cần chỉ | Level 2 cần đá; 3 cần ống một chiều và xoáy nước; 7 cần băng; 12 cần dòng chảy | Tutorial hoặc level bị kẹt | Thêm ô đó vào map, hoặc đổi `GameplayIntroPages`. Tên ô thiếu ghi trong log |
| E121 | Búa đập sai ô | Búa nhắm vào ô không còn là đá | Búa không phá được, nút power-up có thể kẹt | Lỗi code: xem lại `GridMap.PowerUps` |
| E122 | Chọn ô ngẫu nhiên từ danh sách rỗng | Hiệu ứng bong bóng gọi khi không còn ô phù hợp | Mất hiệu ứng, có thể kẹt nước đi | Lỗi code: xem lại `GridMap.Feedback` và `GridMap.Tunnel` |

## E2xx — Màn hình và cách nối trong Unity

| Mã | Lỗi | Khi nào xảy ra | Người chơi gặp | Cách sửa |
|---|---|---|---|---|
| E201 | Thiếu prefab Gameplay | `UIManager > Ui Resources` không có Gameplay | Bị đưa về menu | Thêm prefab Gameplay vào danh sách |
| E202 | Thiếu prefab Mainmenu | `UIManager > Ui Resources` không có Mainmenu | Kẹt ở màn loading; bấm CONTINUE vẫn kẹt | Thêm prefab Mainmenu vào danh sách |
| E203 | Chưa cấu hình trang menu | Bấm tab mà trang của tab đó chưa gán | Tab không mở | Gán đủ trang trong `MenuNavigationController` |
| E204 | Chưa cấu hình nút tab | Tab không có nút tương ứng | Menu lỗi khi chuyển tab | Gán đủ nút trong `MenuNavigationController` |
| E205 | Trùng manager | Scene có hai object cùng một loại manager | Lỗi ngay khi mở game | Xoá object bị trùng |

## E3xx — Vật phẩm, skin, rương

| Mã | Lỗi | Khi nào xảy ra | Người chơi gặp | Cách sửa |
|---|---|---|---|---|
| E301 | Power-up không có trong danh mục | `MenuCatalog` thiếu power-up đang được dùng | Không mua hoặc không hiện được vật phẩm | Thêm power-up vào `MenuCatalog` |
| E302 | Skin không có trong danh mục | Cá mẹ đang mặc skin, hoặc rương mở ra skin, mà `MenuCatalog` không còn | Level hoặc rương lỗi | Không xoá skin đã phát hành |
| E303 | Mặc skin chưa sở hữu | Code yêu cầu mặc skin người chơi chưa có | Skin không đổi | Lỗi code: xem lại `MenuSkinPage` |
| E304 | Skin đang mặc không còn trong menu | Trang Skin không tìm thấy skin đang mặc | Trang Skin lỗi | Giữ nguyên ID skin giữa các bản cập nhật |
| E305 | Mở rương khi không còn rương | Nút mở rương được bấm khi số rương là 0 | Không mở được | Lỗi code: xem lại `MenuGiftPage` |
| E306 | Bảng rương thiếu power-up | `ChestLoot` không tạo ra phần thưởng nào | Mở rương không có gì xảy ra | Thêm ít nhất một power-up vào bảng rương |

## E9xx — Lỗi thử nghiệm và lỗi bất ngờ

Các mã E901 trở đi gom theo **loại** lỗi, nên nhiều lỗi khác nhau có thể cùng mã.
Muốn biết chính xác, xem nội dung trong log.

| Mã | Lỗi | Thường là do | Cách tìm |
|---|---|---|---|
| E900 | Lỗi thử | Menu `Tools > A Mother's Ocean > Cheats > Throw Test Error` | Không cần sửa |
| E901 | Đối tượng rỗng hoặc đã bị huỷ | Thiếu tham chiếu, gọi object đã destroy, sai thứ tự khởi tạo | Dòng đầu của stack trace trong log |
| E902 | Vượt giới hạn danh sách | Chỉ số sai, mảng cấu hình ngắn hơn dự kiến | Stack trace, kiểm tra mảng trong Inspector |
| E903 | Không tìm thấy khoá | Tra một ô hoặc mục không có trong danh sách | Stack trace |
| E904 | Sai định dạng dữ liệu | Dữ liệu lưu trên máy bị hỏng, ví dụ giờ hồi tim hoặc bể cá | Xem `HeartRegen`, `BabyTank` |
| E905 | Đọc hoặc ghi file lỗi | Máy đầy dung lượng, không có quyền | Dung lượng máy |
| E906 | Chưa gán trong Inspector | Ô trong Inspector để trống, hoặc thiếu component | Tên field trong log |
| E999 | Lỗi khác | Loại lỗi chưa được xếp nhóm | Nội dung và stack trace |

Trên bản build điện thoại, một ô Inspector để trống thường báo **E901** thay vì E906.

## Lấy log từ người chơi

- Người chơi bấm **COPY DETAILS** rồi dán gửi cho bạn.
- Hoặc lấy file `error-log.txt` trong thư mục dữ liệu của game. Trên Android thường là
  `Android/data/<tên gói>/files/`. Trong Editor, đường dẫn được in ra Console khi chạy
  Throw Test Error.
- Mỗi mục gồm giờ UTC, mã lỗi, phiên bản game, máy, hệ điều hành, level đang lưu, trạng thái
  game, nội dung lỗi và stack trace.

Các lỗi làm app văng hẳn không hiện popup và không có mã.

## Thêm mã mới

1. Thêm một giá trị vào `GameError` trong `Assets/_Game/Scripts/Manager/GameErrors.cs`,
   đúng nhóm. Không dùng lại số đã phát hành.
2. Ném lỗi bằng `throw GameErrors.Create(GameError.TênLỗi, "mô tả");`.
3. Thêm một dòng vào bảng này.
