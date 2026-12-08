# Kiến thức thiết kế bản đồ cho AI (A Mother's Ocean)

Tài liệu này gom những gì đã biết về cách chơi, cách đo độ khó và gu thiết kế của người
làm game, để một AI (LLM hoặc bộ sinh bản đồ) đọc và làm theo. Khi nối AI vào ô
"Tích hợp AI" của cửa sổ AI Map Designer, hãy đưa nguyên file này vào phần ngữ cảnh,
kèm vài dòng gần nhất của `MapFeedback/feedback.jsonl`.

Mọi con số trong file được đo trên 6 level làm tay hiện có, bằng chương trình giải dùng
đúng luật game. Chỗ nào là ước đoán thì được ghi rõ.

## 1. Định dạng bản đồ

Bản đồ là mảng chuỗi, mỗi chuỗi là một hàng, **hàng đầu tiên nằm trên cùng**. Lưới từ
1 đến 10 cột và 1 đến 10 hàng. Mỗi ký tự là một ô:

| Ký tự | Ô | Ghi chú |
|---|---|---|
| `.` | Sàn trống | Đi qua tự do |
| `S` | Điểm xuất phát | Đúng một ô |
| `F` | Đích | Đúng một ô, bị khóa đến khi nhặt đủ `T` |
| `T` | Cá con (target) | Bước lên là nhặt |
| `X` | Đá | Không đi qua được |
| `O` | Ô đổi chiều (xoáy nước) | Bước lên thì **mọi ống một chiều đổi trạng thái** |
| `\|` | Ống thẳng dọc | Cho đi lên và xuống |
| `-` | Ống thẳng ngang | Cho đi trái và phải |
| `A` | Ống góc trái và dưới | |
| `B` | Ống góc trái và trên | |
| `C` | Ống góc trên và phải | |
| `E` | Ống góc phải và dưới | |

Hướng "trên, dưới, trái, phải" là hướng trên màn hình.

## 2. Luật di chuyển (khớp với code game)

- Cá mẹ đi từng ô theo 4 hướng. Không đi vào `X` hay ra ngoài lưới.
- **Ống một chiều:** một bước từ ô A sang ô B chỉ hợp lệ khi ống ở A (nếu có) cho đi theo
  hướng đó **và** ống ở B (nếu có) cho đi vào từ hướng ngược lại.
- **Không đi vào ô đã có vệt đường đi.** Ngoại lệ: quay lại ô ngay trước đó. Quay lại là
  **hoàn tác**: ô vừa rời được trả lại (cá con nhặt ở đó hiện lại), và nếu ô vừa rời là
  `O` thì các ống trả về trạng thái trước.
- **Ô đổi chiều `O`:** mỗi lần bước vào (không phải quay lại) thì
  - ống thẳng đảo giữa `|` và `-`;
  - ống góc quay theo vòng `A` → `E` → `C` → `B` → `A`.
  Nghĩa là ống thẳng chỉ phụ thuộc số ô `O` đã giẫm là chẵn hay lẻ, ống góc phụ thuộc số
  đó chia 4 dư mấy. Trạng thái ống luôn do **lộ trình đã đi** quyết định.
- **Đích:** `F` mở khi đã nhặt đủ `T`. Bước vào `F` đã mở là thắng. Đích bị khóa thì không
  vào được.
- Mỗi level có giới hạn thời gian. Vật phẩm (đóng băng, búa) chỉ là van xả cho người chơi:
  **bản đồ phải giải được mà không cần chúng**.

## 3. Thế nào là level hay (theo người thiết kế)

**Lưu ý đánh số:** từ 07/12/2026, bản đồ mẫu gọi là "level 3" trong tài liệu này đã chuyển sang
**level 5** (level 3 giờ là bản đồ chỉ có ống, trước đây là level 5).

Level 3 được chọn là hay nhất, vì nó **lừa người chơi và bắt họ phải đoán nên giẫm bao
nhiêu ô đổi chiều thì mới ra đường đúng**. Rút ra các nguyên tắc:

1. **Ô đổi chiều phải quyết định lời giải.** Nếu lời giải không dùng ô đổi chiều nào, đó
   chỉ là đồ trang trí, câu đố không tồn tại.
