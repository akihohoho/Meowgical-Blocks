# Ghi chú: hiệu ứng UI và âm thanh

Ghi lại những phần code được thêm để hiểu và trình bày khi vấn đáp.

## 1. Hiệu ứng UI (thư mục `Assets/_Projects/Scripts/UI/Juice`)

### Ý tưởng chung
- Tất cả hiệu ứng là **tween tự viết bằng coroutine**: mỗi frame tính một giá trị trung gian từ 0 tới 1 (`t / duration`), đưa qua hàm easing rồi gán cho scale, alpha hoặc vị trí. Không dùng thư viện ngoài.
- UI dùng **`Time.unscaledDeltaTime` / `Time.unscaledTime`**, vì khi Pause game đặt `Time.timeScale = 0`. Nếu dùng thời gian thường thì popup Pause sẽ đứng im.
- Hai script cùng đổi scale trên một object (ví dụ nút Play vừa thở vừa nảy khi bấm) sẽ đè nhau. Cách tránh: mỗi script **chỉ nhân/cộng phần của riêng nó**, lưu lại giá trị lần trước rồi chia/trừ đi trước khi áp giá trị mới (`factor`, `lastScale`, `lastOffset`).

### Các file
| File | Làm gì | Gắn vào |
|---|---|---|
| `Ease.cs` | Hàm easing: `OutQuad` (chậm dần), `OutBack` (vượt đích rồi bật về, tạo cảm giác nảy) | Dùng chung |
| `ButtonBounce.cs` | Nhấn nút thì lún còn 0.9, thả tay thì nảy lên rồi về 1. Dùng `IPointerDownHandler`, `IPointerUpHandler` của EventSystem | Mọi nút: Play, Restart, Pause, booster, NextLevel, các nút trong Pause |
| `PopupPop.cs` | Mỗi lần panel bật (`OnEnable`): nền mờ dần hiện ra (`CanvasGroup.alpha`), các object con bật to ra có độ nảy, lần lượt từng cái (`stagger`). Ô `shake` bật thì rung nhẹ sau khi hiện | WinPanel, LosePanel (có rung), PausePanel |
| `IdleFloat.cs` | Chuyển động lặp lại bằng hàm `sin`: nhún lên xuống (`bobHeight`), thở (`breathe`), lắc lư (`swingAngle`). `randomPhase` cho mỗi đồ vật lệch nhịp nhau | Hiện đang **tắt** ở mọi chỗ (không phải thứ gì nhún cũng đẹp). Giữ lại để dùng khi cần |
| `SitBounce.cs` | Nhún kiểu "đang ngồi": bẹp xuống (thấp, bè ra) rồi giãn lên (cao, thon lại), **đáy đứng yên** nhờ dịch vị trí bù phần chiều cao thay đổi. Có khoảng nghỉ giữa các lần nhún | Không còn dùng cho Mochi (nhún cả người, và cách tách ảnh bằng RectMask2D làm cắt mất chóp mũ khi giãn lên). Giữ lại script |
| `EarTwitch.cs` | Tai giật nảy: chờ ngẫu nhiên `minWait`..`maxWait` giây, hất tai ra ngoài rồi bật về theo dao động tắt dần (`sin(t·3π)·(1−t)²`), tai dài ra một chút (`popScale`). Thỉnh thoảng giật liền 2 lần (`doubleChance`). Mỗi tai có bộ đếm riêng nên không giật cùng lúc | 2 tai của Mochi (`Mochi_tai_trai`, `Mochi_tai_phai`) |
| `UIParticleEmitter.cs` | Hạt bay trong UI: sinh hạt theo `rate`, mỗi hạt có vận tốc, trọng lực, lắc ngang (`wobble`), lấp lánh (`twinkle`), xoay, hiện nhanh rồi mờ dần. **Pool** tạo sẵn hạt một lần rồi dùng lại. Particle System thường không vẽ lên Canvas UI nên tự làm bằng `Image` | Ngôi sao đũa phép của Mochi (sparkle vàng), vạc phép (bong bóng xanh bay lên) |
| `ProceduralSprites.cs` | Vẽ hình hạt bằng code (`Texture2D`): ngôi sao 4 cánh có quầng sáng, bong bóng có viền và chấm sáng. Không cần file ảnh | Dùng bởi `UIParticleEmitter` |

