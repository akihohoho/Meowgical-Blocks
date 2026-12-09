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

## 2. Âm thanh (cập nhật 09/12/2026)

### 2.1 Kiến trúc: Unity lo tiếng ngắn, FMOD lo nhạc
```
 Gameplay (không biết gì về âm thanh)          Âm thanh
 ─────────────────────────────────────         ──────────────────────────────────────────
 BlockInstance.OnLifted / OnMoved(pos)   ─┐
 DragController.OnBlocked(pos)           ─┤
 BlockEaterEffects.OnEnterDoor(pos)      ─┼──►  AudioManager ──► pool 8 AudioSource (Unity)
 BlockEaterEffects.OnBlockEaten          ─┤          │         └─► FMOD event:/…/SFX/Meow
 GameManager.OnTimeChanged / OnGameEnd   ─┤          │
 Nút UI (On Click → PlayClick)           ─┤          │
 Sfx.Play(SfxType, pos)  (mechanic,      ─┘          │
   booster, mua bán: MechanicFeel,                    │
   BoosterFeel, BoosterManager, DoorMechanic)         │
                                                      │
 GameManager.OnLevelStart / OnLevelStop  ─┐           │
 GameManager.OnTimeChanged (giây còn lại)─┼──►  MusicFMOD ──► FMOD: event Menu / Game,
 PauseController.OnPaused / OnResumed    ─┤                         parameter Tension,
 GameManager.OnGameEnd                   ─┘                         snapshot Pause / Duck
 GameSettings.OnChanged (Sound / Music)  ───►  cả hai
```
- **Vì sao tách đôi:** tiếng ngắn cần **logic theo thao tác** (vị trí block, chuỗi bước kéo, chạm vào đâu) nên viết bằng code Unity để tự điều khiển pan, pitch, giới hạn số tiếng. Nhạc cần **chuyển trạng thái mượt** (đổi bài, nhanh dần, đục khi Pause) nên dùng FMOD: parameter và snapshot làm việc này gọn hơn nhiều so với tự viết bằng coroutine.
- **Event (Observer):** script gameplay chỉ phát event, âm thanh tự nghe. Thêm hay bỏ tiếng không phải sửa gameplay; thêm tiếng mới chỉ cần 1 event + 1 hàm trong AudioManager.
- Unity và FMOD chạy song song: camera có cả **Audio Listener** (Unity) và **Studio Listener** (FMOD). Setup Wizard của FMOD **không** tắt Unity Audio.

### 2.2 `AudioManager.cs`: tiếng hiệu ứng
| Kỹ thuật | Cách làm | Ý nghĩa |
|---|---|---|
| **Pool AudioSource** | `Awake` tạo sẵn 8 AudioSource con, `Play()` lấy cái kế tiếp theo vòng | Mỗi tiếng có pan/pitch riêng, không tạo/huỷ object khi chơi; quá 8 tiếng thì cắt tiếng cũ nhất (có kiểm soát) |
| **Pan theo vị trí** | `PanOf(pos)`: `Camera.WorldToViewportPoint(pos).x` (0..1) → `x*2−1` (−1..1), nhân `panAmount` 0.8 | Game 2D không có không gian 3D, nên dùng **stereo pan**: block bên trái nghe ở tai trái |
| **Pitch theo chuỗi bước** | Mỗi ô đi được trong 1 lần kéo tăng 1 bậc trong `Scale {0,1,2,3,4}` nửa cung, `pitch = 2^(n/12)`; nhấc block mới thì về 0. Thêm lệch ngẫu nhiên ±2% | Kéo càng xa tiếng càng cao, người chơi "nghe" được độ dài nước đi; tối đa +4 nửa cung để không chói |
| **Chống phát dồn** | `moveMinGap` 0.09 s giữa 2 tiếng đi; `blockedCooldown` 0.25 s | Kéo nhanh qua nhiều ô trong 1 frame không thành tiếng rè |
| **3 tiếng chạm khác nhau** | Nút: `PlayClick` ở On Click. Block: `OnLifted` → pick. Nền: `LateUpdate` thấy có nhấn trong frame, **không** nhấc block và ô trên cùng dưới ngón tay **không** phải `Selectable` (raycast `EventSystem`) → tap | Mỗi lần chạm đúng 1 tiếng, không bao giờ 2 tiếng chồng nhau. Dùng `LateUpdate` vì lúc đó mọi `Update` (kể cả nhấc block) đã chạy xong |
| **Ăn đúng lúc chạm cửa** | `BlockEaterEffects.Play()` phát `OnEnterDoor(pos)` ngay lúc block vào cửa → tiếng `eat` có pan. `OnBlockEaten` (cuối hiệu ứng 2 s) → mèo kêu | Trước đây tiếng ăn trễ 2 giây vì nghe event cuối hiệu ứng |
| **Tích tắc 10 giây cuối** | `OnTimeChanged`: `sec = CeilToInt(time)`, chỉ phát khi `sec ≤ 10` và khác giây trước; vào màn mới đặt lại | Đúng 10 tiếng. Pause đặt `timeScale = 0` nên giờ đứng yên, tự hết tick |
| **Thắng** | `Invoke(PlayWin, 0.35f)` | Chờ mèo kêu xong 1 nhịp rồi mới phát nhạc thắng, hai tiếng không lấp nhau |
| **Tắt tiếng** | `Play()` và tiếng mèo kiểm tra `GameSettings.SoundOn` | Công tắc Sound trong Settings, lưu PlayerPrefs |
| **Tạm tắt** | Ô `Blocked` để trống (code vẫn còn) | Tiếng đụng tường tạm bỏ vì nghe khó chịu |