2. **Số ô đổi chiều cần giẫm là thứ người chơi phải đoán.** Có nhiều ô `O` hơn số cần
   giẫm, để giẫm thừa hoặc thiếu đều dẫn tới bế tắc.
3. **Đường sai phải trông hợp lý.** Bẫy tốt là đường bế tắc rất lâu mới lộ ra, sâu bằng
   hoặc hơn chính lời giải.
4. **Không đòi lời giải duy nhất.** Level 3 có 3 lời giải và vẫn rất hay; điều quan trọng
   là chúng đều bắt buộc đúng số ô đổi chiều.

## 4. Phân tích level 3 (mẫu tốt)

```
F|T|E.
.SAO-.
XOTOTX
.XOT-.
..XO..
```
S ở (cột 1, hàng 1), F ở (0, 0). 5 ô `O`, 4 `T`, 6 ống, 3 lời giải, ngắn nhất 12 bước.
**Nếu ống không bao giờ xoay thì không giải được.** Cả 3 lời giải đều giẫm đúng **3 trong 5**
ô `O`, và đều bắt đầu bằng cách bước xuống ô `O` ngay dưới S. Một lời giải (tọa độ cột,
hàng; `O` là ô đổi chiều, `T` là cá con):

`(1,2)O (2,2)T (3,2)O (3,3)T (3,4)O (4,4) (4,3) (4,2)T (4,1) (4,0) (3,0) (2,0)T (1,0) (0,0)`

Bẫy điển hình: đi ngang từ S vào ống góc `A` ở (2,1) rồi vào `O` ở (3,1) thì bị chặn, vì
`A` không cho đi sang phải khi chưa xoay. Đường này nhìn gần và hấp dẫn nhưng là ngõ cụt.

Ngõ cụt sâu nhất dài 13 bước (hơn lời giải 12 bước), 35 ngõ cụt cho 3 lời giải.

## 5. Thang điểm độ khó

Điểm là tổng 8 phần (mỗi phần có trần, tổng có thể vượt 100):

| Phần | Cách tính | Tối đa |
|---|---|---|
| Ngõ cụt mỗi lời giải | 1,6 điểm cho mỗi ngõ cụt trên một lời giải | 60 |
| Bẫy sâu | 10 điểm cho mỗi 1,0 độ sâu của ngõ cụt sâu nhất so với độ dài lời giải; chỉ tính 1/4 khi hơn 10 lời giải | 20 |
| Ít lời giải | 1 lời giải: 15, 2: 12, 3: 9, 4 đến 5: 6, 6 đến 10: 3, hơn 10: 0 | 15 |
| Ô đổi chiều bắt buộc | 5 điểm cho mỗi ô `O` mà lời giải ngắn nhất phải giẫm | 25 |
| Độ dài tuyến | 1/3 điểm cho mỗi bước của lời giải ngắn nhất | 15 |
| Cá đóng băng | Mỗi cá băng thật sự chặn đường: 4 điểm, cộng 2 điểm cho mỗi cá phải cứu thêm sau cá đầu tiên | 15 |
| Hang phải dùng | 4 điểm cho mỗi cặp hang mà lời giải ngắn nhất đi qua | 12 |
| Dòng chảy | 2 điểm cho mỗi đoạn trôi trên lời giải ngắn nhất | 10 |

**Mốc:** Dễ dưới 50, Khó từ 50 đến 74, Siêu khó từ 75.

Ý nghĩa từng mức:
- **Dễ:** ít ngõ cụt, ô đổi chiều không bắt buộc hoặc chỉ cần một ô, nhiều lời giải.
- **Khó:** như level 3: nhiều ngõ cụt, bắt buộc giẫm đúng vài ô đổi chiều, ít lời giải.
- **Siêu khó:** lời giải gần như duy nhất, bẫy sâu, phải tính trước số ô đổi chiều.

Vì sao chọn các mốc này:
- **50:** sáu level chia rõ hai nhóm: level 1, 2, 4, 5, 6 nằm ở 13 đến 36, level 3 ở 58. Mốc
  nào trong 40 đến 55 cũng đúng; 50 là số tròn dễ nhớ.