Nút bấm đã giảm độ nảy: lún còn 0.95, độ nảy `overshoot` 1.2.

**Tai mèo cử động:** tách từ file SVG gốc `008_Mochi_goi_sao.svg` thành 3 ảnh cùng khung 1488x1192: thân không tai (`008a_Mochi_than`), tai trái (`008b`), tai phải (`008c`). Hai tai nằm **trước** thân trong Hierarchy nên được vẽ **sau** thân, chân tai bị thân và mũ che. Pivot mỗi tai đặt ở chân tai để xoay quanh đó. Dựng bằng menu `Tools > Meowgical > Mochi Ears Setup`.

Muốn chỉnh độ mạnh, tốc độ: sửa trực tiếp các ô trong Inspector của từng object.

### Trong màn chơi
- **Nhấc block** (`BlockInstance.SetLifted`, gọi từ `DragController`): nhấn vào block thì phình lên 1.08, thả ra thì về 1. Khi block vào cửa thì gọi `CancelLift()` để dừng tween, cho `BlockEaterEffects` thu nhỏ tiếp từ kích thước hiện tại (tránh hai hiệu ứng cùng đổi scale).
- **Đồng hồ sắp hết giờ** (`GameUI.ShowTime`): còn ít hơn `warningTime` (10 giây) thì chữ đổi sang `warningColor` (đỏ) và đập mỗi giây. Độ phình = `warningPulse * k * k`, với `k = time % 1` là phần lẻ của giây: lớn nhất ngay khi vừa sang giây mới, rồi nhỏ dần.

## 2. Âm thanh (`AudioManager.cs`, `GameManager.cs`)

### Nhạc đổi theo trạng thái
- `GameManager` phát thêm 2 event: `OnLevelStart` (trong `StartLevel`) và `OnLevelStop` (trong `StopLevel`, khi về Home giữa chừng).
- `AudioManager` có 2 ô nhạc: `menuMusic` (School) và `gameMusic` (Start Room). Vào màn thì `PlayMusic(gameMusic)`, về menu thì `PlayMusic(menuMusic)`.
- `PlayMusic` bỏ qua nếu bài đó đang phát, nên restart hay sang level mới không làm nhạc phát lại từ đầu.
- `[FormerlySerializedAs("bgm")]`: đổi tên biến mà không mất file đã gán trong Inspector.

### Ducking (nhạc nhỏ lại khi thắng/thua)
- Khi thắng hoặc thua: phát tiếng kết quả, đồng thời giảm âm lượng nhạc nền còn `duckVolume` (15%) trong `duckFade` giây, bằng coroutine `FadeMusic` dùng `Mathf.Lerp`.
- Nhạc giữ nhỏ suốt lúc bảng Win/Lose hiện. Vào màn mới hoặc về menu thì `RestoreMusic()` trả âm lượng về ngay.
- Mục đích: tiếng kết quả không bị nhạc át (kỹ thuật "ducking" trong âm thanh game).

### Cân bằng âm lượng
Đo độ to thực tế (RMS) của từng tiếng, rồi chỉnh hệ số khi phát để các hiệu ứng nằm trong khoảng 4 dB, nhạc thấp hơn hiệu ứng khoảng 8 dB:
- `move` phát ở 0.6 (lặp nhiều nên nhỏ nhất), `pick` ở 0.8, `eat` ở 0.7.
- Tiếng lặp lại nhiều thì nhỏ, tiếng kết quả (win, lose) thì to nhất.

### Tiếng thua (`lose_meow_poof.wav`)
Ghép 3 tiếng thành một file:
1. Tiếng phép "xì" (`fizzle`) ở đầu, cho cảm giác "phép thất bại".
2. Tiếng "thua" kiểu hoạt hình (Mixkit, đi xuống Sol → Fa → Đô).
3. Tiếng mèo được hạ khoảng 2.7 nửa cung để rơi đúng nốt Đô, cao hơn tiếng nền một quãng tám, nên hai tiếng hoà vào nhau.