Âm lượng khi phát (đã cân theo RMS đo được): tap 0.5, move 0.35 (lặp nhiều nhất nên nhỏ nhất), eat 0.7, tick 0.7, pick 0.8, win/lose 1.0 (to nhất).

### 2.2b `Sfx.cs`: một cổng chung cho tiếng sự kiện (mechanic, booster, mua bán)
- `enum SfxType` liệt kê mọi tiếng sự kiện; chỗ nào cần tiếng chỉ gọi `Sfx.Play(SfxType.IceBreak, viTri)`. `Sfx` phát event `OnPlay(type, pos)`, `AudioManager.HandleSfx` nghe rồi tra bảng `eventClips` (loại → file + âm lượng) và phát có pan theo vị trí.
- `Sfx.PlayDelayed(type, pos, delay)` (DOTween `DelayedCall`): phát trễ để khớp hình, ví dụ chìa bay tới ổ khoá mới kêu.
- Lợi ích: code hiệu ứng/gameplay không cần biết AudioManager; thêm tiếng mới = thêm 1 dòng enum + 1 dòng bảng clip. Đây là điểm "dễ mở rộng" của hệ thống.

| SfxType | Gọi từ | File (âm lượng) |
|---|---|---|
| IceCrack / IceBreak | `MechanicFeel`, `DoorMechanic` | `SFX/Mechanic/mechanic_icebreak_01` (0.35 khi nứt, 0.9 khi vỡ hẳn) |
| LockTick / Unlock | `MechanicFeel` (trễ theo lúc chìa bay tới) | `reward_star_01` (0.6) / `mechanic_unlock_01` (0.9) |
| KeyCollect | `MechanicFeel` | `reward_unlock_01` (0.7) |
| LayerPeel | `MechanicFeel` | `block_drop_01` (0.8) |
| BoosterHourglass / Magnet / Wand | `BoosterFeel` | `booster_hourglass_01` / `booster_magnet_01` / `booster_wand_01` (0.9) |
| BoosterShuffle | `BoosterManager` | `ui_whoosh_01` (0.9) |
| BoosterSelect / BoosterDeny | `BoosterManager` / `BoosterFeel` | `magic_spellready_01` (0.7) / `magic_fizzle_01` (0.6) |
| Buy / NewBooster | `BoosterManager` | `shop_buy_01` (0.8) / `reward_unlock_02` (0.9) |
| Popup | `MiniPopup.Show` (popup giới thiệu mechanic, booster mới…) | `ui_popup_01` (0.5) |
| LockedTap | `BlockMechanic.DenyTap` khi chạm khối đang khoá / đóng băng (khối nảy + rung, ổ khoá lắc) | `ui_cancel_01` (0.6) |

| WrongDoor | `DragController.Update`: đẩy khối vào cửa sai màu giữ đủ 0.3 s, cùng lúc mèo lắc đầu (`DoorFeel.Wrong`) | `ui_back_01` (0.6), pan theo vị trí cửa |

Ổ khoá chỉ kêu "tách" (LockTick) khi **số chìa của chính nó tăng**; khối khác thoát qua cửa thì ổ khoá đứng yên.