- **75:** cao hơn level 3 khoảng 17 điểm, nghĩa là cần lời giải duy nhất, khoảng 4 ô đổi chiều
  bắt buộc và nhiều ngõ cụt hơn, mà vẫn làm ra được ở lưới nhỏ. Mốc 100 đòi đạt trần mọi phần
  cùng lúc nên gần như không bản đồ nào chạm tới, khiến nhãn Siêu khó không bao giờ xuất hiện.
- Điểm có thể vượt 100 với bản đồ cực khó; chỉ nhãn Siêu khó bắt đầu từ 75.

Điểm của 6 level làm tay:

| Level | Kích thước | Ô đổi chiều | Lời giải | Ngắn nhất | Ngõ cụt | Điểm | Mức |
|---|---|---|---|---|---|---|---|
| 1 | 6×1 | 0 | 1 | 5 | 0 | 17 | Dễ |
| 2 | 5×7 | 2 | 1 | 22 | 0 | 32 | Dễ |
| **3** | **6×5** | **5** | **3** | **12** | **35** | **58** | **Khó** |
| 4 | 5×5 | 0 | 5754 | 8 | 18590 | 13 | Dễ |
| 5 | 6×6 | 3 | 3 | 12 | 14 | 36 | Dễ |
| 6 | 6×5 | 1 | 3 | 11 | 5 | 24 | Dễ |

Lưu ý: **chưa có level Khó nào ngoài level 3 và chưa có level Siêu khó nào làm mẫu.** Mốc 75
là ngoại suy từ level 3. Điểm của bản đồ mở rộng (nhiều lời giải) chỉ là ước lượng vì
công cụ giới hạn số lần tìm đường.

## 6. Luật bố cục đang dùng

**Loại bản đồ ngay:**
- Có cả một hàng hoặc cột (từ 3 ô) toàn đá.
- Bản đồ có ô đổi chiều nhưng vẫn giải được khi ống không bao giờ xoay.

**Trừ điểm khi chọn bản đồ:**
- Đá chiếm từ 80% một cạnh: -6 mỗi cạnh.
- Hai ống góc giống nhau sát nhau: -3 mỗi cặp.
- Hai cá con sát nhau: -6 mỗi cặp.
- Từ 3 cá con trở lên trên cùng một hàng hoặc cột: -4 mỗi cá con thừa.
- Lời giải dồn vào một phần bàn chơi: tính trên mọi lời giải tìm được, nửa ít ô hơn
  (trái/phải hoặc trên/dưới) phải chứa ít nhất 30% số ô của lời giải; thiếu mỗi 5% trừ 3.
  Lời giải không chạm tới ít nhất (số cột − 1) cột hoặc (số hàng − 1) hàng: −3 mỗi cột/hàng thiếu.
  Level 3 đạt 42% và 5/6 cột, nên không bị trừ.
- Tuyến ngắn nhất quá ngắn so với số ô (tối thiểu 20%, 30%, 40% số ô theo Dễ, Khó, Siêu
  khó): -2 điểm mỗi bước thiếu.

**Cố ý KHÔNG cấm** (vì level 3, level hay nhất, vi phạm chúng):
- Hai ô đổi chiều nằm sát nhau.
- Các cá con nằm gần nhau miễn là không sát nhau và không thẳng hàng.

## 7. Dạng bản đồ xấu đã gặp

Bản đồ AI sinh ra bị chê:

```
XST.TX      (6 cột, 5 hàng, mức Siêu khó, 4 cá con)
.X.XTX
.OO-.X
-XXXTX
.BBF.X
```
Lý do: cả cột phải toàn đá, đá rải như nhiễu, hai xoáy nước và hai ống góc sát nhau,
ba cá con cùng một cột, và quan trọng nhất **lời giải không dùng ô đổi chiều nào** nên
không có câu đố (8 bước, 0 ô đổi chiều bắt buộc).

Bản đồ thử nghiệm bị chê vì **lời giải chỉ nằm ở nửa phải**, nửa trái chỉ chứa
đường sai nên trông như ô thừa:

```
.|.SOT      (6 cột, 5 hàng, Khó, 2 lời giải, cần đúng 3 trong 5 xoáy nước)
O|-.F-
XX..T.
.XB-O-
OX.TOT
```
Số đo: lời giải chạm 4/6 cột, nửa trái chỉ có 12% ô của lời giải. Từ đây có luật trải
lời giải ở mục 6. Chỉ đạt các số đo độ khó (xoáy nước bắt buộc, ngõ cụt) là chưa đủ:
**lời giải phải đi qua cả bàn chơi**, như level 3 đi từ trái sang phải.

Bản đồ thử nghiệm thứ hai trải khắp bàn nhưng bị chê **quá tuyến tính, dễ**: chỉ cần nhìn
cá con, đi lấy rồi về đích. Nó vẫn bắt giẫm đúng 3 trong 5 xoáy nước, nhưng các xoáy
nước nằm sẵn trên đường đi tới cá con nên người chơi giẫm mà không phải nghĩ:

```
O|T|.|
.C.T.C
XOX.AO
.TF.TS
XO|.XO
```

Số đo mới (`MapAiChoiceAnalyzer`): dọc lời giải, tại mỗi bước thử các nước sai còn lại;
nước sai đi tiếp được ít nhất 3 bước là **lựa chọn đáng tin**; lựa chọn mà đúng và sai
khác nhau ở chỗ giẫm xoáy nước hay không là **lựa chọn xoáy nước**. Lấy giá trị nhỏ nhất
trên các lời giải.

| Bản đồ | Lựa chọn đáng tin | Lựa chọn xoáy nước |
|---|---|---|
| Level 3 | 3 | **3** |
| Thử nghiệm 1 (dồn nửa phải) | 4 | 2 |
| Thử nghiệm 2 (tuyến tính) | 3 | **1** |

Kết luận: độ khó kiểu level 3 nằm ở **số lựa chọn xoáy nước**, không phải số ngõ cụt hay
điểm tổng. Bộ chấm cộng 5 điểm cho mỗi lựa chọn xoáy nước (tối đa 4).

Bản đồ thử nghiệm thứ ba bị chê có **ô thừa**: ba ống ở cột giữa không nằm trên lời giải
nào và cũng không phải bẫy người chơi hay đi vào:

```
OT..|O
TF-X.T
.X-.OS
OX|.O.
ET|.|.
```

Luật mới: mỗi ống và xoáy nước phải **nằm trên một lời giải** hoặc **nằm trên vài bước
đầu của một bẫy đáng tin** (bẫy đi tiếp được ít nhất 3 bước). Ô nào không thuộc hai loại
đó là `FillerSpecials`, bị trừ 4 điểm mỗi ô. Level 3 có 0 ô thừa: ống góc duy nhất
không nằm trên lời giải chính là cái bẫy nổi tiếng ngay cạnh S.

## 8. Cách AI nên trả lời khi được nhờ đề xuất bản đồ

Trả về:

```json
{ "rows": ["...", "..."], "explanation": "vì sao bản đồ này đạt mục tiêu" }
```

Bản đồ phải thỏa:
1. Đúng một `S`, đúng một `F`, ít nhất một `T`.
2. Mọi hàng cùng độ dài, tối đa 10×10.
3. Giải được: công cụ sẽ chạy chương trình giải để kiểm tra, AI không được tự khẳng định.
4. Nếu yêu cầu có ô đổi chiều: không giải được khi ống đứng yên; số ô `O` nhiều hơn số cần
   giẫm; có ít nhất một đường nhìn đúng nhưng sai khi ống xoay.
5. Đạt dải điểm của mức yêu cầu (mục 5) và không vi phạm luật bố cục (mục 6).

Sau khi nhận đề xuất, công cụ đo lại điểm. Nếu lệch mục tiêu, gửi lại số đo (ngõ cụt mỗi
lời giải, độ sâu bẫy, số ô `O` cần giẫm) để AI sửa.

## 9. Dữ liệu phản hồi

Mỗi lần người thiết kế bấm "Map tốt" hoặc "Map xấu", một dòng JSON được ghi vào
`MapFeedback/feedback.jsonl`:

| Trường | Ý nghĩa |
|---|---|
| `rating` | 1 là tốt, -1 là xấu |
| `reason` | lý do viết tự do của người thiết kế |
| `rows` | bản đồ được chấm |
| `difficulty`, `targetCount`, `has*`, `*Ratio` | thông số sinh |
| `canComplete`, `completionSteps`, `decisionPoints`, `deadEnds`, `completePaths` | số đo phân tích |
| `layout` | số đo bố cục (đá ở rìa, hàng đá đầy, cặp sát nhau...) và độ trải của lời giải: `SolutionColumns`, `SolutionRows`, `WeakestHalfPercent` |
| `rotation` | `rotatorCount`, `rotatorsOnRoute` nhỏ nhất và lớn nhất, `requiresRotation`, `decoyRoutes`, `BelievableChoices`, `RotatorChoices`, `FillerSpecials` |

Cách học: đọc các dòng `rating = -1` có `reason`, tìm điểm chung ở `layout` và `rotation`,
rồi biến thành luật hoặc đổi trọng số. Cần ít nhất khoảng 30 đến 50 phản hồi nhất quán
trước khi đổi trọng số tự động.

## 10. Bộ tạo câu đố xoáy nước (từ v7)

Khi bật xoáy nước và **không** bật băng, hang hay dòng chảy, bộ sinh không đào mê cung nữa
mà làm như người thiết kế level 3 (`MapAiPuzzleSearch`):

1. Đặt S, F, cá con, xoáy nước, ít đá (tối đa 18%) và ống (22%) ngẫu nhiên trên bàn trống.
2. Sửa từng chút: đổi chỗ hai ô, hoặc đổi một ô trống, ống hay đá thành loại khác.
3. Giữ thay đổi nếu bản đồ gần mục tiêu hơn (`MapAiPuzzleGoal`); 4 lần làm lại × 450 bước.
4. Ô bị khóa không bao giờ bị đụng; cùng hạt giống luôn ra cùng bản đồ.

Mục tiêu theo cấp:

| | Dễ | Khó | Siêu khó |
|---|---|---|---|
| Xoáy nước phải đi qua | 1 | 3 | 3 |
| Lựa chọn giẫm xoáy hay không | ≥1 | ≥3 | ≥4 |
| Số lời giải tối đa | 6 | 3 | 2 |
| Độ dài lời giải tối thiểu | 35% ô | 45% ô | 50% ô |

Bị phạt: ống hoặc xoáy thừa, lời giải dồn một nửa bàn, điểm độ khó lệch cấp yêu cầu.
Có băng, hang hoặc dòng chảy thì dùng bộ tìm riêng ở mục 10b. Bộ đào mê cung cũ giờ chỉ còn
làm map không có xoáy, băng, hang, dòng chảy.

Đo 12 bản đồ mỗi cấu hình (ngoài Unity):

| | Bộ cũ (mê cung) | Bộ mới |
|---|---|---|
| Đúng cấp yêu cầu | Siêu khó: hơn 90% bị chấm Dễ | Dễ 12/12, Khó 6x5 10/12 (2 ra Siêu khó), Siêu khó 12/12 |
| Xoáy bắt buộc | 1 | 1 (Dễ), 3 (Khó/Siêu khó) |
| Lựa chọn xoáy | gần 0 | 2,3–5,3 trung bình |
| Ống/xoáy thừa | nhiều | 0–0,3 |
| Đá cột phải | 66–84% | rải đều, 8–17% |
| Thời gian một bản | dưới 0,1 giây | 0,65–2,1 giây |

## 10b. Bộ tạo băng, hang, dòng chảy (từ v8)

Cùng cách "thử và sửa dần" (`MapAiMechanicSearch`, `MapAiMechanicGoal`, `MapAiMechanicLimits`):
đặt đủ S, F, cá con, hang, mũi tên lên bàn, rồi đổi chỗ hai ô, xoay mũi tên hoặc đổi ô trống,
đá, ống, xoáy; giữ thay đổi nếu bản đồ gần mục tiêu hơn. Có thể kết hợp với ống và xoáy.

