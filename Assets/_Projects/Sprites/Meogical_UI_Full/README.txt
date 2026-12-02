MEOGICAL BLOCKS – UI (theme mèo phù thủy)

01_Gameplay            : màn gameplay chính (Level 12, có lời giải)
02_Gameplay_MechanicA  : Arrow + Layer + Ice
03_Gameplay_MechanicB  : Magic + Key + Lock
04_MainMenu            : màn Home (phòng phù thủy của Mochi)
05_UI_Library          : popup, nút, HUD, booster, icon mechanic, badge

Mỗi thư mục:
  png/   sprite nền trong suốt @3x (màn 360x640 pt = 1080x1920 px), đã cắt sát viền
  svg/   bản vector gốc cùng tên
  layout.json  vị trí + kích thước từng sprite (px trên canvas 1080x1920 và pt trên 360x640),
               thứ tự xếp từ dưới lên trên; các chữ (Level, Timer, số potion/coin...) ghi riêng
               dạng "text" để dựng bằng TextMeshPro (font Baloo 2 ExtraBold)
  _preview_full_screen.png  ảnh cả màn để đối chiếu

Unity: kéo thư mục png vào Assets > chọn hết > Texture Type = Sprite (2D and UI) > Apply.
Canvas Scaler: Scale With Screen Size, Reference Resolution 1080x1920, Match 0.5.
Trong Unity trục Y hướng lên: y_unity = 1920 - y_px - h_px/2 (tâm) nếu đặt anchor ở góc dưới-trái.