Bảng file gán bằng `Tools > Meowgical > Assign Audio Clips` (ghi vào ô `eventClips` của AudioManager rồi lưu scene).

### 2.3 `MusicFMOD.cs` + project FMOD `FMOD/MeowgicalBlocksSFX`
| Thành phần FMOD | Thiết lập trong Studio | Code điều khiển |
|---|---|---|
| `event:/Music/Menu` | Nhạc School (Magic Box), loop region | `PlayMusic(menuMusic)` khi mở game và `OnLevelStop` |
| `event:/Music/Game` | Nhạc Start Room, Async + Loop; parameter **Tension** (0..1, Local) tự động hoá **Pitch** của nhạc 0 → +2 nửa cung và hạ nhẹ âm lượng | `OnLevelStart` phát bài; `OnTimeChanged`: `Tension = 1 − Clamp01(timeLeft / 30)` → 30 giây cuối nhạc nhanh và cao dần |
| `snapshot:/Pause` | Bus Music: Multiband EQ lowpass 22 kHz → **800 Hz**, −6 dB | `OnPaused` bật, `OnResumed` tắt (Resume/Restart/Home đều đi qua `ClosePopup`) |
| `snapshot:/Duck` | Bus Music −16 dB | `OnGameEnd` bật, vào màn / về Home tắt |
| `event:/Music/SFX/Meow` | **Multi Instrument** (Shuffle) các file mèo, **Random Pitch** ~1 nửa cung, **Cooldown** 0.5 s, **Max Instances** 2; đã cân volume từng tiếng theo RMS đo được (các file chênh nhau tới 22 dB) | `RuntimeManager.PlayOneShot(meow)` khi ăn xong |

Chi tiết code:
- `PlayMusic` bỏ qua nếu đang phát đúng bài (so `Guid`) → Restart không phát lại từ đầu.
- `StopMusic`: `stop(ALLOWFADEOUT)` + `release()` + `clearHandle()` → không rò EventInstance khi đổi bài nhiều lần.
- Snapshot cũng là EventInstance: `start()` để bật, `stop()` + `release()` để tắt. `HandleLevelStart/Stop` gỡ cả 2 snapshot cho chắc.
- `Update`: event dừng hẳn (bài không có loop region) thì `start()` lại.
- Công tắc Music: `music.setVolume(MusicOn ? 1 : 0)`, đổi ngay khi `GameSettings.OnChanged`.
- FMOD không theo `Time.timeScale`, nên Pause không tự dừng nhạc → snapshot Pause là cách đúng.
- Sửa trong FMOD Studio → **File → Build** → Unity **FMOD → Refresh Banks**. Bank nằm trong `Assets/StreamingAssets`.

### 2.3b Cài đặt âm lượng (Settings ở Main menu)
| Điều khiển | Lưu ở `GameSettings` | Áp vào đâu |
|---|---|---|
| Công tắc **Sound** + thanh trượt cùng hàng | `SoundOn`, `SfxVolume` (0..1) | `AudioManager.Play`: `volume × SfxVolume`; tiếng mèo FMOD: tạo instance rồi `setVolume(SfxVolume)` |
| Công tắc **Music** + thanh trượt cùng hàng | `MusicOn`, `MusicVolume` | `MusicFMOD`: `music.setVolume(MusicGain)` với `MusicGain = MusicOn ? MusicVolume : 0` |
| Thanh trượt **Volume** (tổng) | `MasterVolume` | `AudioListener.volume` (mọi tiếng Unity) + `RuntimeManager.GetBus("bus:/").setVolume` (master bus FMOD: nhạc, mèo) |

- Thả tay khỏi thanh **SFX** thì phát 1 tiếng click mẫu ở mức vừa chọn (`EventTrigger` PointerUp), vì tiếng hiệu ứng không phát liên tục như nhạc nên phải có tiếng mẫu mới nghe được mức to nhỏ.
- Kéo thanh trượt bắn `GameSettings.OnChanged` → áp **ngay** lên bài đang phát. Lúc kéo chỉ `PlayerPrefs.SetFloat` (bộ nhớ); đóng popup mới `PlayerPrefs.Save()` (ghi đĩa 1 lần, không ghi liên tục mỗi khung hình).
- **Phân nhóm âm thanh:** nhạc đi qua bus `Music` của FMOD, tiếng hiệu ứng có hệ số `SfxVolume` riêng, âm lượng tổng nhân lên cả hai hệ (Unity listener + FMOD master bus).
- Ảnh nền `Resources/Settings/SettingsVolume.png` = ảnh Figma chèn thêm 1 hàng kem 44px dưới Vibrate cho hàng Volume; thanh trượt dựng bằng UI `Slider` (rãnh kem viền nâu, phần đã kéo màu cam, núm tròn trắng) theo màu công tắc Figma.