| | Dễ | Khó | Siêu khó |
|---|---|---|---|
| Điểm độ khó nhắm tới | 34–49 | 52–74 | 76–100 |
| Số lời giải tối đa | 6 | 3 | 2 |
| Ngõ cụt tối thiểu | 3 | 6 | 8 |

- Chỉ nhận map mà lời giải ngắn nhất dùng hang, dòng chảy, băng đã chọn; có xoáy thì phải xoay
  mới giải được. Bị phạt nếu có lời giải bỏ qua ô chức năng, ô chức năng không ai đi tới, mũi tên
  chỉ vào tường, xuất phát sát đích, hang sát cửa ra của chính nó.
- Băng: N cá con thì 1 cá thường và băng 1..N-1.
- Đo ngoài Unity, 6x5: các cấu hình thử đều ra đủ 5 map, thường dưới 2 giây (trong Unity chậm hơn).

## 11. Trợ lý Gemini trong AI Map Designer

Mục "Trợ lý AI (Gemini)" nằm đầu cột phải. Gemini **đặt bố cục** và **giải thích**; phần còn
lại của bản đồ vẫn do bộ sinh xếp và bộ phân tích kiểm tra, nên luôn chơi được.

- **Gemini tạo map theo các ô trên** (nút ở cột trái): các ô tick bên trái tự thành câu mẫu
  "Tạo map 6x5, độ khó: Khó, số cá con: 2, tỉ lệ đá: 32%, ô chức năng: ..." (hiện ở cột phải,
  kèm ô ghi chú thêm không bắt buộc) → Gemini trả về toạ độ các ô chính và thời gian → tool đặt
  các ô đó lên lưới, **khoá lại**, rồi bộ sinh xếp phần còn lại và tạo 5 bản mẫu.
  - Map có xoáy nước, không băng/hang/dòng chảy: Gemini đặt xuất phát, đích, cá con, xoáy nước.
  - Các map khác: Gemini chỉ đặt xuất phát và đích, cá con và ô chức năng do bộ sinh tìm.
  - Ô Gemini đặt vẫn bị khoá sau đó: bấm "Tạo bản đồ mẫu" để có thêm bản khác trên cùng bố cục;
    bỏ khoá bằng chế độ "Khóa / mở khóa ô".
  - Thời gian luôn là bội của 30 giây, điền vào ô "Thời gian (giây)" khi lưu màn. Mốc theo level
    làm tay: Dễ 60–120 giây, Khó 120–180 giây, Siêu khó 180–240 giây.
  - Đo ngoài Unity với bố cục kiểu Gemini: Khó 6x5 xoáy 9/12 thành công (8 Khó, 1 Siêu khó),
    Siêu khó 6x7 8/8 (đều Siêu khó, ~4 giây/bản), Dễ không ô chức năng 12/12, Khó xoáy + băng
    8/12 nhưng bộ đào mê cung chấm cả 8 là Dễ.
- **AI giải thích map**: gửi bản đồ đang hiện cùng số liệu phân tích → Gemini giải thích đường
  giải, chỗ dễ đi sai và gợi ý sửa.
- **Gemini sửa map này theo ghi chú**: gửi bản đồ đang hiện (lưới hoặc bản xem trước) cùng số
  liệu phân tích, ô ghi chú là yêu cầu sửa (ví dụ "đẩy cá con ra xa đích"), và các ô tick là mục
  tiêu. Gemini trả bố cục ô chính cùng định dạng như "tạo map"; bộ sinh dựng lại phần còn lại
  rồi phân tích kiểm tra. Map có băng, hang, dòng chảy Gemini chỉ đặt lại S và F.
  Bố cục mới thay lưới hiện tại (có Hoàn tác).
- Toàn bộ file này được gửi kèm mỗi câu hỏi, nên sửa file này là "dạy" Gemini.
- Khoá API lưu trong EditorPrefs của máy, không nằm trong project hay bản build. Lấy khoá ở
  https://aistudio.google.com/apikey. Model mặc định `gemini-3.8-flash` (có gói miễn phí; gói
  miễn phí có thể được Google dùng để cải thiện sản phẩm, nên đừng gửi gì riêng tư).