## 3. Nguồn âm thanh và giấy phép
| Nguồn | Dùng cho | Giấy phép |
|---|---|---|
| Magic Box (ognomo) | Nhạc menu, gameplay | Miễn phí, không cần ghi công |
| Mixkit | move, win, lose | Mixkit Free License, không cần ghi công |
| Softpop (khurdbeen) | click, pick, eat | CC0 |
| Free Magic Spells SFX (Willosuna) | tiếng "xì" trong lose | Miễn phí, không cần ghi công |

Mỗi thư mục âm thanh có file `License.txt` ghi link gốc.

## Chỉnh theo Figma: mèo menu, board, block, cửa (02/12/2026)
- **Mèo Mochi**: thay `04_MainMenu/png/008_Mochi_goi_sao.png` bằng ảnh xuất thẳng từ Figma (744x596, đúng tỉ lệ mèo/gối). Từ 08/12 đã bỏ SitBounce, chỉ còn 2 tai cử động (`EarTwitch`).
- **Khung board**: `Resources/Skin/Board_Frame.png` (xuất Figma 2x, bỏ sao/trăng nhỏ ở cạnh để kéo giãn không bị méo), import dạng 9-slice viền 100px.
  `BoardSpawn.SpawnFrame` dựng khung ôm lưới: 89px ảnh = 1 ô, mép ngoài khung cách ô đầu 76px (= 38px Figma). Nền kem trơn của khung thay cho ô caro; ô bị khoét được tô màu khung.
- **Block**: `BlockInstance.blockInset = 0.05` – mép ngoài block lùi vào 5% ô để 2 block cạnh nhau có khe hở như Figma (chỗ 2 ô cùng block vẫn liền).
- **Cửa**: `DoorInstance.thickness = 0.7`, `insetGap = 0.25` – cửa dày 0.7 ô, cách lưới 0.25 ô, nằm đè lên khung board.
- **HUD**: chạy lại `Tools > Meowgical > Apply Figma Gameplay HUD` (nút Pause cam góc trên phải, 4 booster đều nhau).

## Cập nhật theo Figma mới + camera tự zoom (02/12/2026, lượt 2)
- **Mèo menu "to"**: ảnh đã đúng cỡ Figma; lý do là `RoomFitter` chừa lề 34px nên cả phòng phóng to ~5% và cắt 2 bên. Đổi `contentMinX = 0`, `contentMaxX = 1080` → phòng vừa khít bề ngang như Figma.
- **Board caro**: `Board_Frame.png` xuất lại từ Figma (1 ô = 100px, viền ngoài tới ô đầu = 62.8px). Ô nhạt = nền kem của khung, ô đậm tô `darkCellColor (241,217,168)`, ô góc trên trái là ô nhạt.
- **Cửa**: ảnh thanh cửa + tai lấy từ Figma (cửa tím), tự đổi màu theo bảng màu block ra 10 màu (`Resources/Skin/Door_*.png`, `Ear_*.png`, 9-slice theo chiều dài).
  `DoorInstance`: `barThickness 0.55` (gồm viền kem), `gapToGrid 0.015`, `earSpread 0.214`; ảnh xoay theo hướng cửa để mặt sáng luôn quay ra ngoài.
- **Block**: khe hở `edgeInset = 0.035` (Figma 1.65px / ô 47.4px).
- **Camera tự zoom** (`Gameplay/BoardCameraFitter.cs`, gắn trên Main Camera bằng `Tools > Meowgical > Setup Board Camera`):
  lấy khung bao mọi hình trong BoardContainer + DoorContainer, tính vùng trống giữa ô coin (trên) và hàng booster (dưới).
  `orthographicSize = max(cỡ gốc, cỡ cần để board lọt vùng trống)` → board to thì camera lùi ra; rồi dời camera cho tâm board trùng tâm vùng trống.
  `zoomInSmallBoards` bật thì board nhỏ cũng phóng to cho đầy vùng. `LevelManager.LoadLevel` gọi `cameraFitter.Fit()` sau khi spawn.

## Main menu + font theo Figma (03/12/2026)
- `RoomFitter.verticalAlign = 0`: phòng bám mép trên như TopBar (trước canh giữa nên màn dài bị tụt ~210px so với HUD).
- Nền phòng để đúng tỉ lệ Figma 1:1 (2400x4266) → chỉ lộ tường sọc tím như Figma; tắt `FloorFill` (sàn hồng).
- 4 nút trên cùng đặt theo Figma, bật preserveAspect. Công cụ: `Tools > Meowgical > Apply Figma Main Menu`.
- Font: Baloo 2 ExtraBold (Google Fonts, OFL – `Assets/_Projects/Fonts/Baloo2_OFL.txt`), tạo bản ExtraBold từ font biến thiên bằng fontTools.
  Công cụ `Tools > Meowgical > Apply Baloo Font` tạo font TMP + material viền (xanh/cam/tím) và gán màu chữ theo Figma.