### 2.4 So sánh 2 cách làm biến thể tiếng (hay bị hỏi)
| | Tiếng đi của block (Unity) | Tiếng mèo (FMOD) |
|---|---|---|
| Chọn ngẫu nhiên | `Random.Range` trên mảng clip (hiện dùng 1 clip) | Multi Instrument, Shuffle |
| Lệch cao độ | Code: chuỗi bước + ±2% | Modulator Random Pitch |
| Giới hạn | `moveMinGap` trong code | Cooldown, Max Instances |
| Ưu điểm | Gắn với logic chơi (chuỗi bước, vị trí) | Người làm âm thanh tự chỉnh, không sửa code |

### 2.5 Kịch bản demo (5 phút, đeo tai nghe)
1. Mở game: nhạc menu. Chạm nền nghe **tap**, bấm nút nghe **click** (khác nhau, không chồng).
2. Vào màn: nhạc đổi sang gameplay. Nhấc block nghe **pick**; kéo một mạch qua nhiều ô nghe **cao dần**.
3. Kéo block ở mép trái rồi mép phải: tiếng lệch **tai trái / tai phải** (pan).
4. Đưa block vào cửa: tiếng **ăn ngay lúc chạm**, ăn xong **mèo kêu** (mỗi lần một tiếng khác).
5. Bấm **Pause**: nhạc đục và nhỏ (snapshot lowpass). Resume: trở lại.
6. Chơi level `LevelTestLose` (5 giây) hoặc đợi tới 30 giây cuối: nhạc **nhanh dần**; 10 giây cuối có **tích tắc**; thua → nhạc lùi xuống (Duck), tiếng thua nổi lên.
7. **Live Update:** để game chạy, FMOD Studio chọn **File → Connect to Game**, mở event Game: thanh **Tension** chạy theo đồng hồ của game; bấm Pause thấy snapshot Pause bật.
8. Mở Settings ở Main menu: kéo thanh **Music** thấy nhạc nhỏ dần ngay; kéo **Volume** (tổng) cả nhạc lẫn tiếng đều nhỏ; tắt Sound / Music có tác dụng ngay; tắt mở lại game vẫn giữ.
9. Level có băng / khoá / chìa / Layer: nghe băng nứt rồi vỡ, chìa bay tới ổ khoá thì "tách", đủ chìa thì khoá bật; dùng Hourglass / Magnet / Wand / Shuffle mỗi cái một tiếng, bấm booster không dùng được nghe tiếng "xì".

### 2.6 Câu hỏi có thể gặp
- *Sao không dùng 1 AudioSource + PlayOneShot?* PlayOneShot dùng chung pan/pitch của source; muốn mỗi tiếng có pan theo vị trí và pitch riêng thì cần nhiều source → pool.
- *Sao pool mà không tạo AudioSource mới mỗi lần?* Tạo/huỷ liên tục sinh rác bộ nhớ (GC) và object trong Hierarchy; pool tạo 1 lần.
- *Pan tính thế nào?* Vị trí thế giới → toạ độ viewport (0..1 theo bề ngang màn hình) → −1..1.
- *Pitch theo chuỗi bước là gì?* Mỗi ô đi liên tiếp tăng 1 nửa cung, `pitch = 2^(nửa cung/12)` (công thức tần số âm nhạc: tăng 12 nửa cung = gấp đôi tần số).
- *Parameter Tension đi từ đâu?* `GameManager.OnTimeChanged` → `MusicFMOD.HandleTime` → `setParameterByName("Tension", …)`; trong FMOD, Tension tự động hoá Pitch của nhạc.
- *Snapshot khác chỉnh âm lượng bằng code thế nào?* Snapshot chỉnh nhiều thuộc tính cùng lúc (âm lượng + bộ lọc) trên cả bus, có fade, và người làm âm thanh chỉnh trong Studio không cần sửa code.
- *Sao tiếng tích tắc tự dừng khi Pause?* Tick dựa vào số giây còn lại; Pause đặt `timeScale = 0` nên thời gian không giảm.
- *Chống chồng tiếng thế nào?* `moveMinGap`, `blockedCooldown`, pool 8 source, Cooldown + Max Instances của FMOD, mỗi lần chạm chỉ 1 tiếng.