- Code: `MapAiGeminiClient` (gọi API), `MapAiAssistantPrompts` (lời nhắn),
  `MapAiAssistantLayout` (toạ độ Gemini trả về, kiểm tra và khoá ô), `MapAiAssistantPanel` (giao diện).

## 12. Còn thiếu và cần làm tiếp

- Một level Khó và một level Siêu khó **làm tay** thật để hiệu chỉnh mốc điểm.
- Thang điểm chưa đo thời gian và tỉ lệ thắng của người chơi thật; khi có dữ liệu chơi
  thật thì dùng chúng để chỉnh lại.
- Hạng mục chưa quyết: có đưa số cá con, kích thước lưới và thời gian vào điểm độ khó hay không.

## Ice baby sharks (digits 1-9)

- A digit `1`-`9` in a map row is a baby shark frozen in ice. It counts as a target like `T`.
- The ice melts once at least that many *other* babies have been rescued. Until then the
  cell cannot be entered (the solver treats it as a wall). Undoing the route past the
  rescued babies freezes it again.
- `MapAiMapData.IsFrozenAt` carries the rule; `MapAiPathSearch` applies it in the move
  filter and in the decision-point count. Paint it by hand with the "Cá con băng" brush
  (counter slider 1-9, it is the number written into the cell), or tick "Có cá con đóng băng".
  The generator then freezes **every baby except one**, numbered 1, 2, 3... (N babies: one
  plain, then ice 1 to N-1). The numbers are all different, so the babies can only be rescued
  in one order; forcing the order is what makes ice hard. A generated map is only kept when
  the search actually ran into a sealed baby. Section 10b describes the search.
- Hand editing the rescue order: pick the "Cá con băng" brush (no slider). Click the babies
  from the LAST one to rescue down to the first: the numbers count down by themselves from
  (number of babies - 1) to 1, and the last click paints a plain baby. "Làm lại từ đầu" restarts
  the run. The numbers are shown on the grid.
- Level 1 style check: `S.T.1F` is solvable (one solution); `S1.T.F` is not.

## Current tiles (v > ^ <)

- `v` `>` `^` `<` carry the shark down, right, up and left. One prefab serves all four: the
  direction is a number of quarter turns (0 = down, counterclockwise), and the art is turned
  by that many degrees.
- Stepping onto a current carries the shark on, tile by tile, until a tile that is not a
  current. It stops quietly on the current if the way on is blocked, already swum, or locked.
- From a current the shark can only leave along it (or back up); no tile can be entered head-on
  against a current. Rotator tiles do not turn currents. Backing up never triggers the slide.
- The solver needs no special case: `MapAiMovementGraph.CanMove` applies the entry and exit
  rules, which leaves a current tile only one possible move, exactly like the forced slide.
- Generator: "Có dòng chảy" with an arrow count (1-8) searches positions and directions
  (section 10b); or paint them with the "Dòng chảy" brushes.

## Tunnels (a b c d / w x y z)

- A tunnel is a pair: entrance `a` `b` `c` `d` and exit `w` `x` `y` `z` (a-w is pair 1, b-x pair 2,
  and so on, up to four pairs). Each pair has its own colour in the game and in the tools.
- Stepping onto an entrance puts the shark out of the exit at once; both cells count as swum. An
  entrance whose exit was already swum through is blocked. An exit is a plain cell when entered
  from outside. Two-way tunnels were not built (entrance to exit only).
- Backing up onto an exit carries on through the entrance and one step further, in one go. Right
  after coming out, pressing the way opposite to how the entrance was entered does the same.
- Solver: `MapAiPathSearch` lands the path on the exit and marks both cells visited; a decision
  point is not counted on an entrance. `MapAiAnalyzer` reports a pair that lacks one end.
- Generator: tick "Có hang đá" and pick 1-3 pairs. Cave positions are searched (section 10b);
  maps whose shortest solution uses no cave are rejected.

## Feature limit in the generator

- A generated map uses at most three kinds of feature tiles: one-way pipes, rotators, caves
  and currents. Rocks and frozen babies ("Có cá con đóng băng", ticked above the feature list)
  do not count. Once three are ticked `MapAiFeaturePicker` hides the others. Hand painting is
  not limited.