## Xuất lại toàn bộ UI từ Figma (05/12/2026)
- 42 ảnh xuất lại ở x3 từ Figma (nền trong suốt). Chữ động (số level, đồng hồ, số lượt booster, Lv.30, "Level N" trên nút Play, tiêu đề popup thua) được ẩn khi xuất để Unity vẽ bằng font Baloo.
  - Màn chơi: ghi đè `01_Gameplay/png` (thanh trên giờ gồm cả tai mèo + mũ, ô Level, đồng hồ, nút pause, ô xu, 4 booster + huy hiệu, nền, đồi).
  - Main menu: ghi đè `04_MainMenu/png`; ô potion và ô xu tách 2 ảnh (`011_O_potion_o_xu.png` + `011b_O_xu.png`); nút Play = glow + nút + lấp lánh ghép sẵn (`UI/MainMenu/btn_level_blank.png`).
  - Popup: thư mục mới `06_Popups` (Pause, Thua = "Retry", Thắng = "Purrfect!", nút X, nút Next / x2 Coins).
- Công cụ `Tools > Meowgical > Apply Figma UI (all)` đặt vị trí/kích thước theo Figma, nhân bản nút sẵn có để giữ sự kiện bấm:
  nút X ở Pause = Resume, nút X ở popup thua = Home, nút Home ở popup thắng = Home, nút x2 Coins tạm thời = Next (chưa có quảng cáo).
- `GameUI.loseLevelText`: chữ "Level N" trên popup thua. Nền trời `bg_night` chuyển xuống dưới cùng để không che dãy đồi.
- Ảnh cũ đã sao lưu ở thư mục scratchpad (không nằm trong project).

## Chạy level bằng JSON của Level Tool (08/12/2026)
- Bỏ file .json xuất từ Level Tool vào `Assets/_Projects/Resources/Levels/` (hoặc kéo vào `LevelManager > Level Files`). Game tự đọc hết, xếp theo `levelNumber`.
  Không có file JSON nào thì game dùng lại danh sách LevelData cũ (tắt hẳn: bỏ tick `Use Json Levels`).
- `Core/LevelJson.cs`: lớp có tên trường giống hệt JSON (JsonUtility), enum để dạng chữ rồi tự đổi (`Enum.TryParse`).
  Dựng `BoardDataSO`, `BlockDataSO` (mỗi khối 1 cái vì hình riêng), `DoorDataSO`, `LevelData` lúc chạy bằng `ScriptableObject.CreateInstance` + `Init(...)`.
  Cửa: Up/Down => size (length,1), Left/Right => (1,length), giống `doorCells()` của Level Tool. Toạ độ y hướng lên như trong game.
  Cỡ ô mặc định 1, khoảng cách (1,1) (JSON không lưu); board to thì camera tự lùi.
- `BlockPlacement` thêm `keyId`, `lockId`. Các trường cơ chế đã được đọc vào nhưng luật chơi cho từng cơ chế chưa viết.
- `Tools > Meowgical > Check Level JSON`: đọc thử mọi file trong Resources/Levels, in tóm tắt/ lỗi ra Console.

## Khung board bám theo hình bàn (08/12/2026)
- `BoardScript/BoardFrameBuilder.cs` vẽ ảnh khung lúc tạo level: mỗi pixel tính khoảng cách tới ô chơi được gần nhất rồi tô màu theo lát cắt khung Figma
  (viền sáng, vàng, tím đậm, gạch tím, gờ vàng nâu mặt bàn). Chỗ khuyết ở mép => khung ôm vòng, góc bo tròn; lỗ giữa bàn => nền tím đậm + gờ quanh lỗ.
  Đinh tán vàng ở 4 góc ngoài (nếu ô góc có thật), bóng đổ dưới khung. Lấy mẫu 2x2 cho mép mượt.