### 2.7 Còn thiếu (09/12/2026)
- Chạy `Tools > Meowgical > Assign Audio Clips` để bảng `eventClips` được gán và lưu vào scene (lúc 08:17 scene đã lưu chưa có bảng này, nên tiếng mechanic/booster chưa phát).
- `SfxType.Popup` đã có file nhưng chưa chỗ nào gọi: thêm `Sfx.Play(SfxType.Popup)` trong `PopupPop.OnEnable` (hoặc chỉ cho PausePanel).

### Tiếng thua (`lose_meow_poof.wav`, tự ghép)
1. Tiếng phép "xì" (`fizzle`) ở đầu, cho cảm giác "phép thất bại".
2. Tiếng "thua" kiểu hoạt hình (Mixkit, đi xuống Sol → Fa → Đô).
3. Tiếng mèo hạ khoảng 2.7 nửa cung để rơi đúng nốt Đô, cao hơn tiếng nền một quãng tám, nên hai tiếng hoà vào nhau.

## 3. Nguồn âm thanh và giấy phép
Thư mục `Audio` chia theo chức năng (`Music/Menu`, `Music/Gameplay`, `SFX/UI`, `SFX/Block`, `SFX/Result`, `SFX/Cat`, `SFX/Timer`, …). Bảng đầy đủ tên mới → tên gốc → nguồn → giấy phép: `Audio/CREDITS.md`; bản giấy phép gốc: `Audio/_Licenses/`.

| File đang dùng | Nguồn | Giấy phép |
|---|---|---|
| `music_menu_01_school`, `music_game_01_startroom` | Magic Box (ognomo) | Miễn phí, không cần ghi công |
| `ui_click_01`, `ui_click_02`, `block_pick_01`, `block_eat_01` | Softpop (Khurdbeen) | CC0 |
| `block_move_01`, `result_win_01`, `cat_meow_04`, `cat_meow_05` | Mixkit | Mixkit Free License, không cần ghi công |
| `timer_tick_01` | Interface Sounds (Kenney) | CC0 |
| `cat_meow_01..03` | Pixabay | Pixabay Content License, không cần ghi công |
| `result_lose_01_meowpoof` | Tự ghép (Willosuna Magic Spells + Mixkit + tiếng mèo) | Theo các nguồn gốc |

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

---

## Xu, Tim, xu bay, âm thanh Setting — 09/12/2026

- **Tim** (`Core/Lives.cs`): tối đa 5. Thua / Restart giữa chừng / về Home giữa chừng => -1 tim. 20 phút hồi 1 tim (tính cả lúc tắt game). Hết tim: bấm Play hiện popup mua đầy tim 200 xu (`UI/LivesPopup.cs`).
- **Ô xu / ô tim** (`UI/CounterDisplay.cs`): ảnh Figma có vẽ sẵn số => dùng bản `_blank.png` (đã xoá số), số thật là chữ TMP "Number". Nút "+": ô tim mở popup mua tim, ô xu báo "Shop coming soon".
- **Xu bay** (`UI/CoinFly.cs`): thắng level thì xu chưa cộng ngay. Bấm Next / X2 / Home ở popup Win => xu bung ra từ nút rồi bay vào ô xu, mỗi đồng tới nơi cộng phần của nó (số tăng dần + ô nảy + tiếng xu). X2 = nhận gấp đôi.
- **Âm thanh**: thêm `SfxType.Click / Toggle / CoinArrive / LifeLost`. Nút dựng bằng code (Settings, popup nhỏ, Profile) gọi `Sfx.Play(SfxType.Click)`; công tắc Settings gọi `SfxType.Toggle` (kêu trước khi đổi để tắt Sound vẫn nghe tiếng gạt).
- Sửa lỗi: nút Home ở popup Thắng/Thua (gọi `HomeFromPause`) trước đây không làm gì vì popup Pause không mở.
- Nối lại scene: `Tools > Meowgical > Setup Coins and Lives`, `Tools > Meowgical > Assign Audio Clips`.
- Thử nhanh khi Play: `Debug Flow > 11 Force Win`, `12 Force Lose`, `13 Press Next`, `14 Coins and Lives`.