- `BoardSpawn` dùng ảnh này thay cho ảnh khung chữ nhật + ô tối đè lỗ; ảnh cũ của level trước bị xoá khi sang level mới.

## Sửa lỗi âm thanh, đứng game, nạp level chậm (08/12/2026)
- Nhạc nhỏ sau Restart/Home từ Pause: `PauseController.ClosePopup` giờ luôn báo `OnResumed` (gỡ snapshot Pause của FMOD); `MusicFMOD` gỡ thêm snapshot Pause mỗi khi vào level / về Home.
- Nhạc hết bài không lặp: `MusicFMOD.Update` thấy event đã STOPPED thì phát lại. Nên thêm Loop Region trong FMOD Studio cho bài Menu/Game để lặp liền mạch.
- Chống đứng game: `InputHandler` bị tắt khi đang nhấn thì tự "thả tay"; Pause chỉ khi đang chơi (không chồng lên popup thắng/thua); `GameManager.StartLevel` luôn đặt `Time.timeScale = 1`.
- Nạp level chậm (~1.5 giây mỗi lần bấm): do vẽ khung board. Giờ: tra ô bằng mảng, bỏ lấy mẫu 2x2 (làm mượt mép bằng tính trung bình lát cắt),
  tính sẵn khung mọi level trên luồng phụ lúc mở game (`BoardFrameBuilder.Prewarm`), lưu ảnh theo hình bàn => vào level ~90 ms, Restart ~5 ms.
- `Tools > Meowgical > Debug Flow`: bấm hộ Play / Pause / Resume / Restart / Home và in trạng thái (timeScale, input, snapshot nhạc).

---

## Cơ chế (Mechanics) + Booster — 08/12/2026

### Cơ chế (theo luật của Level Tool)
| Cơ chế | Luật | Code |
|---|---|---|
| Arrow | Khối chỉ trượt theo 1 trục (ngang / dọc) | `DragController.MoveTowardsTarget` đọc `BlockMechanic.ArrowAxis` |
| Magic | Khối phép chỉ vào được cửa phép | `DoorFitRule.DoorAccept(..., isMagicBlock)` |
| Key / Lock | Khối có chìa thoát ra => mở khoá khối có cùng mã. Khối khoá không kéo được | `MechanicManager.ExitBlock` + `BlockMechanic.Refresh` |
| Ice (khối/cửa) | Số băng giảm 1 mỗi khi có khối thoát. Còn băng: khối không kéo được, cửa không nhận khối | `BlockMechanic.Refresh`, `DoorMechanic.Refresh` |
| Layer | Lớp ngoài thoát ra thì khối ở lại bàn, đổi sang màu lớp trong | `BlockMechanic.PeelLayer`, `DragController.ExitThroughDoor` |

Luồng khi 1 khối vào cửa: `DragController` thấy khối vào cửa → `MechanicManager.ExitBlock(block)` → (Layer: bóc lớp / khối thường: cộng chìa + hiệu ứng ăn) → `exitCount++` → `RefreshAll()` cập nhật băng, khoá trên mọi khối/cửa.

### Booster
| Booster | Mở ở level | Tác dụng |
|---|---|---|
| Hourglass | 2 | +30 giây |
| Magnet | 4 | Bấm nút rồi chạm 1 khối → khối bay vào cửa cùng màu vừa với nó |
| Shuffle | 6 | Xếp lại ngẫu nhiên các khối kéo được (xếp không được thì giữ nguyên, không mất lượt) |
| Wand | 8 | Bấm nút rồi chạm khối → xoá băng/khoá/mũi tên/lớp; chạm cửa băng → phá băng |

- Lần đầu mở khoá tặng 2 lượt. Số lượt lưu trong PlayerPrefs (`Booster_<Tên>`).
- Level mở khoá, số giây, số lượt tặng: sửa trong Inspector của `BoosterManager` (object Manager).
- Magnet/Wand: bấm nút lần 2 để huỷ.
- Chạy lại `Tools > Meowgical > Setup Boosters` nếu nối dây trong scene bị mất.

### Thử nhanh (đang Play)
`Tools > Meowgical > Debug Flow > 7 Level 7 + 5 boosters`, `8 Press Hourglass`, `9 Press Shuffle`, `10 Magnet first block`.
