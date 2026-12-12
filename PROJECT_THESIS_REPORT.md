# BÁO CÁO KỸ THUẬT DỰ ÁN THE CORPSE BESIDE MY BED

**Tài liệu nguồn phục vụ viết khóa luận tốt nghiệp ngành Công nghệ thông tin**  
**Ngày khảo sát:** 23/11/2026, múi giờ Asia/Saigon. **Cập nhật hiện trạng:** 13/12/2026 (mục 0).  
**Thư mục dự án:** `G:\Unity Project\The Corpse Beside My Bed`.

Tài liệu mô tả hiện trạng tìm thấy trong mã C#, cấu hình Unity, scene, prefab, tài nguyên và báo cáo kiểm thử đã lưu. Đây là tài liệu kỹ thuật đầu vào, chưa phải bản khóa luận được định dạng hoàn chỉnh. Không sử dụng tài liệu thiết kế làm bằng chứng duy nhất cho việc một chức năng đã tồn tại.

### Quy ước về bằng chứng và mức hoàn thiện

- **Đã cài đặt:** tìm thấy logic thực thi và, khi đã kiểm tra, liên kết dữ liệu/component trong scene. Cụm từ này không tự động có nghĩa là đã chơi thử thành công phiên bản hiện tại.
- **Cài đặt một phần:** có khung hoặc logic nhưng thiếu nội dung, âm thanh, liên kết hoặc khâu hoàn thiện cụ thể.
- **Chưa tìm thấy / đề xuất:** không có đủ bằng chứng cài đặt trong phạm vi khảo sát. Các hướng phát triển ở mục 12 là đề xuất, không phải cam kết trong kế hoạch gốc.
- **Kết quả lưu sẵn:** JSON/ảnh/tài liệu nằm trong các thư mục `Validation`. Chúng phản ánh một lần kiểm tra trước đó; không được coi là kết quả chạy mới ngày khảo sát.
- **Xác minh trực tiếp hiện tại:** các truy vấn chỉ đọc qua Unity plugin về Editor, scene đang mở, hierarchy, Inspector và cấu hình build. Không vào Play Mode, không chạy lại gameplay, không build, không chạy các fixture trong phiên khảo sát này.

Khi bắt đầu khảo sát, Git đã ghi nhận thay đổi ở `Assets/Scenes/BedroomPrototype_PlayerFigure.unity` và `Assets/BedroomPrototype/Fonts/BeVietnamPro/BeVietnamPro-Regular SDF.asset`. Đây là thay đổi có sẵn. Công việc lập báo cáo chỉ tạo tệp Markdown này.

## 0. Cập nhật hiện trạng đến 13/12/2026

Phần này ghi lại các thay đổi sau ngày khảo sát (23/11/2026), lấy từ lịch sử commit trên nhánh `room-art-pass` (đã gộp vào `main`) và báo cáo nhiệm vụ `Docs/Tasks/REPORT.md` (T9–T22). Khi một con số ở các mục sau mâu thuẫn với bảng dưới đây, **ưu tiên bảng dưới đây**. Các mục 6.5, 6.11 và 7.1 có thêm ghi chú cập nhật tại chỗ.

| Hạng mục | Hiện trạng mới | Nguồn |
|---|---|---|
| Độ dài đêm | Tùy chọn trong Cài đặt và menu tạm dừng: Ngắn 2 phút / Vừa 3 phút (mặc định) / Đầy đủ 5 phút. Asset lịch vẫn giữ `nightSeconds = 300` làm mốc. | T21 `51a3fb5` |
| Nhịp xuất hiện | Mọi khoảng chờ giữa các lượt (initialDelay, opportunityInterval, recoveryInterval, cooldown riêng của quái) nhân hệ số 0,4 / 0,6 / 1 theo độ dài đêm, sàn 2 giây; thời gian bên trong một lượt tấn công không đổi. | T21 |
| Lịch ở mức Đầy đủ | Lượt đầu 10 / 8 / 8 giây; khoảng cơ hội 10–16 / 7–15 / 5–12 giây; khoảng yên tĩnh 30–40 / 28–36 / 22–30 giây (đêm 1 / 2 / 3). Xác chết: lượt đầu 12 giây, cooldown 12–20 giây. | T21 |
| Kết quả mô phỏng (seed 12345) | Lượt đầu / số lượt: Đầy đủ 10 s / 7, 8 s / 13, 8 s / 14; Vừa 6 s / 5, 4,9 s / 12, 4,8 s / 12; Ngắn 4 s / 4, 3,2 s / 9, 3,2 s / 13. Mọi quái vật của đêm đều xuất hiện ở mọi độ dài. | `Development/Checks/NightLengths.txt` (lần chạy 13/12/2026) |
| Rời giường | Đứng khi cửa bắt đầu mở hoặc khi quái gầm giường sắp trồi ra: thua ngay. Đứng 12 giây: tiếng sàn và tiếng thở cảnh báo; 18 giây: director buộc quái cửa hoặc gầm giường bắt đầu. Quái gầm giường có đòn tấn công người đang đứng (`Mouth_AttackStanding`). | T14 `69c43c7`, T16 `be22457` |
| Xác chết đêm 3 | Animator trên `CorpseGlass` chỉ bật trong lượt tấn công. Năm clip làm trong Blender: Beckon 5 s, Reach 4 s (lật nghiêng, lết lại gần, tay phải chộp vai), Struggle 2 s lặp (hai cú giật), Retreat 1,17 s (kết thúc đúng tư thế cảnh), Jumpscare 0,75 s. Mã xoay đầu `LookRotation` và mã tay cũ đã bị xóa. Surrender: 1,5 s Struggle ×1,4 → Jumpscare + âm `Corpse_Jumpscare.wav` → cắt đen → màn hình thua (≈ 2,67 s). | T20 `5bed6d0`, T22 `2d72da6` |
| Cảm giác chống cự | Hai cú giật mỗi chu kỳ Struggle: camera kéo 4 cm và 3° về phía xác chết, `Corpse_Tug.wav` ở tay, tiếng gắng sức, viền màn hình tối; tim đập nhanh từ đầu Reach; độ nhạy chuột ×0,35; thoát được thì có tiếng thở hắt và camera bật lùi. | T20 |
| Quy trình clip xác chết | `CorpseExportProbe` xuất tư thế/khung xương ra JSON + OBJ; dựng lại trong Blender (sai lệch ≤ 0,02 cm); clip xuất FBX chỉ khung xương; `Build Corpse Clips` tính độ lệch không gian cha cho từng xương và ghi `.anim`. Kiểm thử chặn bước xoay > 80°/khung (lỗi lật cẳng tay 139–169° đã sửa). | T18 `191d5de`, T20, T22 |
| Ngày 3 | Nhấn E ở đầu giường → đứng cúi nhìn (≈ 58°, FOV 28, nhìn quanh ±7°); giữ chuột trái và kéo mảnh kính theo hướng bất kỳ, ≈ 120 px (ở 1080p) thì bật ra, thả giữa chừng giữ một nửa tiến độ. Không chạm mảnh nào 2 s thì mảnh gần con trỏ nhất nhấp nháy. **Xác chết cựa mình** (13/12): từ mảnh thứ hai, hít vào + kính rung 0,75 s (báo trước), rồi thở ra + mặt rung 1,1 s; đang giữ mảnh lúc đó thì mảnh bật về 0, tiếng nứt, khung hình giật; lần đầu có suy nghĩ `d3.pry.stir`. Khoảng cách giữa các lần 5,5 → 2,6 s (±30 %) theo số mảnh đã gỡ. Tham số trên `FacePryActivity` (`stirs`, `stirInterval`, …). | T19 `513b5c0`, 13/12 |
| Laptop, bàn học | Laptop chỉ dùng ở ngày 1 (ngày 2–3 không có lời nhắc, không mở được). Vùng ngồi vào bàn thu nhỏ còn mặt ghế và mép trước bàn. Chữ gỡ lỗi chỉ hiện khi bật chế độ nhà phát triển và mở overlay F3–F6. | T19 |
| Cài đặt | Thêm Cường độ ánh sáng (50–200%) và Độ dài đêm. Trong menu tạm dừng, mục có giá trị nhấp nửa trái để giảm, nửa phải để tăng, chuột phải và con lăn cũng dùng được. | T12 `a4df906`, T21 |
| Chọn chương | Nút Chọn chương ở màn hình chính: Ngày 1–3, Đêm 1–3; các ngày trước được coi như đã bỏ qua (lựa chọn đầu tiên). Vào thẳng đêm: tắt đèn trần và áp ánh sáng ban đêm ngay (`EnterNight(immediate)`), sửa lỗi phòng sáng như ban ngày (13/12). | T21, 13/12 |
| Quái vật | Mô hình và clip theo trạng thái làm trong Blender trên căn phòng xuất từ Unity (T11). Cửa sổ: Emerge, LeanIn, Stare, Flinch, Attack; gầm giường: Emerge, Exposed, Retreat, Attack, AttackStanding. Root không di chuyển. | T10 `d75f928`, T13 `335e7d2` |
| Quái gầm giường – tín hiệu | `UnderTheBedMonster/Mouth_Exposed.wav` (tổng hợp, 6 s lặp liền mạch: răng va lập cập + nghiến răng, không im lặng quá ~0,4 s) trong ô `exposed` của UnderBedNight1–3; `loopExposed` bật: lặp từ lúc lộ diện đến khi lượt kết thúc (`ReturnDormant` dừng), im lặng = có thể bỏ chăn. | 13/12 |
| Phòng thủ sai cách | `BedroomEncounterDirector.LateUpdate`: trong thời điểm cần phản ứng của một quái (cửa Listening, cửa sổ AttackWarning, gầm giường FullyExposed/PlayerHiding/Retreat, xác chết Reaching), nhấn mới R / F (bật) / Space / Q mà không quái nào **đang trong lượt** (kể cả giai đoạn cảnh báo) dùng phím đó: đêm 1 cảnh báo một lần mỗi đêm (rung + cue `cue.wrongDefense`), đêm 2–3 quái đó tấn công (`FailWrongDefense()`). Phím đang giữ và tắt đèn pin không tính. | 13/12 |
| Âm thanh mới | `Door_Slam`, `Door_Bang`, `Corpse_Jumpscare`, `Corpse_Tug`, `Mouth_Exposed`, `Breath_In/Out` ngắn, ambience ban đêm điện tử, tiếng đèn pin; ghi công trong `Audios/CREDITS_Audio.md`. Bảy MP3 quái vật gốc vẫn chưa rõ nguồn. | T8, T12, T15, T20 |
| Kiểm thử (lần chạy gần nhất) | 13/12: Door 32, Window 50, UnderBed 42, MonsterAudio 61, CorpseCoordination 39, DefenseOverlap 25, DefenseResource 52, NightPacing 51, Chapter 45, FacePry 33, WrongDefense 16 (mới). Trước đó: Narrative 93, PixelUi 661, BedroomFlow 76, NightStateRepair 107, OutOfBed 76, DeskControl 26, TextCleanup 26, SilentScheduling 33. Tất cả PASS (19 bộ, 1.544 kiểm tra). Menu Tools/Bedroom: Build Windows, Run Windows Build, Run checks from queue file (`Development/Checks/queue.txt`), Continue check queue. BedroomFlow và NightStateRepair so sánh chuỗi tiếng Anh nên phải chạy ở ngôn ngữ English. | T19–T22 |

## 1. Tổng quan đề tài

### 1.1. Bài toán và phạm vi hiện thực

**The Corpse Beside My Bed** là trò chơi kinh dị tâm lý 3D, góc nhìn thứ nhất, với không gian chính là phòng ngủ. Vòng chơi hiện tại được tổ chức thành ba ngày và ba đêm. Ban ngày, người chơi thức dậy, di chuyển trong phòng, ngồi vào bàn, đọc/trả lời tin nhắn trên laptop và đối thoại với The Truth. Sau khi hoàn thành mục tiêu bắt buộc và tắt đèn trần, người chơi có thể lên giường. Ban đêm, người chơi quan sát các vị trí nguy hiểm, nhận biết tín hiệu và dùng đúng thao tác phòng vệ để sống tới 6 giờ sáng.

Bằng chứng chính: `MorningContent.days`, `MorningTaskManager.BeginNextDay()`, `BedroomPhaseController`, `PrototypeNightManager`, `BedroomEncounterDirector` và bốn controller gặp quái vật. Cả chuyển ngày lẫn giao diện kết quả đều giới hạn tối đa ba ngày bằng `Mathf.Min(3, content.days.Length)`.

Điểm nhấn triển khai là sự kết hợp giữa tiến trình hội thoại ban ngày, biến đổi ánh sáng theo mốc cốt truyện, bộ lập lịch nguy hiểm ban đêm, tài nguyên phòng vệ và sự kiện xác chết ở đêm 3. Các quái vật dùng máy trạng thái và chuyển động theo anchor; chưa có bằng chứng chúng sử dụng tìm đường NavMesh hoặc mô hình học máy.

### 1.2. Scene và điểm vào trò chơi

| Scene | Vai trò xác minh được |
|---|---|
| `Assets/Scenes/MainMenu.unity` | Scene đầu tiên được bật trong Build Settings; `MainMenuController` cung cấp Play, Settings, Quit |
| `Assets/Scenes/BedroomPrototype_PlayerFigure.unity` | Scene gameplay được bật trong build; cũng là scene đang mở khi khảo sát |
| `Assets/Scenes/BedroomPrototype.unity` | Scene khác có trong dự án, không nằm trong danh sách build được bật |
| `Assets/Scenes/Test_Protagonist.unity` | Scene có tên phục vụ thử nhân vật; không nằm trong danh sách build được bật |
| `Assets/Scenes/SampleScene.unity` | Scene mẫu còn trên đĩa; không phải điểm vào build hiện tại |

`MainMenuController.LoadGame()` nạp scene có tên mặc định `BedroomPrototype_PlayerFigure` bằng `SceneManager.LoadScene()`. Không có bằng chứng mỗi ngày hoặc mỗi đêm là một scene riêng; luồng ba ngày được điều phối trong scene phòng ngủ.

### 1.3. Những điều chưa thể kết luận

Chưa xác minh một bản phát hành độc lập hoạt động trọn vẹn, hiệu năng trên phần cứng mục tiêu, độ cân bằng của các đêm dài đầy đủ, độ dễ đọc cuối cùng, mức độ gây sợ, độ thoải mái camera hay chất lượng âm thanh khi nghe bằng tai nghe. Không có dữ liệu nghiên cứu người dùng hoặc khảo sát học thuật được tạo ra trong lần phân tích này.

## 2. Công nghệ và công cụ sử dụng

### 2.1. Cấu hình nền tảng

| Hạng mục | Hiện trạng | Nguồn |
|---|---|---|
| Unity Editor | `6000.4.1f1`, revision `8535861f39e1` | `ProjectSettings/ProjectVersion.txt`; Editor status trực tiếp |
| Ngôn ngữ gameplay | C# | Các tệp `.cs` trong `Assets/BedroomPrototype` |
| Render pipeline | Universal Render Pipeline; gói `17.4.0` | `Packages/manifest.json`; `Assets/Settings/PC_RPAsset.asset` |
| Pipeline mặc định | `PC_RPAsset` tại `Assets/Settings/PC_RPAsset.asset` | Graphics settings trực tiếp và `ProjectSettings/GraphicsSettings.asset` |
| Input | Input System `1.19.0`, `activeInputHandler: 1` | Manifest; `ProjectSettings/ProjectSettings.asset` |
| Input asset | `Assets/InputSystem_Actions.inputactions` | Liên kết Inspector của `BedroomPlayerController` |
| UI | uGUI, TextMeshPro; UI laptop được dựng bằng C# và render lên màn hình 3D | `BedroomGameUI`, `LaptopChatUI` |
| Localization | Unity Localization `1.5.13`, locale `en` và `vi` | Manifest; `Assets/BedroomPrototype/Localization` |
| Nền tảng build đang chọn | `StandaloneWindows64`, nhóm `Standalone` | `build_get_settings` trực tiếp |
| Backend/API | `Mono2x`, `NET_Standard_2_0` theo công cụ đọc PlayerSettings | `settings_player_get` trực tiếp |
| Tên và phiên bản sản phẩm | `The Corpse Beside My Bed`, `0.1.0`; company `DefaultCompany` | PlayerSettings trực tiếp |
| Chế độ build | Development Build và Script Debugging đang tắt | Build settings trực tiếp |

Các thiết lập trên là cấu hình, không phải bằng chứng đã build thành công. Trường `il2CppCodeGeneration: OptimizeSpeed` xuất hiện trong Build Settings nhưng backend đang đọc được là Mono; không được suy ra dự án đang dùng IL2CPP từ trường đó.

`PC_RPAsset.asset` có depth texture, opaque texture và HDR bật, render scale bằng 1, main/additional light shadows được hỗ trợ. Các giá trị này mô tả asset pipeline mặc định; báo cáo không chứng minh toàn bộ hiệu ứng hậu kỳ đang được sử dụng trong hình ảnh cuối cùng.

### 2.2. Gói và phụ thuộc đáng chú ý

Các phiên bản dưới đây là phụ thuộc trực tiếp trong `Packages/manifest.json`:

| Gói | Phiên bản | Ý nghĩa trong phạm vi khảo sát |
|---|---|---|
| `com.unity.render-pipelines.universal` | `17.4.0` | Pipeline đồ họa của dự án |
| `com.unity.inputsystem` | `1.19.0` | Di chuyển, tương tác, phòng vệ và điều hướng UI |
| `com.unity.localization` | `1.5.13` | Bảng chuỗi và chọn ngôn ngữ |
| `com.unity.ugui` | `2.0.0` | Canvas, Button, EventSystem |
| `com.unity.test-framework` | `1.6.0` | Gói công cụ kiểm thử; các kiểm thử riêng tìm thấy chủ yếu là MonoBehaviour coroutine |
| `com.unity.pipeline` | `0.9.1-exp.1` | Kết nối công cụ với Editor; truy vấn trạng thái và component |
| `com.unity.formats.fbx` | `5.1.7` | Công cụ liên quan FBX |
| `com.unity.ai.navigation` | `2.0.11` | Đã cài gói; chưa tìm thấy dùng NavMesh trong AI gameplay đang phân tích |
| `com.unity.ai.assistant` | `2.21.0-pre.1` | Công cụ Editor; không phải bằng chứng AI quái vật dùng AI Assistant |
| `com.unity.ai.inference` | `2.6.1` | Đã cài; chưa thấy suy luận neural trong các encounter |
| `com.unity.timeline` | `1.8.11` | Đã cài; các chuyển cảnh cốt truyện đã đọc chủ yếu dùng coroutine |
| `com.unity.visualscripting` | `1.9.11` | Đã cài; logic gameplay được khảo sát nằm trong C# |
| `com.unity.multiplayer.center` | `1.0.1` | Đã cài; không chứng minh trò chơi có multiplayer |
| `com.unity.collab-proxy` | `2.11.4` | Công cụ quản lý phiên bản |
| Rider / Visual Studio integration | `3.0.39` / `2.0.27` | Tích hợp IDE |

Manifest còn khai báo các module Unity như audio, animation, physics, UI, particles và screencapture. `Packages/packages-lock.json` là nguồn bổ sung khi cần liệt kê phụ thuộc bắc cầu. Việc có gói trong manifest không có nghĩa mọi chức năng của gói đó đã được tích hợp vào trò chơi.

### 2.3. Cấu trúc dự án

```text
Assets/
  Scenes/                         MainMenu, BedroomPrototype_PlayerFigure và scene khác
  BedroomPrototype/
    Scripts/                      Điều khiển nhân vật, script nhìn prototype
    MainMenu/Scripts/             Menu và chọn ngôn ngữ
    Localization/                Settings, locales en/vi, các String Table
    Characters/                  Protagonist, Player, Corpse, TheTruth, prefab/mesh/controller
    Environment/                 Models, materials, textures, script DoorLightLeak
    Audios/                      Clip quái vật cửa, gầm giường, cửa sổ
    Fonts/                       BeVietnamPro, VT323 và tài nguyên font
    Gameplay/
      Scripts/                   Phase, clock, morning, interaction, UI, lighting
      Data/                      ThreeMorningPrototype.asset
      Animations/                PlayerDesk.controller, PlayerBed.controller
      UI/Laptop/                 LaptopChatUI, raycaster, vật liệu chữ
      UnderBed/                  Scripts, Config, Visuals, Validation
      Door/                      Scripts, Config, Visuals, Validation
      Window/                    Scripts, Config, Visuals, Validation
      Scheduling/                Bộ chọn, cấu hình từng đêm, thống kê, Validation
      Narrative/                 Hội thoại, mở đầu, corpse, reveal, Validation
      Resources/                 Kiểm thử tài nguyên phòng vệ, tài liệu, Validation
      MonsterAudio/              Kiểm thử, báo cáo ánh xạ âm thanh, Validation
  Settings/                      Pipeline và renderer settings
  Kevin Iglesias/                Tài nguyên chuyển động người được nhập
  TextMesh Pro/                  Tài nguyên TMP và shader đi kèm
Packages/                         Manifest và lock file
ProjectSettings/                  Cấu hình dự án
Logs/                             Log nhập tài nguyên/shader hiện có
```

Tên thư mục `Gameplay/Resources` trong trường hợp này chứa mã kiểm thử/tài liệu; không đủ để kết luận có một hệ thống quản lý tài nguyên gameplay bằng `Resources.Load`.

## 3. Kiến trúc phần mềm

### 3.1. Tổ chức trách nhiệm

Kiến trúc sử dụng component `MonoBehaviour`, liên kết Inspector, dữ liệu `ScriptableObject`, sự kiện C# và coroutine. Chưa thấy lớp có tên `GameManager` tổng quát; vai trò điều phối chính thuộc `BedroomPhaseController`. Đồng hồ đêm là `PrototypeNightManager`, không nên đổi tên thành một lớp `NightManager` không tồn tại khi vẽ UML.

| Thành phần thực tế | Trách nhiệm và điểm gọi chính |
|---|---|
| `BedroomPhaseController` | Pha sáng/đêm, tư thế, camera, fade, retry, sang ngày: `SitAtDesk()`, `StandUp()`, `GoToBed()`, `BeginNightGameplay()`, `LoseNight()`, `RetryNight()`, `NextMorning()` |
| `MorningTaskManager` | Tiến độ mục tiêu, chat, phản hồi The Truth, lựa chọn và biến cốt truyện: `ChooseChatReply()`, `LeaveChatOnRead()`, `ReplyToTruth()`, `CompleteObjective()` |
| `MorningContent : ScriptableObject` | Định nghĩa ngày, mục tiêu, liên hệ, hội thoại và nhánh phản hồi chat |
| `PrototypeNightManager` | `PrepareNight()`, `BeginNight()`, `StopNight()`, `Elapsed`, `Hour`, `Began`, `Won` |
| `BedroomPlayerController` | CharacterController, di chuyển, nhìn chuột, tốc độ đi/chạy |
| `PlayerInteractor` | Raycast, tìm `IInteractable`, kiểm tra điều kiện, một lần thực thi mỗi lần nhấn |
| `BedroomEncounterDirector` | Lập lịch, trọng số, cooldown, giữ chỗ encounter/phòng vệ/thao tác cửa sổ |
| `UnderBedMonsterAI`, `DoorMonsterEncounter`, `WindowMonsterEncounter` | Ba máy trạng thái nguy hiểm theo vị trí |
| `CorpseEncounterController` | Máy trạng thái xác chết đêm 3, lực kéo, Q liên tục và hiệu ứng camera |
| `BlanketController`, `HoldBreathController`, `NightFlashlightController` | Trạng thái và tài nguyên phòng vệ Space/R/F |
| `BedroomGameUI` và tệp partial `BedroomGameUI.Dialogue.cs` | HUD, hộp kết quả, hội thoại, lựa chọn, quyền sở hữu input |
| `LaptopChatUI` | Trình bày tin nhắn, trạng thái đã xem/đang gõ, lịch phát phản hồi, màn hình laptop |
| `MorningOpeningController`, `NightIntroductionController`, `CorpseGlassReveal` | Kịch bản mở sáng, giới thiệu từng đêm, sự kiện vỡ kính/lộ mặt |
| `TimeOfDayLightingController`, `RoomLightSwitch` | Ánh sáng theo tiến độ truyện và công tắc đèn trần |
| `GameText`, `GameSettings` | Tra chuỗi theo locale, cache, lưu lựa chọn ngôn ngữ |

### 3.2. Luồng dữ liệu và phụ thuộc

`PlayerInteractor` tìm component triển khai `IInteractable` trên collider hoặc các đối tượng cha. `BedroomInteractable` chuyển thao tác sang `BedroomPhaseController` hoặc `BedroomGameUI`. UI gửi lựa chọn sang `MorningTaskManager`; manager cập nhật `DayProgress`, phát `Changed`; bộ ánh sáng và laptop nhận sự kiện để cập nhật. `BedroomPhaseController.CanStartNight` kết hợp mục tiêu buổi sáng và trạng thái đèn trần.

Trong đêm, `PrototypeNightManager.Running` và `BedroomPhaseController.State` xác định gameplay có hoạt động không. Director chọn encounter hợp lệ; encounter xin quyền vào giai đoạn phòng vệ; controller phòng vệ đọc input, cập nhật tài nguyên. Thành công trả quyền cho director và tạo cooldown; thất bại kết thúc bằng `LoseNight()`. Khi đồng hồ đủ thời gian, sự kiện `Won` dẫn tới `OnNightWon()` và UI kết quả.

Đây là kiến trúc điều phối tập trung theo pha với các hành vi phân tách thành component. Các controller vẫn phụ thuộc trực tiếp khá nhiều vào `phases`, UI và director. Không có bằng chứng sử dụng một event bus toàn cục, dependency injection framework hoặc ECS cho gameplay.

### 3.3. Các sự kiện phục vụ mô tả thiết kế

| Nơi khai báo | Sự kiện thực tế |
|---|---|
| `BedroomPhaseController` | `PhaseChanged`, `NightPlayerStateChanged` |
| `MorningTaskManager` | `Changed` |
| `PrototypeNightManager` | `Began`, `Won` |
| `BlanketController` | `CoverStarted`, `CoverReleased` |
| `UnderBedMonsterAI` | `StateChanged`, `EncounterBegan`, `DefenseSucceeded`, `DefenseFailed`, `EncounterEnded`, `SafeToUncoverCue` |
| `HoldBreathController` | `Gasped` |
| `BedroomWindowPanel` | `Closed` |
| `TimeOfDayLightingController` | `StageChanged` |
| `BedroomGameUI` | `dialogueEvent : UnityEvent<string>` và các `DialogueEventBinding` |
| `MorningOpeningController` | `OpeningTruthIntroduction : UnityEvent` |

Không phải mọi chuyển trạng thái đều có event riêng. Chẳng hạn các controller Door/Window/Corpse chủ yếu cung cấp thuộc tính trạng thái và được cập nhật trong `Update()`; không nên thêm sự kiện giả vào sơ đồ lớp.

### 3.4. Lưu tiến độ

`MorningTaskManager` có danh sách `DayProgress`, `ChatProgress`, `Choice`, `StoryFlag`, `StoryValue` được đánh dấu serialize, phục vụ trạng thái phiên chơi và quan sát trong Inspector. Không tìm thấy luồng save/load tiến độ người chơi xuống tệp hay `PlayerPrefs` trong manager này. Retry giữ nguyên ngày và đi lại qua phần giới thiệu đêm; không nạp một save game trên đĩa.

`GameSettings.SetLanguage()` thực sự ghi `settings.language` vào `PlayerPrefs` và gọi `PlayerPrefs.Save()`. Vì vậy phải phân biệt **lưu tùy chọn ngôn ngữ đã có** với **lưu/tiếp tục tiến trình trò chơi chưa tìm thấy**. Các tệp có tên `SaveReloadCheck.json` kiểm tra scene/liên kết tài nguyên sau lưu và mở lại trong Editor, không chứng minh có hệ thống save game cho người chơi.

## 4. Phân tích chức năng

### 4.1. Ma trận hiện trạng

| Chức năng | Hiện trạng | Bằng chứng/giới hạn |
|---|---|---|
| Menu Play/Settings/Quit | Đã cài đặt trong mã và có scene build | `MainMenuController`, `SettingsPanel`; chưa chạy menu trong phiên khảo sát |
| Chọn Anh/Việt | Đã cài đặt | `LanguageSelector`, `GameSettings`, hai locale và sáu nhóm bảng chuỗi |
| Mở đầu tỉnh giấc ngày 1 | Đã cài đặt, nội dung âm thanh chưa đầy đủ | `MorningOpeningController`; day 1 enabled, day 2/3 disabled cho đoạn nằm mở mắt |
| Đi lại và tương tác | Đã cài đặt và có liên kết scene | `BedroomPlayerController`, `PlayerInteractor`, CharacterController |
| Ngồi bàn / rời ghế | Đã cài đặt | `SitAtDesk()`, `StandUp()`, coroutine camera/tư thế |
| Laptop, lựa chọn, bỏ tin đã xem | Đã cài đặt | `LaptopChatUI`, `MorningTaskManager`; âm thanh laptop chưa gán |
| Đối thoại The Truth buổi sáng | Đã cài đặt | `OpenTruth()`, `ReplyToTruth()`, `ThreeMorningPrototype.asset` |
| Giới thiệu riêng khi ngồi bàn lần đầu | Cài đặt một phần | Hook `OpeningTruthIntroduction` đang không có persistent listener; `openingTruthDialogue` trống |
| Hoàn thành mục tiêu và mở khóa giường | Đã cài đặt | Hai objective bắt buộc `laptop`, `truth`; `BedUnlocked` |
| Ánh sáng theo tiến độ | Đã cài đặt | `ReevaluateMilestones()`, profile sáng/chiều/tối/đêm |
| Bắt đầu đêm sau khi tắt đèn | Đã cài đặt | `CanStartNight`, `GoToBed()` |
| Đồng hồ 12 AM–6 AM | Đã cài đặt | Scene đặt 420 giây; `Hour`, `Won` |
| Lịch chọn quái ngẫu nhiên | Đã cài đặt | Director, ba schedule asset, seed/shuffle bag/trọng số |
| Gầm giường và chăn | Đã cài đặt | `UnderBedMonsterAI`, `BlanketController`; cue `exposed` có clip lặp (13/12), các cue emerging/breathing/retreat/safe vẫn trống |
| Cửa chính và nín thở | Đã cài đặt | `DoorMonsterEncounter`, `HoldBreathController`; âm thanh hơi thở chưa có clip |
| Cửa sổ, rọi mặt, pin | Đã cài đặt | `WindowMonsterEncounter`, `NightFlashlightController` |
| Phạt để cửa sổ mở / rời giường đóng cửa | Đã cài đặt | Hệ số danger, silent encounter, `WindowNightExcursion`, `BedroomWindowPanel` |
| Giới thiệu đêm 3, vỡ kính, kháng cự xác chết | Đã cài đặt ở mức prototype | `NightIntroductionController`, `CorpseGlassReveal`, `CorpseEncounterController`; chưa xác minh mỹ thuật cuối cùng |
| Thắng/thua, chơi lại, sang ngày | Đã cài đặt | `ShowNightResult()`, `RetryNight()`, `NextMorning()` |
| Kết thúc phân nhánh theo lựa chọn | Chưa tìm thấy đủ bằng chứng | Có ghi lựa chọn/điều kiện hội thoại; UI thắng cuối hiện dùng kết quả chung |
| Save/Continue tiến độ | Chưa tìm thấy | Chỉ xác minh lưu ngôn ngữ |
| Lồng tiếng hội thoại | Không tìm thấy trong hệ hội thoại đã đọc | Dùng chữ, TMP, typewriter; không có trường voice clip ở `DialogueLine` |

### 4.2. Các vai trò use case

Tác nhân chính là **người chơi**. Các use case có thể lập từ chức năng hiện hữu: bắt đầu game; chọn ngôn ngữ; quan sát/đi lại; tương tác bàn/ghế; đọc tin; chọn phản hồi hoặc để đã xem; nói chuyện The Truth; bật/tắt đèn; đi ngủ; xem giới thiệu; dùng chăn; nín thở; bật/tắt và nhắm đèn pin; rời giường; đóng cửa sổ; trở lại giường; kháng cự xác chết; chơi lại đêm; sang buổi sáng tiếp theo.

Tác nhân phụ phục vụ mô tả phát triển có thể là **người kiểm thử**, dùng các HUD debug và fixture. Đây không phải nhân vật trong cốt truyện. Không cần thêm server, quản trị viên, cơ sở dữ liệu người dùng hay người chơi mạng vì chưa tìm thấy chức năng tương ứng.

### 4.3. Điều kiện nghiệp vụ quan trọng

1. Tương tác khám phá bị chặn trong chuyển tư thế, modal/hội thoại hoặc lúc UI giữ input.
2. Chỉ có thể bắt đầu đêm từ `MorningExploration`, đã hoàn thành mục tiêu bắt buộc và đèn trần tắt.
3. Phòng vệ ban đêm yêu cầu `NightGameplay`, đồng hồ đang chạy, người chơi nằm giường và không chuyển trạng thái; một số hành vi corpse khóa các phòng vệ khác.
4. Không thể đóng cửa sổ từ giường. Phải rời giường, tới vị trí tương tác, cửa đã mở và không bị đầu quái chiếm chỗ.
5. Window/Corpse không được chọn khi người chơi đứng ngoài giường. Door/UnderBed có cơ chế grace khi cần quay về giường.
6. Corpse chỉ được kích hoạt đêm 3, sau khi reveal hoàn tất.
7. Sau thắng đêm 3 không còn nút sang ngày 4 trong `ShowNightResult()`.

## 5. Thiết kế hệ thống trò chơi

### 5.1. Hai cấp trạng thái của người chơi

`BedroomPhase` gồm chính xác: `MorningExploration`, `MorningDesk`, `NightGameplay`, `NightWon`, `NightLost`, `NightIntroduction`, `MorningOpening`.

`NightPlayerState` gồm: `InBed`, `GettingOutOfBed`, `OutOfBed`, `ReturningToBed`. `IsTransitioning` là cờ quá trình chuyển; `IsObservationLocked` được tổng hợp từ `HashSet<object>` để nhiều hệ thống có thể giữ khóa quan sát độc lập.

```mermaid
stateDiagram-v2
    [*] --> MorningOpening: Ngày 1 / opening được bật
    MorningOpening --> MorningExploration: FinishOpeningGetUp
    MorningExploration --> MorningDesk: SitAtDesk
    MorningDesk --> MorningExploration: StandUp
    MorningExploration --> NightIntroduction: GoToBed và CanStartNight
    NightIntroduction --> NightGameplay: BeginNightGameplay
    NightGameplay --> NightLost: LoseNight
    NightLost --> NightIntroduction: RetryNight
    NightGameplay --> NightWon: PrototypeNightManager.Won
    NightWon --> MorningExploration: NextMorning / ngày 2 hoặc 3 không mở đầu nằm giường
    NightWon --> [*]: Thắng đêm 3 / kết quả cuối
```

Đây là sơ đồ logic suy ra từ mã; mũi tên kết thúc cuối biểu diễn kết quả hoàn thành vòng chơi, không khẳng định có cinematic hoặc scene ending riêng.

```mermaid
stateDiagram-v2
    InBed --> GettingOutOfBed: TryLeaveBed / LeaveBedAtNight
    GettingOutOfBed --> OutOfBed: NightTravelRoutine hoàn tất
    OutOfBed --> ReturningToBed: TryReturnToBed / ReturnToNightBed
    ReturningToBed --> InBed: NightTravelRoutine hoàn tất
    OutOfBed --> InBed: ResetNightPosture khi kết thúc đêm
    GettingOutOfBed --> InBed: ResetNightPosture khi kết thúc đêm
    ReturningToBed --> InBed: ResetNightPosture khi kết thúc đêm
```

### 5.2. Quan hệ lớp dùng cho UML

```mermaid
classDiagram
    class IInteractable {
        <<interface>>
        GetPrompt(PlayerInteractor)
        CanInteract(PlayerInteractor)
        Interact(PlayerInteractor)
    }
    class IMonsterEncounterCoordinator {
        <<interface>>
        TryStartEncounter(UnderBedMonsterAI)
        EncounterEnded(UnderBedMonsterAI, UnderBedOutcome)
    }
    MonoBehaviour <|-- BedroomPhaseController
    MonoBehaviour <|-- MorningTaskManager
    MonoBehaviour <|-- PrototypeNightManager
    ScriptableObject <|-- MorningContent
    ScriptableObject <|-- DialogueSequence
    ScriptableObject <|-- NightEncounterSchedule
    IInteractable <|.. BedroomInteractable
    IInteractable <|.. RoomLightSwitch
    IInteractable <|.. MorningOpeningController
    IInteractable <|.. WindowNightExcursion
    IInteractable <|.. WindowCloseInteractable
    IMonsterEncounterCoordinator <|.. BedroomEncounterDirector
    PlayerInteractor --> IInteractable : tìm qua raycast
    BedroomPhaseController --> MorningTaskManager : tasks
    BedroomPhaseController --> PrototypeNightManager : night / Won
    BedroomPhaseController --> BedroomGameUI : ui
    BedroomPhaseController --> BedroomPlayerController : movement
    MorningTaskManager --> MorningContent : content
    BedroomGameUI --> MorningTaskManager : lựa chọn
    LaptopChatUI --> MorningTaskManager : chat / Changed
    TimeOfDayLightingController --> MorningTaskManager : Changed
    NightIntroductionController --> DialogueSequence : introductions
    NightIntroductionController --> CorpseGlassReveal : fracture / reveal
    BedroomEncounterDirector --> NightEncounterSchedule : nightSchedules
    BedroomEncounterDirector --> UnderBedMonsterAI
    BedroomEncounterDirector --> DoorMonsterEncounter
    BedroomEncounterDirector --> WindowMonsterEncounter
    BedroomEncounterDirector --> CorpseEncounterController
    UnderBedMonsterAI --> BlanketController : CoverStarted / Released
    DoorMonsterEncounter --> HoldBreathController : IsQuiet / Gasped
    WindowMonsterEncounter --> NightFlashlightController : Illuminates
    WindowMonsterEncounter --> BedroomWindowPanel
    WindowNightExcursion --> BedroomPhaseController : đi / về giường
    CorpseEncounterController --> CorpseGlassReveal : Finished
```

Các đường trên là tham chiếu/sử dụng, không có nghĩa mọi cặp là quan hệ composition UML. `BedroomGameUI` được chia thành hai tệp `partial` nhưng chỉ là một lớp. Các cấu hình encounter riêng kế thừa `ScriptableObject`: `UnderBedEncounterConfig`, `DoorEncounterConfig`, `WindowEncounterConfig`, `CorpseEncounterConfig`.

### 5.3. Dữ liệu tiến trình và hội thoại

`MorningContent` chứa `Objective`, `Conversation`, `ChatContact`, `ChatLine`, `ChatChoice`, `ChatStep`, `ChatThread`, `Day`. `MorningTaskManager` giữ `DayProgress` (mục tiêu, chat đã xong, bước hội thoại), `ChatProgress` (các chỉ số lựa chọn, opened/finished/leftOnRead), `Choice` (day/source/entry/reply), `StoryFlag` và `StoryValue`.

`DialogueSequence` chứa `DialogueLine[]`. Mỗi dòng có speaker, text/localizedText, tốc độ chữ, điều kiện, event và các `DialogueChoice`. `DialogueCondition.Matches()` có thể lọc theo ngày/đêm, flag, story value, hoặc lựa chọn đã ghi. Dữ liệu này đủ để thiết kế sơ đồ lớp dữ liệu và sequence hội thoại; không có cơ sở để thêm hệ thống cơ sở dữ liệu quan hệ.

### 5.4. Sequence: tương tác và bắt đầu đêm

```mermaid
sequenceDiagram
    actor P as Người chơi
    participant I as PlayerInteractor
    participant B as BedroomInteractable
    participant F as BedroomPhaseController
    participant T as MorningTaskManager
    participant N as NightIntroductionController
    participant U as BedroomGameUI
    participant C as PrototypeNightManager
    participant R as Các controller tài nguyên và corpse
    P->>I: Nhấn E trước giường
    I->>B: CanInteract(actor)
    B->>F: CanStartNight
    F->>T: BedUnlocked
    I->>B: Interact(actor)
    B->>F: GoToBed()
    F->>F: BedRoutine / fade / SetBody / camera
    F->>C: PrepareNight()
    F->>N: BeginIntroduction()
    N->>U: TryShowDialogue(sequence, callback, handler)
    P->>U: Hoàn tất các dòng / lựa chọn
    U->>N: FinishIntroduction()
    N->>F: BeginNightGameplay()
    F->>C: BeginNight()
    C-->>R: Began / reset tài nguyên và chuẩn bị corpse
```

Sự kiện `Began` được `NightFlashlightController`, `HoldBreathController` và `CorpseEncounterController` đăng ký. Chúng lần lượt reset đèn pin, hơi thở và trạng thái corpse khi bắt đầu đêm.

### 5.5. Sequence: phòng vệ cửa sổ

```mermaid
sequenceDiagram
    participant D as BedroomEncounterDirector
    participant W as WindowMonsterEncounter
    participant P as BedroomWindowPanel
    participant F as NightFlashlightController
    actor U as Người chơi
    D->>W: ForceStartEncounter() sau khi chọn hợp lệ
    W->>D: TryAcquire(this)
    W->>P: Rattle / SetOpenAmount
    W->>D: TryBeginDefense(this)
    U->>F: F và hướng nhìn vào mặt
    W->>F: Illuminates(faceTarget)
    F-->>W: Kiểm tra Light, góc, khoảng cách, raycast
    W->>W: Exposure tăng liên tục
    alt Đủ requiredExposure
        W->>W: BeginRetreat / Finish
        W->>D: Release(this)
    else Hết ReactionWindow
        W->>W: Fail / Attack
        W->>BedroomPhaseController: LoseNight()
    end
```

Những sequence khác nên bổ sung trong khóa luận: chat → `ChooseChatReply()` → `Changed` → ánh sáng; Space → `CoverStarted` → UnderBed; `Gasped` → Door thất bại; `glass.reveal` → coroutine reveal → tiếp tục hội thoại; E rời giường → đóng cửa → E quay lại.

## 6. Các cơ chế gameplay

### 6.1. Di chuyển và tương tác buổi sáng

`BedroomPlayerController` yêu cầu `CharacterController`. `Awake()` clone `inputActions`, giới hạn binding group `Keyboard&Mouse`, tìm `Player/Move`, `Player/Look`, `Player/Sprint`. Di chuyển dùng `CharacterController.Move()`, vector ngang được chuẩn hóa giới hạn độ lớn 1; trọng lực được tích lũy thủ công, có kiểm tra grounded và va chạm phía trên. Không thấy lệnh nhảy trong controller này.

Inspector hiện tại đặt `walkSpeed = 1.8`, `sprintSpeed = 3.2`, `mouseSensitivity = 0.12`, `pitchLimit = 80`. Đơn vị tốc độ là Unity unit/giây; gọi là mét/giây chỉ khi quy ước tỷ lệ cảnh được xác nhận. Binding keyboard trong `Assets/InputSystem_Actions.inputactions` xác nhận WASD hoặc phím mũi tên để đi, Left Shift để chạy, E để tương tác. Chuột trái bắt lại cursor, Escape nhả cursor; keyboard/mouse là nhóm được controller cho phép.

`PlayerInteractor.RefreshTarget()` dùng `Physics.RaycastAll()`, sắp hit theo khoảng cách, bỏ đối tượng con của player, hỗ trợ trigger, tìm `IInteractable` ở parent. `interactionDistance` mặc định 2; ray dài thêm 2 để báo quá xa nhưng chỉ cho thực thi trong khoảng cho phép. Vật cản không phải trigger có thể chặn mục tiêu. `lastPressFrame` tránh một lần E thực hiện hai tương tác; `GameplayInputSuppressed` ngăn thao tác lọt qua lúc đóng hội thoại.

### 6.2. Thức dậy, bàn và laptop

`MorningOpeningController` có các bước `Inactive`, `Intro`, `Waking`, `PushingIn`, `Thoughts`, `EasingBack`, `ReadyToGetUp`, `GettingUp`, `WakeThought`, `GoToDesk`, `DeskHook`, `Finished`. Scene bật opening đầy đủ cho ngày 1: màn đen 3 giây, các mức mở mắt 0.3/0.65/1, nhìn về corpse trong góc 25 độ rồi E để xem gần, đọc suy nghĩ, E đứng dậy. Các tên `PushingIn`/`EasingBack` là tên bước; mã hiện tại giữ quyền nhìn cho người chơi và không tự tạo một cú đẩy camera tới corpse.

Sau đứng dậy, `WakeThought_CheckMessages.asset` và mục tiêu kiểm tra tin nhắn được sử dụng. Ngày 2/3 tắt phần mở đầu nằm giường nhưng có cấu hình wake thought và messages objective. Laptop có attention cue ánh sáng cho tới khi mục tiêu chat xong. `OpeningTruthIntroduction` được gọi lúc vào bàn lần đầu, nhưng event đang rỗng và `openingTruthDialogue` chưa gán; phải mô tả đây là điểm mở rộng chưa có nội dung riêng.

`BedroomPhaseController.SitAtDesk()` lưu tư thế đứng, tắt movement và capsule, đổi body animator sang `PlayerDesk.controller`, đặt tư thế theo ghế, nội suy camera tới `MorningCameraAnchor`, rồi vào `MorningDesk`. `StandUp()` khôi phục tư thế/animator/camera đã lưu. Escape tại bàn đóng modal trước; khi không có modal mới rời bàn. Khi laptop mở, cùng camera người chơi nội suy tới `LaptopFrameAnchor` trong 0.35 giây. Camera chuyển tư thế chung là 0.65 giây; góc nhìn bàn giới hạn yaw 65 và pitch 40 độ.

### 6.3. Tin nhắn và lựa chọn

Nguồn nội dung là `Gameplay/Data/ThreeMorningPrototype.asset`, gồm ba liên hệ `mom`, `khoa`, `vy`, ba ngày, hai objective bắt buộc `laptop` và `truth`. Chat dùng lịch sử, các bước lựa chọn và mảng phản hồi theo từng lựa chọn. `ChooseChatReply()` ghi lựa chọn vào `choices`, thêm index vào `ChatProgress.picks`, ghi `storyValue`, hoàn tất khi hết bước. `LeaveChatOnRead()` ghi trạng thái bỏ tin đã xem và vẫn kết thúc chat. Khi mọi thread trong ngày hoàn tất, `FinishChat()` hoàn thành objective laptop.

`LaptopChatUI.Open()`, `SelectContact()`, `Pick()`, `LeaveOnRead()` điều khiển giao diện. `ReplyRoutine()` tạo nhịp seen → typing → phản hồi; các giá trị Inspector đang đọc được là seen sau 0.9 giây, typing sau 1.5 giây, phản hồi sau 3 giây, khoảng cách giữa các phản hồi 1.4 giây. Nhánh `TypingThenStops` hỗ trợ người liên hệ gõ rồi dừng khi bị để đã xem. Các trạng thái UI này mô phỏng hội thoại trong game; không có kết nối gửi tin ra dịch vụ bên ngoài.

Người chơi có thể chọn nút bằng chuột hoặc phím 1/2 (kể cả numpad) cho hai lựa chọn phản hồi. Story value có định danh như `D1_MOM`, `D2_KHOA`, `D3_VY`. Mã ghi lựa chọn có chủ ý tách khỏi ngôn ngữ hiển thị. Có khả năng điều kiện hội thoại đọc chúng, nhưng chưa có bằng chứng mọi lựa chọn làm thay đổi ending hoặc độ khó.

Đồng hồ và pin hiển thị trong laptop là trường nội dung `Day.laptopClock`, `laptopBattery`, `laptopBatteryLow`. Không được nhầm pin laptop với tài nguyên pin đèn pin ban đêm.

### 6.4. The Truth, nhiệm vụ và ánh sáng

`BedroomGameUI.OpenTruth()` tạo tạm một `DialogueSequence` từ các dòng còn lại trong `MorningContent.Day.conversation`, gắn speaker `TheTruth` và lựa chọn. Callback gọi `MorningTaskManager.ReplyToTruth()`. Manager tăng `conversationStep`, ghi `Choice` có source `truth`, và hoàn thành objective khi tới cuối hội thoại. Asset hiện có ba dòng fallback buổi sáng lặp lại giữa ba ngày; chưa thể mô tả một hệ hội thoại buổi sáng hoàn toàn khác nhau cho mỗi ngày chỉ từ số lượng ngày.

`BedUnlocked` kiểm tra tất cả objective có `required = true`; không chỉ đếm số lần nhấn. `TimeOfDayLightingController` đăng ký `tasks.Changed`, tính tỷ lệ tổng trọng số milestone đã đạt trên tổng trọng số hợp lệ. Có các milestone chat mẹ, chat Khoa, và số phản hồi The Truth; loại `LaptopReply` thực chất kiểm tra **chat đã hoàn tất**, bao gồm để đã xem, thay vì mỗi câu trả lời riêng lẻ.

Các ngưỡng hiện tại: afternoon 0.2, evening 0.6; khi `BedUnlocked` thì chuyển `LateEvening`. Stage chỉ tiến lên trong cùng ngày; vào evening/late evening tự bật đèn trần một lần ở thời điểm đổi stage. Người chơi vẫn phải tắt đèn để ngủ. Ánh sáng blend 3 giây; cập nhật daylight, ambient, màu/emission cửa sổ, nền ngoài cửa, hành lang, đèn đường và reflection intensity. `EnterNight()` chuyển profile đêm. Đây là thời gian theo mốc kể chuyện, không phải đồng hồ buổi sáng tăng đều theo phút thực.

### 6.5. Lên giường và đồng hồ sinh tồn

`CanStartNight = tasks.BedUnlocked && ceilingSwitch != null && !ceilingSwitch.IsOn`. `GoToBed()` chỉ chấp nhận khi đang khám phá, không transition và không modal. `BedRoutine()` fade, đặt thân nằm, đưa camera vào anchor giường, chuyển ánh sáng đêm, gọi `PrepareNight()`, vào `NightIntroduction`. Chỉ khi giới thiệu hoàn tất thì `BeginNightGameplay()` gọi `night.BeginNight()`.

`PrototypeNightManager.nightDurationSeconds` trong scene là **420 giây**. `Hour` ánh xạ tỷ lệ `Elapsed / nightDurationSeconds` vào 0..6, giao diện hiển thị 12 AM tới 6 AM theo bảng chuỗi. Khi đủ thời gian, manager dừng và phát `Won`. Thời gian tăng bằng `Time.deltaTime`; phần giới thiệu/fade dùng nhiều thao tác `Time.unscaledDeltaTime` hoặc `WaitForSecondsRealtime`. Mở phần giới thiệu không tự bắt đầu clock sinh tồn.

> **Cập nhật 12/12/2026:** độ dài đêm nay lấy theo tùy chọn Độ dài đêm (120 / 180 / 300 giây), không còn là 420 giây cố định trong scene; xem mục 0.

### 6.6. Chăn và gầm giường

Phím **giữ Space** được `BlanketController.coverAction` đọc. `Coverage` tăng/giảm theo `coverSeconds = 0.25`, `uncoverSeconds = 0.22` mặc định; overlay RectTransform di chuyển che màn hình. Chăn khóa quan sát khi đang phủ; đèn pin không chiếu xuyên qua chăn.

`UnderBedMonsterAI` chuyển từ cào dưới giường sang nhô lên, lộ hẳn rồi cho cửa sổ phản ứng. Chỉ một **lần nhấn mới khi chăn đã hạ** sau lúc `FullyExposed` mới được chấp nhận: `PressSequence`, `exposureSequence`, `FreshUncoveredPress` chặn cách giữ Space sẵn từ trước để tự động phòng vệ. Khi phủ chăn, `PlayerHiding` và `Retreat` cùng đóng góp vào thời gian cần giữ; không được cộng nhầm thành hiding cộng thêm retreat độc lập.

| Cấu hình asset | Đêm 1 | Đêm 2 | Đêm 3 |
|---|---:|---:|---:|
| Cào / nhô lên (giây) | 4 / 5 | 3.5 / 4.3 | 3 / 3.8 |
| Cửa sổ phản ứng (giây) | 3 | 2.5 | 2 |
| Thời gian giữ chăn yêu cầu (giây) | 3 | 3 | 3.5 |
| Cooldown (giây) | 20–30 | 16–24 | 12–20 |
| Xác suất fake-out cấu hình | 0 | 0.22 | 0.33 |
| Bỏ chăn sớm | Một cảnh báo | Tấn công | Tấn công |
| Cue chữ | Bật | Tắt | Tắt |

Nguồn: `UnderBed/Config/UnderBedNight1.asset` tới `UnderBedNight3.asset`. Bỏ chăn sớm lần đầu đêm 1 đưa trở lại lộ mặt với cửa sổ cảnh báo; các đêm sau có thể thất bại ngay theo rule. Đủ giữ chăn phát `SafeToUncoverCue`, tăng số lần phòng vệ thành công và trả cooldown. Bỏ lỡ phản ứng hoặc bỏ chăn trái luật dẫn tới `Attack` và `LoseNight()`. Clip an toàn chưa được gán đầy đủ nên cần đánh giá thủ công khả năng đọc tín hiệu khi cue chữ tắt.

### 6.7. Cửa chính và nín thở

`DoorMonsterEncounter` có chuỗi bước chân → gõ nhẹ → đập mạnh → im lặng → xoay tay nắm/mở cửa → lắng nghe → rút lui hoặc tấn công. Fake-out dừng trước khi cửa mở, phát bước chân đi xa rồi về cooldown. Thân quái di chuyển giữa `distantAnchor`, `outsideAnchor`, `doorwayAnchor`, `attackAnchor`; cửa và tay nắm xoay bằng mã.

Người chơi **giữ R** để nín thở. `HoldBreathController.IsQuiet` chỉ đúng khi phòng vệ được phép, đang giữ, không gasp và không ở giai đoạn inhale. Trong `Listening`, hết `ReactionGrace` mà không yên lặng thì thất bại; `Gasped` có thể gây thất bại ngay khi quái đang nghe. Giữ R từ quá sớm dễ cạn hơi trước lúc cần.

| Thông số asset | Đêm 1 | Đêm 2 | Đêm 3 |
|---|---:|---:|---:|
| Bước chân (giây) | 5 | 4.5 | 4 |
| Gõ nhẹ / đập mạnh (giây) | 4 / 5 | 3.5 / 4.5 | 3 / 4 |
| Reaction grace (giây) | 0.75 | 0.65 | 0.55 |
| Listening duration (giây) | 3 | 3.25 | 3.5 |
| Cooldown (giây) | 20–30 | 16–24 | 12–20 |
| Fake-out | 0 | 0.22 | 0.33 |

Resource Inspector hiện tại: sức chứa 100, `maximumHoldSeconds = 5`, hồi đầy lý thuyết 8 giây khi đủ điều kiện; cạn hơi gây `forcedGaspSeconds = 1`, `exhaustionLockoutSeconds = 1.5`; nhả hơi có `inhaleSeconds = 0.2`. Cần nhả phím sau cạn hơi trước khi giữ lại. `discomfort` điều chỉnh alpha theo mức cạn hơi. Các giá trị là tham số logic; chưa có clip normal/heavy breathing, inhale và gasp được gán trong scene hiện tại.

### 6.8. Cửa sổ và đèn pin

Khi cửa đóng, `WindowMonsterEncounter` gõ kính, mở cửa, nhô đầu và tới `AttackWarning`. Người chơi **nhấn F để bật/tắt**, xoay camera rọi đúng collider mặt. `NightFlashlightController.Illuminates()` yêu cầu Light đang hoạt động, còn pin, không bị chăn che, trong tầm, góc ngắm hợp lệ và raycast không bị vật cản chặn. Chỉ nhấn F không đủ để thắng.

Inspector hiện tại: tầm 8 unit, intensity 2.2, spot angle 38 độ, `faceToleranceDegrees = 7`. Trong `AttackWarning`, exposure phải tích lũy liên tục; các asset hiện đặt `resetExposureOnMiss = 1`, nên ngắm trượt làm exposure về 0. Hết cửa sổ phản ứng mà chưa đủ exposure thì quái tấn công. Thành công làm quái rút lui, **cửa sổ vẫn mở**.

| Cấu hình asset | Đêm 1 | Đêm 2 | Đêm 3 |
|---|---:|---:|---:|
| Gõ kính (giây) | 5 | 4.5 | 4 |
| Nhô đầu thường (giây) | 2 | 1.85 | 1.7 |
| Reaction window thường (giây) | 3.5 | 3 | 2.5 |
| Chiếu liên tục cần đạt (giây) | 0.8 | 0.9 | 1 |
| Cooldown thành công/fake-out (giây) | 20–30 | 16–24 | 12–20 |
| Fake-out khi cửa đóng | 0 | 0.22 | 0.33 |

Các thời gian cảnh báo thực tế còn có clamp tối thiểu, danger scaling và `ConcurrentDefenseGrace`; không nên dùng bảng trên như mọi thời gian thực tế tuyệt đối.

### 6.9. Pin đèn pin

`maximumCharge = 100`, `drainPerSecond = 12.5`; bật liên tục từ đầy cho thời lượng lý thuyết khoảng 8 giây theo công thức, không phải số đo benchmark. Khi tắt, pin hồi theo schedule: 5/4/3 đơn vị mỗi giây tương ứng đêm 1/2/3. Hết pin tắt đèn, đặt `DepletedLockout`; phải hồi tới 20% mới hết khóa. Ngưỡng pin thấp 15%, có flicker cường độ nhỏ.

Pin được reset khi clock phát `Began`, cả retry lẫn đêm mới. Khi đứng ngoài giường, hiệu ứng F không được dùng nhưng logic hồi pin vẫn chạy trong đêm. Nếu bật đèn rồi phủ chăn, đèn không phát ra ánh sáng nhưng pin vẫn tiêu hao theo `SwitchedOn`; chăn không biến một đèn đang bật thành trạng thái sạc. Sound hết pin là trường optional hiện chưa có clip.

### 6.10. Hậu quả cửa mở và chuyến đi đóng cửa

`BedroomWindowPanel.OpenSeconds` tích lũy khi cửa mở trong `NightGameplay`. `WindowEncounterConfig.DangerWeight()` trả hệ số 1.5 trước 15 giây, 2 từ 15 tới dưới 30 giây, 3 sau đó; director nhân trọng số window với hệ số này. Đây là **tăng trọng số tương đối**, không phải cứ sau 15 giây chắc chắn spawn.

Khi cửa đã mở, encounter sau đi theo `SilentApproaching` thay cho gõ và mở cửa; không có cảnh báo âm thanh như nhánh cửa đóng. Fake-out bị tắt cho nhánh silent. Các asset đặt silent approach 1.2 giây, silent emergence 2.5 giây, silent reaction 2.5 giây; cue debug silent mặc định không hiển thị.

`WindowNightExcursion.TryLeaveBed()` yêu cầu đêm đang chạy, đang nằm, cửa mở, không còn quái cửa sổ đang hoạt động/chiếm lỗ và director cho phép thao tác. `LeaveBedAtNight()` chạy fade, chuyển `GettingOutOfBed` tới `OutOfBed`; tốc độ đi/chạy bị đặt bằng `nightWalkingSpeed = 1.35`. Người chơi tới cửa và E qua `WindowCloseInteractable.Interact()` → `BedroomWindowPanel.TryClose()`. Đóng cửa dùng coroutine, reset thời gian mở, trả quyền thao tác và phát `Closed`. Sau đó trở lại giường bằng E trên vùng tương tác giường.

Director chặn chọn Window/Corpse ngoài giường nhưng không bảo đảm tuyệt đối không có nguy hiểm khác: Door/UnderBed có thể yêu cầu quay về với `outOfBedAttackGrace = 10`, `returnedDefenseGrace = 1.5`. Đồng hồ đêm tiếp tục chạy khi đi đóng cửa; không có cơ chế tự dừng clock trong `NightTravelRoutine()`.

### 6.11. Corpse đêm 3 và kháng cự

`CorpseEncounterController.NightActive` chỉ đúng khi `NightGameplay`, clock chạy, ngày 3 và `reveal.Finished`. `CorpseNight3.asset` đặt trễ đầu 20 giây, beckoning 5 giây, reaching 4 giây, giữ kháng cự 1.75 giây, retreat 1.2 giây, surrender 2.5 giây, cooldown 12–20 giây và góc nhìn yêu cầu 35 độ.

Khi `Beckoning` xong, `Reaching` tăng `PullProgress`; người chơi phải **nhìn về đầu corpse và giữ Q liên tục** để vào `Resisting`. `RequiresRelease` ngăn giữ Q sẵn trước encounter. Nhả Q hoặc quay mặt đi làm mất tiến độ resistance và quay lại reaching với hình phạt tiến độ kéo; nhấn nhanh nhiều lần không thay thế một lần giữ đủ. Đủ thời gian kháng cự đẩy lực kéo về 0, retreat và cooldown. Lực kéo đầy dẫn tới `Surrender`, corpse áp sát, fade rồi `LoseNight()`.

`BlocksOtherDefenses` đúng ở `Resisting` hoặc `Surrender`; hệ thống xóa input phòng vệ đang giữ khi vào các trạng thái đó. Camera có độ tụt tối đa 0.13, phục hồi tốc độ 0.25 theo config; có xoay cảnh báo và chuyển động nệm/chi theo mã. Corpse có thể tạm dừng khi rời giường ở `Beckoning`/`Reaching`; không được coi rời giường là cách xóa encounter hoàn toàn.

> **Cập nhật 12/12/2026:** hành vi corpse giờ chạy bằng clip Animator (Beckon, Reach, Struggle, Retreat, Jumpscare); trễ đầu 12 giây (nhân theo độ dài đêm); Surrender dùng Jumpscare và cắt đen thay cho fade; corpse không bao giờ phòng thủ đồng thời với quái khác. Xem mục 0.

### 6.12. Thắng, thua và tiếp tục

`OnNightWon()` khôi phục tư thế nằm nếu cần, vào `NightWon`, hiện kết quả và nhả cursor. `LoseNight()` dừng clock, vào `NightLost`, hiển thị kết quả. UI tạo nút retry khi thua; thắng đêm 1/2 có nút sang sáng tiếp theo; thắng đêm 3 hiện thông báo cuối, không có ngày 4. `RetryNight()` chuẩn bị lại clock và trở về phần giới thiệu cùng ngày; `NextMorning()` tăng ngày qua `BeginNextDay()` rồi chọn mở đầu hoặc khám phá.

Chưa thấy hệ máu nhiều mức, checkpoint file, menu Continue hay điều kiện ending nhiều nhánh. Điều kiện thua chủ yếu là thất bại một encounter dẫn tới animation tấn công rồi kết thúc đêm.

## 7. Hệ thống AI và hành vi quái vật

### 7.1. Cơ chế điều phối

Director dùng thứ tự ổn định `UnderBed`, `Door`, `Window`, `Corpse`, lọc điều kiện qua `SelectionBlockedReason()`, rồi chọn bằng `BedroomEncounterSelection.Choose(weights, random)`. Hàm chọn cộng trọng số dương hữu hạn, bỏ NaN/Infinity/không dương, rút `NextDouble()` và chọn theo tích lũy. Trọng số window được nhân `DangerMultiplier`.

`System.Random` được khởi tạo theo session. Nếu bật fixed seed, seed là `fixedSeed + (day - 1) * 7919`; bình thường dùng hash của GUID. Inspector hiện tại: automatic scheduling bật; fixed seed tắt; logging lịch tắt; fake-out không bị override tắt; cue chữ không bị ép bật cho mọi đêm.

| Schedule asset | Đêm 1 | Đêm 2 | Đêm 3 |
|---|---:|---:|---:|
| Initial delay (giây) | 18 | 16 | 14 |
| Khoảng cơ hội chọn cơ sở (giây) | 14–20 | 9–14 | 6–10 |
| Trọng số UnderBed / Door / Window / Corpse | 1 / 1 / 1 / 0 | 1 / 1 / 1 / 0 | 1 / 1 / 1 / 1 |
| Shuffle bag | Có | Không | Không |
| Cho cảnh báo chồng nhau | Không | Có | Có |
| Số cảnh báo tối đa cấu hình | 2 | 2 | 2 |
| Cho phòng vệ đồng thời | Không | Không | Có |
| Grace khi phòng vệ đồng thời (giây) | 0.75 | 0.75 | 0.75 |
| Hồi pin mỗi giây | 5 | 4 | 3 |

`forceFirstEncounter = None` ở cả ba asset; đêm 1 không ép quái đầu cố định. Shuffle bag hạn chế lặp bằng cách bỏ loại đã chọn khỏi túi; nếu các loại còn lại chưa hợp lệ, đợi tối đa 6 giây trước khi chọn fallback và giữ phần túi còn lại. Điều này không tương đương một thứ tự cố định.

`Interval()` chia khoảng cơ sở cho `HourMultiplier`; `intervalRamp` tăng từ 1 tới 1.3 ở tiến độ đêm khoảng 0.8333. Ngoài lịch cơ sở còn có cooldown riêng, `quietInterval = 3`, trì hoãn transition/cửa đang đóng, chăn và quyền phòng vệ. Vì vậy không thể suy ra tổng số encounter trong một đêm bằng cách chỉ lấy 420 chia interval.

`active`, `defenders`, `concurrentDefenders`, `operationOwner` quản lý các loại quyền khác nhau. `TryBeginDefense()` giới hạn xung đột; `TryAcquireOperation()` phục vụ rời/về giường và đóng cửa. `Release()` dọn request, grace và quyền rồi đặt nhịp nghỉ. Comment cũ trong UnderBed còn gọi coordinator là “future”, nhưng lớp director thực tế đã triển khai interface và được nối trong scene; phải ưu tiên mã/liên kết thực tế hơn comment cũ.

> **Cập nhật 12/12/2026:** các giá trị lịch ở bảng trên đã đổi (lượt đầu 10 / 8 / 8 giây, khoảng cơ hội 10–16 / 7–15 / 5–12 giây, thêm khoảng yên tĩnh 30–40 / 28–36 / 22–30 giây) và mọi khoảng chờ được nhân theo độ dài đêm. Xem mục 0.

### 7.2. Sơ đồ trạng thái encounter

```mermaid
stateDiagram-v2
    state "UnderBedMonsterAI" as U {
        Dormant --> Scratching: StartScheduledEncounter
        Scratching --> Dormant: FakeOut / cooldown
        Scratching --> Emerging: Hết thời gian cào
        Emerging --> FullyExposed: Được cấp quyền phòng vệ
        FullyExposed --> PlayerHiding: Space mới hợp lệ
        FullyExposed --> Attack: Hết phản ứng
        PlayerHiding --> Retreat: Đủ phần đầu thời gian giữ
        Retreat --> Dormant: Đủ giữ / Succeed
        PlayerHiding --> FullyExposed: Nhả sớm / OneWarning
        Retreat --> FullyExposed: Nhả sớm / OneWarning
        PlayerHiding --> Attack: Nhả sớm trái luật
        Retreat --> Attack: Nhả sớm trái luật
    }
```

```mermaid
stateDiagram-v2
    Dormant --> Approaching: ForceStartEncounter
    Approaching --> GentleKnocking
    GentleKnocking --> AggressiveKnocking
    AggressiveKnocking --> FakeRetreat: FakeOut
    FakeRetreat --> Dormant: FinishCooldown
    AggressiveKnocking --> DoorOpening: Encounter thật
    DoorOpening --> Listening: TryBeginDefense
    Listening --> Retreat: IsQuiet qua hết thời gian
    Retreat --> Dormant: FinishCooldown
    Listening --> Attack: Thở / gasp / không về giường kịp
    Attack --> NightLost: LoseNight
```

```mermaid
stateDiagram-v2
    Dormant --> Knocking: Cửa đóng
    Knocking --> FakeOut: FakeOut
    FakeOut --> Dormant: Finish
    Knocking --> Opening: Encounter thật
    Opening --> HeadEmerging
    Dormant --> SilentApproaching: Cửa đã mở
    SilentApproaching --> HeadEmerging
    HeadEmerging --> AttackWarning: TryBeginDefense
    AttackWarning --> Retreat: Exposure đủ
    Retreat --> Dormant: Finish / cửa vẫn mở
    AttackWarning --> Attack: Hết ReactionWindow
    Attack --> NightLost: LoseNight
```

```mermaid
stateDiagram-v2
    Dormant --> Beckoning: Đêm 3 / reveal xong / được chọn
    Beckoning --> Reaching: Được cấp quyền phòng vệ
    Reaching --> Resisting: Nhìn corpse và giữ Q mới
    Resisting --> Reaching: Nhả Q hoặc quay đi
    Resisting --> Retreat: Đủ resistanceSeconds
    Retreat --> Dormant: Cooldown
    Reaching --> Surrender: PullProgress đầy
    Resisting --> Surrender: Hình phạt gián đoạn làm lực kéo đầy
    Surrender --> NightLost: Hết surrenderSeconds
```

Các sơ đồ trình bày nhánh gameplay chính. Việc dừng đêm/tắt component còn reset encounter và dọn audio/quyền; không phải tất cả reset đều được vẽ để tránh che mất luồng chính. `NightLost` là trạng thái của phase controller, không phải phần tử enum Door/Window/Corpse.

### 7.3. Phân biệt AI luật và AI học máy

Hành vi quái trong mã hiện có là điều khiển dựa trên trạng thái hữu hạn, timer, điều kiện input, raycast và lựa chọn xác suất. Animator và transform anchor thực hiện tư thế/chuyển động. Không tìm thấy model suy luận, hành vi học tăng cường, sensing bằng ML hoặc pathfinding của các encounter. Trong khóa luận có thể gọi đây là AI hành vi dựa trên luật, đồng thời giải thích rõ thuật toán cụ thể.

## 8. Hệ thống giao diện và hội thoại

### 8.1. HUD và quyền input

`BedroomGameUI` hiển thị prompt, checklist, ngày/đêm, giờ sinh tồn, crosshair, modal kết quả và fade. Checklist chỉ hiện ở bàn trong điều kiện cho phép; modal/laptop/hội thoại che hoặc chặn các thao tác tương ứng. `ModalOpen` tổng hợp modal thường, dialogue và laptop; `GameplayInputSuppressed` giữ chặn thêm tới frame sau khi đóng hội thoại để tránh thao tác lọt.

Các HUD debug: `UnderBedEncounterHUD` (F3), `DoorEncounterHUD`, `WindowEncounterHUD` (F5), `NarrativeDebugHUD` (F6). `MorningOpeningController` có F7 bỏ mở đầu trong Editor/development build. Phải phân biệt cue và bảng debug với giao diện người chơi trong bản release; một số flag cho phép/ẩn debug tùy build.

### 8.2. Lưu trữ, kích hoạt và hiển thị hội thoại

`DialogueSequence` là ScriptableObject; các asset `NightIntroduction1/2/3.asset`, `OpeningThoughts_Day1.asset`, `WakeThought_CheckMessages.asset` lưu chuỗi. Hội thoại buổi sáng The Truth được lấy từ `MorningContent` rồi chuyển sang sequence tạm `HideFlags.DontSave` để dùng chung bộ hiển thị.

`TryShowDialogue()` từ chối khi một dialogue/modal/laptop khác đang giữ UI; có thể tắt movement theo `blockMovement`, lưu cursor và phase để phục hồi. `PresentDialogueLine()` lấy style speaker, chuỗi localized, màu, italic và số ký tự hiển thị. Tốc độ mặc định 35 ký tự/giây; `charactersPerSecond = 0` hiện ngay; giá trị âm dùng mặc định. Dùng `Time.unscaledDeltaTime` cho typewriter.

Chuột trái hoặc Enter tiến hội thoại: khi chữ đang chạy thì hoàn tất dòng trước, lần tiếp theo mới chuyển dòng. `minimumAdvanceInterval = 0.1` và frame guard ngăn chuyển nhiều dòng ngoài ý muốn. Có choices thì phải chọn lựa chọn; E chỉ tiến dòng nếu sequence bật `advanceWithInteract`. Một số sequence có `autoAdvanceSeconds`; không nên mô tả mọi hội thoại bắt buộc chờ click.

`DialogueCondition.Matches()` bỏ qua dòng không khớp điều kiện. `RunDialogueEvent()` gọi binding và `dialogueEvent`; handler có thể trả coroutine. `pauseForAnimation` dừng tiến lời thoại trong animation, `hideDuringEvent` tạm ẩn hộp. Hệ thống dùng hộp chữ/TMP và hiệu ứng trình bày; chưa có luồng phát lời nói cho từng dòng.

### 8.3. Nhân vật và cốt truyện có bằng chứng

- **Nhân vật chính:** là player góc nhìn thứ nhất có thân 3D/Animator; có lời suy nghĩ dùng speaker style. Asset `Characters/Protagonist/Protagonist.fbx` và prefab nhân vật hiện diện. Chưa xác minh tên riêng hay toàn bộ tiểu sử từ mã.
- **The Truth:** GameObject có tương tác, hình thể và Animator; là speaker chính cho hội thoại sáng và giới thiệu đêm. Không có bằng chứng đây là nhân vật dùng tìm đường hoặc đuổi bắt trong không gian.
- **Xác chết kính màu:** `StainedGlassFigurePlaceholder` có `CorpseEncounterController` và `CorpseGlassReveal`; shell kính, thân, các mảnh reveal và điểm nhìn. Tên placeholder và tài liệu validation cho thấy một phần mỹ thuật vẫn ở mức prototype.
- **Ba liên hệ laptop:** `mom`, `khoa`, `vy`; nội dung và phản hồi xác định trong MorningContent/bảng Morning.
- **Đêm 3:** `NightIntroduction3.asset` có `glass.fracture` sau dòng nhận xét về sự quen thuộc, rồi `glass.reveal`; sự kiện sau bật `pauseForAnimation` và `hideDuringEvent`. Sau reveal, hội thoại hướng dẫn nhìn corpse và chống lại lực kéo.

`CorpseGlassReveal.SharedFacialIdentity` so sánh `sharedMesh` của hai SkinnedMeshRenderer. Liên kết Inspector hiện tại trỏ tới các renderer `HumanM_BodyMesh` của corpse và player. Chỉ việc cùng tên renderer không chứng minh hai mesh luôn bằng nhau; giá trị boolean chưa được chạy lại trong khảo sát. Tài liệu validation cũ ghi nhận tái sử dụng mesh, nhưng đồng thời thừa nhận đây chưa phải khuôn mặt cuối đủ nhận diện. Cốt truyện gợi quan hệ thân phận qua thoại và reveal; không nên bổ sung một diễn giải tâm lý hay ending chưa có trong dữ liệu.

### 8.4. Kính vỡ và reveal

`BuildFragments()` bake mesh shell, chia tam giác thành các phần theo trục cục bộ và bên trái/phải, gán mesh/material cho mảng fragment; scene hiện liên kết 12 fragment. `ResetForNight()` ẩn trước 3 mảnh ở đêm 2 và 6 mảnh ở đêm 3. `Fracture()` rung mảnh và ẩn thêm mảnh; `Reveal()` dùng nội suy rơi/xoay, focus camera và đèn fill mặt rồi ẩn các mảnh. `ApplyCompleted()` đánh dấu reveal xong.

Đây là hiệu ứng chia mesh/chuyển động có lập trình, không phải bằng chứng mô phỏng phá vỡ vật lý bằng Rigidbody hoặc geometry fracture hoàn chỉnh. Thông số hiện tại: fracture 0.6 giây, reveal 1.8 giây, observe 0.8 giây, fragment fall 0.5.

### 8.5. Laptop 3D và localization

`LaptopChatUI` có camera UI riêng, Canvas, RenderTexture và renderer/collider màn hình. Code đặt RenderTexture mặc định 640×400, `FilterMode.Point`, không mipmap, anti-aliasing 1. `useOverlayFallback` hiện false. `LaptopScreenRaycaster` chuyển vị trí chuột trên màn hình game thành tọa độ texture qua mặt laptop trước khi gọi raycaster UI, sau đó phục hồi vị trí event. `LaptopPixelButton` thay trạng thái nổi/chìm/focus của nút. Scanline/vignette là lớp trang trí CRT của UI laptop; chưa phải bằng chứng một hiệu ứng pixel hóa toàn cảnh game.

`GameText` dùng các bảng `Menu`, `Settings`, `GameUI`, `ThreatCues`, `Dialogue`, `Morning`, cache theo locale, fallback khi thiếu chuỗi. `GameSettings` đổi locale và lưu mã ngôn ngữ. Hai locale `English (en)` và `Vietnamese (vi)` tồn tại; font BeVietnamPro và VT323 được gán cho laptop. Chưa chạy kiểm thử toàn bộ glyph, xuống dòng và mức đầy đủ bản dịch. Fallback có thể che giấu chuỗi chưa dịch, nên có bảng vi không đủ để khẳng định bản Việt hoàn chỉnh 100%.

## 9. Xây dựng môi trường 3D và âm thanh

### 9.1. Hierarchy và component quan trọng

Truy vấn trực tiếp scene đang mở trả về **19 root**, `isLoaded = true`, `isActive = true`, `isDirty = false`. Các root gồm phòng, cửa sổ, giường, bàn, ghế, camera prototype cũ, đèn trần, Player, corpse, TheTruth, BedroomGameplay, EventSystem, daylight, công tắc, ba encounter thường, director và môi trường ngoài.

| Đối tượng/hierarchy | Component và mục đích |
|---|---|
| `/Room - 4m x 5m` | MeshRenderer/MeshFilter/BoxCollider cho sàn, tường, trần, cửa và đồ trang trí; tên gợi kích thước 4×5 m, chưa đo độc lập |
| `/Player` | CharacterController, movement, interactor, chăn, hơi thở và đèn pin |
| `/Player/First Person Camera` | Camera và AudioListener dùng bởi phase controller |
| `/BedroomGameplay` | MorningTaskManager, phase, clock, lighting, introduction, opening |
| `/BedroomGameplay/BedroomHUD` | BedroomGameUI, Canvas, TMP, modal, debug HUD |
| `/Study desk/Laptop/Laptop messenger` | LaptopChatUI, camera UI, Canvas, các AudioSource tùy chọn |
| `/Window` | BedroomWindowPanel, hinge/pane/latch, vùng tương tác đóng cửa |
| `/Bed/NightBedInteractionVolume` | Collider bật khi player đứng ngoài giường để quay lại |
| `/StainedGlassFigurePlaceholder` | CorpseEncounterController, CorpseGlassReveal, shell/body/fragments |
| `/UnderBedMonster`, `/DoorMonsterEncounter`, `/WindowMonsterEncounter` | Controller, visual rig, anchor và nguồn âm thanh theo vị trí |
| `/BedroomEventSystem` | EventSystem và InputSystemUIInputModule |

Tổng số component trả về từ hierarchy gồm 1 CharacterController, 55 BoxCollider, 1 MeshCollider, 1 SphereCollider, 8 Animator, 16 SkinnedMeshRenderer, 32 AudioSource, 9 Light, 3 Camera và 2 AudioListener. Đây là số component tồn tại, **bao gồm nhánh không hoạt động**; không phải số đang render/phát tiếng cùng lúc. Camera prototype root `First Person Camera - click to look, Escape to release` đang `activeSelf = false`; camera player và camera UI laptop là hai nhánh khác. Vì vậy tổng 2 listener không đủ kết luận có lỗi hai listener đang hoạt động.

Tài liệu cũ ghi 26 AudioSource và một camera chính/listener hoạt động. Scene hiện đã thêm các thành phần mở đầu và laptop; không nên sao chép nguyên các tổng số cũ cho mô tả hiện tại.

### 9.2. Prefab, model và animation

Các prefab có trên đĩa gồm `Characters/Protagonist/Protagonist.prefab`, `Characters/Player/PlayerBody.prefab`, `Characters/Corpse/StainedGlassCorpse.prefab`, `Characters/TheTruth/TheTruthDesk.prefab`, các prefab khác trong `Characters/Prefabs`, cùng visual quái gầm giường/cửa/cửa sổ. Việc một prefab tồn tại không khẳng định mọi scene dùng cùng phiên bản đó; cần dựa hierarchy và Inspector khi chụp minh họa.

Model gồm `Protagonist.fbx`, các FBX đồ đạc/đồ lặt vặt/quần áo, chăn, rèm, bed skirt, headboard, door trim và tài nguyên mesh `.asset` được tạo sẵn. Có thư mục tài nguyên animation của Kevin Iglesias; báo cáo không khẳng định tác giả dự án tự dựng toàn bộ model/animation. Nguồn cấp phép và phần đóng góp tự thực hiện cần tác giả bổ sung từ hồ sơ tài nguyên.

`BedroomPhaseController.SetBody()` đổi `PlayerDesk.controller` và `PlayerBed.controller`, tắt root motion, `Rebind()` và lấy Hips/bounds mesh để căn thân với ghế/gối. Các encounter dùng Animator cho pose/idle đồng thời chỉnh transform trong mã; Door/Window áp một phần chuyển động đầu ở `LateUpdate()` để không bị Animator ghi đè. Chuyển động tiếp cận/tấn công chủ yếu nội suy giữa anchor, không dùng đường đi NavMesh.

### 9.3. Collider và tương tác không gian

CharacterController xử lý người chơi; BoxCollider dùng rộng rãi cho phòng và đồ vật. Raycast tương tác nhận cả trigger nhưng dừng ở vật cản đặc khi chưa tìm thấy mục tiêu hợp lệ. Collider mặt quái dùng cho chiếu đèn pin; collider vùng giường dùng khi quay lại. `Physics.SyncTransforms()` được gọi sau chuyển thân/tư thế để đồng bộ phép kiểm tra vật lý.

Các quyết định này phù hợp không gian phòng kín và camera thay đổi tư thế. Rủi ro cần kiểm tra là tỷ lệ cơ thể/anchor, va chạm đồ mới, trigger chồng nhau và ray tới mặt bị vật thể khác cản. Chưa đo độ chính xác collision toàn cảnh trong phiên này.

### 9.4. Ánh sáng, material và shader

`TimeOfDayLightingController` thay đổi ánh sáng và màu nền bằng profile; dùng `MaterialPropertyBlock` cho cửa sổ/nền thay vì phải sửa asset vật liệu ở mỗi frame. `RoomLightSwitch.SetLight()` điều khiển đèn trần. `DoorLightLeak` xử lý các mảng sáng khe cửa. Opening có Light cookie kính màu tại `Narrative/Opening/StainedGlassCeilingCookie.png`; intensity opening/rest-of-morning lần lượt 2.6/1.4 và giảm theo daylight ngày 1.

`Environment/Materials` có vật liệu chăn, rèm, trần, gỗ, cửa, sàn gạch, kim loại, gối, hành lang, glow và LED. Các vật liệu đã đọc có `_BaseColor`, `_EmissionColor`, `_Surface`; nhiều vật liệu môi trường cùng tham chiếu một shader GUID. URP được xác minh ở pipeline; muốn gọi chính xác tên shader cho từng material cần mở Inspector shader tương ứng. Không có bằng chứng đủ để tuyên bố mọi material là shader tự viết hoặc mọi bề mặt dùng shader riêng.

Các shader/Shader Graph trên đĩa phần lớn thuộc TextMeshPro và tài nguyên demo được nhập. Chưa tìm thấy một hệ shader gameplay tùy biến riêng chỉ từ các tệp đã liệt kê. Không xác nhận đã bake lightmap, occlusion culling hoặc áp dụng một bộ hậu kỳ cuối cùng nếu chưa kiểm tra cụ thể.

### 9.5. Âm thanh đã gán và phần thiếu

Không thấy một lớp `AudioManager` trung tâm trong mã riêng. Âm thanh được từng controller quản lý qua AudioSource và clip cấu hình. Các hàm `Play()` bỏ qua null clip; state exit dừng các nguồn không còn phù hợp, một số attack tail được phép còn sau thua. Door có nguồn bước chân di chuyển từ xa tới gần và fade; các nhóm knock có khoảng nghỉ theo độ dài clip, không phát lại mỗi frame. Window tách các nhóm knock, opening, breathing, retreat/attack và manual close.

Bảy tệp MP3 hiện diện và được tài liệu ánh xạ âm thanh cùng cấu hình dùng làm bằng chứng:

| Nhóm | Tệp | Vai trò |
|---|---|---|
| MainDoorMonster | `Walking.mp3` | Bước chân đến/rút lui |
| MainDoorMonster | `GentleKnocking.mp3` | Gõ cửa nhẹ |
| MainDoorMonster | `AgressiveKnocking.mp3` | Đập cửa mạnh; tên tệp giữ nguyên cách viết hiện có |
| MainDoorMonster | `OpenDoor.mp3` | Tiếng mở cửa theo lúc cửa bắt đầu chuyển động |
| UnderTheBedMonster | `Scratching.mp3` | Cào dưới giường |
| WindowMonster | `KnockingWindow.mp3` | Gõ kính nhẹ và tăng mạnh bằng tham số nguồn |
| WindowMonster | `OpenWindow.mp3` | Mở cửa sổ |

Đường dẫn gốc: `Assets/BedroomPrototype/Audios/`. Tài liệu `Gameplay/MonsterAudio/FinalAudioReport.md` mô tả nguồn monster theo không gian 3D, player breathing/gasp 2D và nhiều slot optional trống. Không nghe thử các clip trong phiên này; không dùng thời lượng ghi trong tài liệu làm số đo mới.

Các thiếu hụt được xác minh trực tiếp qua Inspector hiện tại: normal/heavy breathing, inhale/gasp, empty-battery sound, opening flies/breathing/ambience và laptop receive/send/typing/cue đều null. `CorpseNight3.asset` có `creak` null. Nhiều slot âm thanh under-bed, latch, listening, retreat, attack và manual closing còn được tài liệu âm thanh ghi là chưa gán. Logic gọi âm thanh tồn tại nhưng trải nghiệm thính giác chưa hoàn thiện. Không có cơ sở để khẳng định người chơi có thể nhận biết đầy đủ mọi thời điểm chỉ qua âm thanh hiện có.

## 10. Cài đặt và triển khai

### 10.1. Quy trình tái lập được từ cấu hình

1. Mở project bằng Unity `6000.4.1f1` theo `ProjectVersion.txt`.
2. Để Unity khôi phục dependency theo manifest/lock file và import tài nguyên.
3. Kiểm tra Console và các liên kết tại scene gameplay, đặc biệt content, schedule, config, camera, body rig, font và locale.
4. Chạy từ `MainMenu` để kiểm tra luồng vào gameplay; scene gameplay trực tiếp phục vụ kiểm tra hệ thống riêng.
5. Đối với build hiện tại, chọn Windows 64-bit, hai scene đã bật theo thứ tự MainMenu → BedroomPrototype_PlayerFigure.
6. Build ra thư mục đầu ra phù hợp và kiểm tra bằng ứng dụng độc lập; bước này **chưa thực hiện trong khảo sát**.

Đây là quy trình dựa cấu hình hiện có, không phải biên bản build thành công. Chưa xác minh installer, trang phát hành, bộ cài, cấu hình máy tối thiểu/khuyến nghị hoặc phiên bản phát hành công khai.

### 10.2. Tình trạng công cụ trong phiên khảo sát

Lệnh shell `unity` không được tìm thấy trên PATH. Unity plugin vẫn kết nối được tới đúng project, báo Editor `ready`, không compiling/domain reload, Play Mode `stopped`. Các lệnh đọc Editor status, scene list/hierarchy, build/player/graphics settings và serialized field hoạt động.

Một truy vấn `script eval` chỉ đọc để tổng hợp target/pipeline/root đã timeout 30 giây; công cụ cảnh báo nó có thể còn chạy. Sau đó truy vấn status vẫn `ready`, Play Mode vẫn dừng; hierarchy và các lệnh chuyên dụng đọc field hoạt động. Kết quả từ truy vấn timeout không được dùng làm bằng chứng. Không cài CLI/package hoặc thay đổi settings để xử lý việc này.

Các hướng dẫn công cụ đã đọc gồm `using-unity/SKILL.md`, `unity-cli.md`, `references/integration-advanced.md`, `unity-pipeline.md` và tài liệu package `Documentation~/commands/scripts.md`, `commands/scenes.md`. Chúng phục vụ cách khảo sát, không phải tài liệu tham khảo học thuật cho khóa luận.

## 11. Kiểm thử và đánh giá

### 11.1. Xác minh mới trong lần lập báo cáo

| Hoạt động | Kết quả và giới hạn |
|---|---|
| Đọc phiên bản, manifest, build scene | Xác định Unity, dependency và hai scene build |
| Editor connection/status | Đúng project, ready, Play Mode dừng, không compiling |
| Scene đang mở | BedroomPrototype_PlayerFigure, 19 root, không dirty tại thời điểm đọc |
| Đọc Inspector/hierarchy | Xác minh các manager, lịch, tài nguyên phòng vệ, laptop, opening, reveal và liên kết camera |
| Console status trực tiếp | Snapshot hiện tại có `compilationFailed = false`, 0 lỗi, 0 cảnh báo, 13 log tại lần đọc đầu |
| Buffer console của plugin | Có 1.416 error và 19 warning lịch sử; không đồng nhất với số lỗi hiện trong Console; chưa quy từng mục lịch sử thành lỗi gameplay |
| Kiểm tra log trên đĩa | Có log shader/import trong `Logs`; tìm mẫu `error CS...`/`Scripts have compiler errors` tại log dự án không trả về kết quả; global Editor.log bị từ chối đọc |
| Gameplay, test fixture, build, profiling | Không chạy mới trong phiên này |

Console sạch không chứng minh gameplay không có bug hoặc build đã thành công. `isDirty = false` là tình trạng lưu của scene đang mở, khác với Git vẫn ghi scene thay đổi so với commit.

### 11.2. Hệ kiểm thử tìm thấy

Các lớp kiểm thử riêng phần lớn là `MonoBehaviour`, chạy coroutine `Start()/Run()`, tự kiểm tra điều kiện, thu `report`, dùng Input System device ảo và ghi JSON vào `Temp/BedroomPrototype`. Trong mã riêng đã tìm không thấy các annotation `[Test]`, `[UnityTest]`, `TestFixture` để kết luận đây là các test NUnit được Test Runner phát hiện tự động. Cài Test Framework không tự biến các fixture này thành test NUnit.

Các lớp kiểm tra thực tế gồm `BedroomFlowPlayModeChecks`, `StoryLightingPlayModeChecks`, `UnderBedPlayModeChecks`, `DoorPlayModeChecks`, `WindowPlayModeChecks`, `NightStateRepairChecks`, `SilentSchedulingPlayModeChecks`, `DefenseResourcePlayModeChecks`, `NarrativePlayModeChecks`, `CorpseCoordinationChecks`, `MonsterAudioPlayModeChecks`. Có `SchedulingTestOverride`, công cụ thống kê và `NarrativeInputTestGuard` hỗ trợ thiết lập/dọn dẹp.

### 11.3. Kết quả lịch sử có tệp chứng minh

`Gameplay/Narrative/Validation/TestSummary.json` khai báo `allPassed = true`, **451 checks** thuộc 9 suite. Các JSON con kiểm tra được có `finished = true`, `passed = true`, `error` rỗng và số mục phù hợp:

| Suite trong summary | Lớp tương ứng | Số check lưu sẵn |
|---|---|---:|
| NarrativeChecks | `NarrativePlayModeChecks` | 61 |
| CoordinationChecks | `CorpseCoordinationChecks` | 14 |
| DefenseResourcePlayModeChecks | Cùng tên | 52 |
| DoorPlayModeChecks | Cùng tên | 29 |
| UnderBedPlayModeChecks | Cùng tên | 41 |
| WindowPlayModeChecks | Cùng tên | 48 |
| NightStateRepairChecks | Cùng tên | 103 |
| MorningNightPlayModeChecks | `BedroomFlowPlayModeChecks` | 70 |
| SilentSchedulingPlayModeChecks | Cùng tên | 33 |
| **Tổng trong snapshot này** | | **451** |

`Gameplay/Resources/Validation/ValidationSummary.json` lưu một đợt khác **376 checks**. `Gameplay/MonsterAudio/Validation/ValidationSummary.json` lưu 3 suite 60/33/52 checks. Ngoài ra có `StoryLightingChecks.json` 33, `DeskControlChecks.json` 9, `UnderBedDebugChecks.json` 13 và các regression copy ở nhiều thư mục. **Không cộng tất cả bản sao thành tổng test độc lập**, vì nhiều kết quả là cùng suite được chạy lại hoặc sao lưu trong các đợt khác nhau.

Phạm vi các tệp/mã kiểm thử ghi nhận: luồng ba ngày; input bàn/đối thoại; typewriter/click/Enter; tạm dừng clock và resource trong intro; reveal; Q liên tục và yêu cầu nhìn; phối hợp defense; blanket phản ứng và bỏ sớm; cửa lắng nghe/gasp; F phải chiếu đúng mặt đủ thời gian; cạn pin/hồi pin/lockout; rời/về giường; kết thúc đêm trong transition; silent window; random seed; chồng giai đoạn cảnh báo. Các tệp `SceneAudit`, `SceneValidation`, `SaveReloadCheck`, `OtherScenesPreserved` là bằng chứng audit lịch sử về liên kết/missing scripts/lưu scene.

Tài liệu `Narrative/Validation/ValidationNotes.md` nói có hai lần regression cửa bị gián đoạn do import/domain reload, một lần để lại InputSettings tạm, sau đó đã bổ sung dọn dẹp/guard và chạy lại thành công. Đây là sự cố công cụ kiểm thử được ghi nhận, không phải bằng chứng một bug gameplay hiện vẫn tồn tại.

### 11.4. Thống kê bộ chọn

`Scheduling/Validation/SchedulingStatistics.json` lưu mô phỏng của `EncounterSchedulingStatistics`, dùng cùng `BedroomEncounterSelection.Choose()` với director. Ví dụ snapshot: trọng số bằng nhau, seed 12345, 1.000 lượt → 361/315/324; trọng số 1/1/3, seed 901, 5.000 lượt → 980/1.001/3.019. Tệp đánh dấu passed/reproducible.

Đây là kết quả mô phỏng đã lưu, không phải benchmark tốc độ, không chứng minh phân bố encounter của một phiên chơi thực tế sau mọi cooldown và ràng buộc. Utility hiện mô phỏng ba loại UnderBed/Door/Window; chưa đủ đánh giá lịch đêm 3 có Corpse. Tiêu chí `chiSquare < 25` là ngưỡng heuristic trong code, không nên trình bày như một kiểm định học thuật chuẩn với mức ý nghĩa đã xác định.

### 11.5. Chưa chạy và cần đánh giá bổ sung

- Tất cả fixture hiện có chưa được chạy lại trong phiên khảo sát; không khẳng định 451 check vẫn pass với scene hiện tại.
- Các test dùng thời gian rút ngắn/config clone và device ảo. Một số suite tắt drain pin để cô lập lịch; không chứng minh độ cân bằng đêm 420 giây.
- Chưa có kết quả kiểm thử riêng đầy đủ cho opening ngày 1, laptop 3D/raycast mới, toàn bộ localization/menu và thay đổi model/font hiện tại trong các snapshot đã đối chiếu.
- Chưa có kết quả mới về Windows standalone, focus input khi alt-tab, độ phân giải khác, tỷ lệ UI/font, FPS, RAM/VRAM, draw call hoặc độ trễ.
- Chưa đánh giá thủ công âm lượng/nhận diện cue bằng tai nghe, góc nhìn/hiệu ứng camera, đọc tin dài, độ hoàn thiện khuôn mặt/reveal hay chất lượng bản Việt.

### 11.6. Lỗi và rủi ro kỹ thuật

Không xác nhận một lỗi gameplay đang tái hiện vì chưa chạy phiên chơi. Các vấn đề có bằng chứng cụ thể là nội dung/clip chưa gán, hook giới thiệu Truth rỗng và thiếu hệ save tiến độ. Các rủi ro suy ra từ mã, cần kiểm thử trước khi gọi là bug:

| Rủi ro suy ra | Cơ sở và tình huống cần kiểm tra |
|---|---|
| Reference Inspector hoặc mảng config trống gây lỗi | Nhiều đường truy cập trực tiếp `phases`, `tasks`, `nightConfigs[...]`, `content.days`; cần audit sau đổi prefab/model |
| Tín hiệu chưa đủ khi cue chữ tắt | Đêm 2/3 tắt text cues, nhiều slot audio còn null; cần chơi bằng nội dung hiện tại |
| Xung đột phòng vệ đêm 3 | Schedule cho concurrent defense, corpse khóa phòng vệ khác, chăn che flashlight; cần kiểm tra timing đầy đủ |
| Thay model ảnh hưởng camera/tư thế/reveal | SetBody dựa Hips và bounds mesh; reveal identity vẫn trỏ renderer cụ thể |
| Chuỗi điều kiện/flag bị sai định danh | Story value/flag/event liên kết bằng string; sai key có thể bỏ dòng hoặc mất sự kiện |
| Bản dịch thiếu nhưng không báo lỗi rõ | `GameText` fallback chuỗi gốc/key; cần kiểm toàn bộ bảng và glyph |
| Tải UI/GC khi dựng lại | Laptop dựng nhiều UI object, các đoạn LINQ/raycast và UI cập nhật thường xuyên; chưa có profiler để kết luận mức ảnh hưởng |
| Tính tái lập kết quả kiểm thử | Snapshot không gắn chắc với commit/config hiện tại; có nhiều bản regression trùng và scene đã đổi |
| Công cụ Editor | Một eval timeout dù lệnh đọc chuyên dụng vẫn hoạt động; không dùng kết quả thiếu để kết luận trạng thái |

Chưa phát hiện bằng chứng một dependency bắt buộc bị thiếu từ Console hiện tại; cũng chưa thực hiện audit toàn bộ GUID/transitive package nên không khẳng định mọi reference trên toàn project hợp lệ. Global Editor.log không đọc được do quyền truy cập, giới hạn này được giữ nguyên.

## 12. Hạn chế và hướng phát triển

### 12.1. Hạn chế hiện tại có bằng chứng

Nội dung âm thanh chưa đầy đủ; giới thiệu riêng của The Truth khi vào bàn còn là hook rỗng; nhiều hình thể/fragment vẫn mang tính prototype. Dữ liệu lựa chọn/flag tồn tại nhưng chưa thấy kết thúc phân nhánh toàn diện. Tiến trình ngày/đêm chưa có luồng save/continue xuống đĩa. Menu Settings có cơ chế chứa các dòng tùy chọn, nhưng code hiện cho thấy ngôn ngữ là tùy chọn được lưu; volume và sensitivity được comment như khả năng bổ sung tương lai, không phải đã cài đặt.

Kiểm thử có nhiều bằng chứng lịch sử nhưng chưa gắn chặt snapshot với phiên bản hiện hành và chưa thay thế đánh giá thủ công/full-length/standalone. Một số gói AI/navigation/multiplayer cài sẵn không được logic gameplay sử dụng; không nên đưa thành thành tựu triển khai.

### 12.2. Hướng phát triển đề xuất, chưa được coi là chức năng hiện hữu

1. Hoàn thiện và gán âm thanh còn thiếu; kiểm thử nhận biết tín hiệu khi không có text cues; cân bằng âm lượng không gian 3D.
2. Viết nội dung first-desk introduction; làm rõ sự khác biệt nội dung ba buổi sáng và tác động thực sự của các lựa chọn.
3. Hoàn thiện corpse/protagonist face, shell/fragment và kiểm lại identity reference sau thay model.
4. Thêm save/continue có schema/versioning nếu phạm vi tốt nghiệp yêu cầu; xác định rõ dữ liệu ngày, choice, flag và tài nguyên cần lưu.
5. Chạy lại suite trên phiên bản chốt, lưu commit/config/build/thiết bị cùng report; chuyển các trường hợp phù hợp sang test tự động dễ phát hiện/chạy trong CI.
6. Chơi thử đủ đêm 420 giây và đánh giá với người dùng trước khi đưa ra kết luận cân bằng hoặc hiệu quả gây sợ.
7. Kiểm thử standalone Windows, localization en/vi, nhiều độ phân giải và focus input; đo hiệu năng bằng Profiler trước khi tối ưu.
8. Rà dependency và nội dung thử nghiệm khi đóng gói; thêm volume/sensitivity/accessibility nếu được chọn làm phạm vi phát triển.

Không có số liệu dự đoán hiệu năng hoặc cam kết các đề xuất này sẽ được triển khai trong báo cáo hiện trạng.

## 13. Danh sách tệp mã nguồn tham chiếu

Các đường dẫn đều tương đối với project root. Tên lớp/phương thức trong các mục trước là điểm tra cứu chính; số dòng có thể thay đổi khi dự án tiếp tục phát triển.

### 13.1. Điều khiển và vòng chơi

| Tệp | Lớp/điểm cần tham chiếu |
|---|---|
| `Assets/BedroomPrototype/Scripts/BedroomPlayerController.cs` | `Awake`, `Update`, `ResetViewPitch` |
| `Assets/BedroomPrototype/Scripts/BedroomPrototypeLook.cs` | Script nhìn prototype; root camera cũ hiện không hoạt động |
| `Assets/BedroomPrototype/Gameplay/Scripts/BedroomPhaseController.cs` | Các enum phase/player; camera/body, bed, retry, morning |
| `Assets/BedroomPrototype/Gameplay/Scripts/PrototypeNightManager.cs` | Clock, `BeginNight`, `Won`, `Began` |
| `Assets/BedroomPrototype/Gameplay/Scripts/PlayerInteractor.cs` | `RefreshTarget`, `Resolve`, input/obstruction guards |
| `Assets/BedroomPrototype/Gameplay/Scripts/BedroomInteractable.cs` | `IInteractable`, action enum và dispatch |
| `Assets/BedroomPrototype/Gameplay/Scripts/MorningTaskManager.cs` | Progress, choice, flag/value, mục tiêu |
| `Assets/BedroomPrototype/Gameplay/Scripts/MorningContent.cs` | Các cấu trúc nội dung morning/chat |
| `Assets/BedroomPrototype/Gameplay/Scripts/TimeOfDayLightingController.cs` | Profile, milestone, `ReevaluateMilestones`, `EnterNight` |
| `Assets/BedroomPrototype/Gameplay/Scripts/RoomLightSwitch.cs` | `SetLight`, `Changed`, tương tác công tắc |
| `Assets/BedroomPrototype/Environment/Scripts/DoorLightLeak.cs` | Hiệu ứng khe sáng cửa |

### 13.2. Encounter và tài nguyên

| Thư mục | Tệp nguồn |
|---|---|
| `Assets/BedroomPrototype/Gameplay/Scheduling/Scripts/` | `NightEncounterSchedule.cs`, `BedroomEncounterSelection.cs`, `EncounterSchedulingStatistics.cs`, `SchedulingTestOverride.cs`, `SilentSchedulingPlayModeChecks.cs` |
| `Assets/BedroomPrototype/Gameplay/UnderBed/Scripts/` | `UnderBedMonsterAI.cs`, `UnderBedEncounterConfig.cs`, `BlanketController.cs`, `UnderBedEncounterHUD.cs`, `UnderBedPlayModeChecks.cs` |
| `Assets/BedroomPrototype/Gameplay/Door/Scripts/` | `BedroomEncounterDirector.cs`, `DoorMonsterEncounter.cs`, `DoorEncounterConfig.cs`, `HoldBreathController.cs`, `DoorEncounterHUD.cs`, `DoorNightDebugEntry.cs`, `DoorPlayModeChecks.cs` |
| `Assets/BedroomPrototype/Gameplay/Window/Scripts/` | `WindowMonsterEncounter.cs`, `WindowEncounterConfig.cs`, `NightFlashlightController.cs`, `BedroomWindowPanel.cs`, `WindowNightExcursion.cs`, `WindowCloseInteractable.cs`, `WindowEncounterHUD.cs`, `WindowNightDebugEntry.cs`, `WindowPlayModeChecks.cs`, `NightStateRepairChecks.cs` |
| `Assets/BedroomPrototype/Gameplay/Narrative/Scripts/` | `DialogueSequence.cs`, `BedroomGameUI.Dialogue.cs`, `MorningOpeningController.cs`, `NightIntroductionController.cs`, `CorpseGlassReveal.cs`, `CorpseEncounterController.cs`, `CorpseEncounterConfig.cs`, `NarrativeDebugHUD.cs`, `NarrativePlayModeChecks.cs`, `CorpseCoordinationChecks.cs` |
| `Assets/BedroomPrototype/Gameplay/UI/Laptop/` | `LaptopChatUI.cs`, `LaptopScreenRaycaster.cs`, `LaptopPixelButton.cs` |
| `Assets/BedroomPrototype/Gameplay/Scripts/` | `BedroomGameUI.cs`, `BedroomFlowPlayModeChecks.cs`, `StoryLightingPlayModeChecks.cs`, cùng các lớp vòng chơi ở mục 13.1 |
| `Assets/BedroomPrototype/Gameplay/Resources/` | `DefenseResourcePlayModeChecks.cs` |
| `Assets/BedroomPrototype/Gameplay/MonsterAudio/` | `MonsterAudioPlayModeChecks.cs` |
| `Assets/BedroomPrototype/Gameplay/Narrative/Editor/` | `NarrativeInputTestGuard.cs` |

Các điểm vào nên mở khi đối chiếu mã encounter: `BedroomEncounterDirector.Update()`, `SelectionBlockedReason()`, `TryBeginDefense()`, `TryAcquireOperation()`, `Release()`; `UnderBedMonsterAI.StartScheduledEncounter()`, `OnCoverStarted()`, `OnCoverReleased()`, `Expose()`, `Succeed()`, `FailDefense()`; `DoorMonsterEncounter.ForceStartEncounter()`, `Change()`, `OnGasp()`, `Fail()`; `WindowMonsterEncounter.TryBegin()`, `Update()`, `BeginRetreat()`, `Finish()`; `NightFlashlightController.Illuminates()`; `BedroomWindowPanel.TryClose()`; `WindowNightExcursion.TryLeaveBed()`/`TryReturnToBed()`; `CorpseEncounterController.StartScheduledEncounter()`, `Update()`, `ApplyCameraEffect()` và `ResetEncounter()`.
| `Assets/BedroomPrototype/Gameplay/UnderBed/Scripts/` | `UnderBedMonsterAI.cs`, `UnderBedEncounterConfig.cs`, `BlanketController.cs`, `UnderBedEncounterHUD.cs`, `UnderBedPlayModeChecks.cs` |
| `Assets/BedroomPrototype/Gameplay/Door/Scripts/` | `BedroomEncounterDirector.cs`, `DoorMonsterEncounter.cs`, `DoorEncounterConfig.cs`, `HoldBreathController.cs`, `DoorEncounterHUD.cs`, `DoorNightDebugEntry.cs`, `DoorPlayModeChecks.cs` |
| `Assets/BedroomPrototype/Gameplay/Window/Scripts/` | `WindowMonsterEncounter.cs`, `WindowEncounterConfig.cs`, `NightFlashlightController.cs`, `BedroomWindowPanel.cs`, `WindowNightExcursion.cs`, `WindowCloseInteractable.cs`, `WindowEncounterHUD.cs`, `WindowNightDebugEntry.cs`, `WindowPlayModeChecks.cs`, `NightStateRepairChecks.cs` |
| `Assets/BedroomPrototype/Gameplay/Resources/` | `DefenseResourcePlayModeChecks.cs` |
| `Assets/BedroomPrototype/Gameplay/MonsterAudio/` | `MonsterAudioPlayModeChecks.cs` |

### 13.3. UI, narrative và menu

| Thư mục | Tệp nguồn |
|---|---|
| `Assets/BedroomPrototype/Gameplay/Scripts/` | `BedroomGameUI.cs`, `BedroomFlowPlayModeChecks.cs`, `StoryLightingPlayModeChecks.cs` |
| `Assets/BedroomPrototype/Gameplay/UI/Laptop/` | `LaptopChatUI.cs`, `LaptopScreenRaycaster.cs`, `LaptopPixelButton.cs` |
| `Assets/BedroomPrototype/Gameplay/Narrative/Scripts/` | `DialogueSequence.cs`, `BedroomGameUI.Dialogue.cs`, `MorningOpeningController.cs`, `NightIntroductionController.cs`, `CorpseEncounterController.cs`, `CorpseEncounterConfig.cs`, `CorpseGlassReveal.cs`, `NarrativeDebugHUD.cs`, `NarrativePlayModeChecks.cs`, `CorpseCoordinationChecks.cs` |
| `Assets/BedroomPrototype/Gameplay/Narrative/Editor/` | `NarrativeInputTestGuard.cs` |
| `Assets/BedroomPrototype/MainMenu/Scripts/` | `MainMenuController.cs`, `SettingsPanel.cs`, `LanguageSelector.cs`, `MenuSelectable.cs` |
| `Assets/BedroomPrototype/Localization/Scripts/` | `GameText.cs`, `GameSettings.cs` |

Tài nguyên mã ngoài hệ gameplay riêng còn có `Assets/TutorialInfo/Scripts/Readme.cs`, editor Readme và các script animation demo/SpineProxy trong `Assets/Kevin Iglesias`. Không đưa các lớp demo này thành thành phần kiến trúc gameplay chính nếu chưa chứng minh có dùng.

### 13.4. Asset và tài liệu bằng chứng quan trọng

- `ProjectSettings/ProjectVersion.txt`, `ProjectSettings/ProjectSettings.asset`, `ProjectSettings/EditorBuildSettings.asset`, `ProjectSettings/GraphicsSettings.asset`.
- `Packages/manifest.json`, `Packages/packages-lock.json`, `Assets/Settings/PC_RPAsset.asset`.
- `Assets/Scenes/MainMenu.unity`, `Assets/Scenes/BedroomPrototype_PlayerFigure.unity`.
- `Assets/InputSystem_Actions.inputactions`.
- `Assets/BedroomPrototype/Gameplay/Data/ThreeMorningPrototype.asset`.
- `Assets/BedroomPrototype/Gameplay/Scheduling/Config/NightSchedule1.asset`, `NightSchedule2.asset`, `NightSchedule3.asset` trong cùng thư mục.
- Các `UnderBedNight1/2/3.asset`, `DoorNight1/2/3.asset`, `WindowNight1/2/3.asset` trong thư mục Config tương ứng.
- `Assets/BedroomPrototype/Gameplay/Narrative/Config/CorpseNight3.asset`.
- `Assets/BedroomPrototype/Gameplay/Narrative/Dialogue/NightIntroduction1.asset`, `NightIntroduction2.asset`, `NightIntroduction3.asset`.
- `Assets/BedroomPrototype/Gameplay/Narrative/Opening/OpeningThoughts_Day1.asset`, `WakeThought_CheckMessages.asset`, `StainedGlassCeilingCookie.png`.
- `Assets/BedroomPrototype/Localization/LocalizationSettings.asset`, thư mục `Locales` và `Tables`.
- `Assets/BedroomPrototype/Gameplay/Narrative/Validation/TestSummary.json` và các JSON suite đi kèm.
- `Assets/BedroomPrototype/Gameplay/Resources/Validation/ValidationSummary.json`, `ValidationNotes.md`.
- `Assets/BedroomPrototype/Gameplay/MonsterAudio/FinalAudioReport.md`, `AudioMapping.md`, `Validation/AudioPlayModeChecks.json`, `Validation/ValidationSummary.json`.
- `Assets/BedroomPrototype/Gameplay/Scheduling/Validation/SchedulingStatistics.json`.
- Các README/Lighting.md và ValidationNotes hiện có chỉ dùng làm thông tin bổ sung, cần đối chiếu mã hiện hành khi có khác biệt.

## 14. Danh sách hình ảnh và sơ đồ cần bổ sung

### 14.1. Ảnh nên chụp thủ công trong Unity

| Mã gợi ý | Nội dung và cách lấy đúng bằng chứng | Chú thích có thể dùng |
|---|---|---|
| H01 | Scene View toàn phòng và Game View; chọn scene gameplay hiện tại | Không gian phòng ngủ và các vị trí tương tác chính |
| H02 | Mở đầu ngày 1: giường, corpse kính màu, prompt nhìn gần | Trình tự tỉnh giấc và định hướng quan sát |
| H03 | Player đứng trước bàn/ghế, prompt E | Tương tác góc nhìn thứ nhất bằng raycast |
| H04 | Sau ngồi bàn, góc nhìn tới laptop và TheTruth | Chuyển tư thế và giới hạn camera khi ngồi |
| H05 | Laptop mở: danh sách liên hệ, lịch sử, unread, lựa chọn | Giao diện nhắn tin trên màn hình 3D |
| H06 | Hai trạng thái seen/typing và nhánh để đã xem | Phản hồi theo lựa chọn và mô phỏng nhịp hội thoại |
| H07 | Hội thoại The Truth, tên speaker và nút lựa chọn | Hiển thị hội thoại chữ và cập nhật tiến độ |
| H08 | Cùng góc phòng ở morning/afternoon/evening/late evening/night | Ánh sáng thay đổi theo mốc nội dung |
| H09 | Checklist đã xong và prompt yêu cầu tắt đèn/lên giường | Điều kiện chuyển từ buổi sáng sang ban đêm |
| H10 | Giới thiệu đêm và clock chưa chạy; sau đó NightGameplay | Tách phần dẫn truyện và đồng hồ sinh tồn |
| H11 | Quái gầm giường lộ mặt và màn hình được chăn che | Phòng vệ bằng thao tác giữ Space đúng thời điểm |
| H12 | Cửa mở/Listening, kèm Inspector trạng thái hơi thở khi cần | Phòng vệ nín thở và tài nguyên hữu hạn |
| H13 | Rọi đèn pin vào collider mặt; pin thấp/cạn | Điều kiện chiếu liên tục và quản lý pin |
| H14 | Cửa sổ còn mở sau khi quái rút; player đứng đóng cửa | Hậu quả để cửa mở và thao tác sửa tình huống |
| H15 | Reveal đêm 3 trước/sau rơi kính, cùng góc dễ so sánh | Sự kiện kể chuyện liên kết với animation |
| H16 | Corpse reaching/resisting với Q và kết quả thành công/thua | Cơ chế kháng cự liên tục theo hướng nhìn |
| H17 | Kết quả thắng, thua, retry và sáng ngày tiếp theo | Hoàn tất vòng chơi và tiến trình ba ngày |
| H18 | Hierarchy mở Player, BedroomGameplay, director và encounter | Tổ chức GameObject/component của scene |
| H19 | Inspector phase và các camera/body anchor; schedule/config asset | Cấu hình dữ liệu thay vì ghi cứng toàn bộ thông số |
| H20 | CharacterController/collider tương tác/face collider, bật gizmos | Thiết kế va chạm và vùng phát hiện |
| H21 | Animator PlayerDesk/PlayerBed và rig corpse | Tư thế nhân vật và kết hợp animation với mã |
| H22 | AudioSource gán clip và cấu hình không gian | Phân bố nguồn âm thanh theo vị trí nguy hiểm |
| H23 | MainMenu/Settings và UI ở cả en/vi | Điều hướng menu và hỗ trợ ngôn ngữ |
| H24 | Build Settings, phiên bản Unity, pipeline asset | Môi trường cài đặt và nền tảng triển khai |
| H25 | Kết quả test mới với phiên bản/config ghi rõ, Console/Profiler | Bằng chứng kiểm thử và đánh giá sau khi thực hiện |

Khi chụp gameplay, nên ghi ngày/đêm, trạng thái, cấu hình đã dùng và việc có bật debug hay không. Ảnh debug dùng minh họa kỹ thuật cần được chú thích riêng. Chụp encounter bằng menu debug trong Play Mode là cách dựng tình huống có kiểm soát; không thay thế một lượt chơi bình thường khi đánh giá độ khó.

### 14.2. Ảnh cũ có trên đĩa

Các tệp như `Gameplay/Validation/LaptopUI.png`, `NightView.png`, `StoryMorning.png`, `StoryAfternoon.png`, `StoryEvening.png`, `StoryNight.png`, `UnderBed/Validation/UnderBedExposed.png`, `UnderBedCovered.png`, `Door/Validation/DoorListening.png`, `Window/Validation/WindowFaceIlluminated.png`, `WindowClosedStanding.png`, `Narrative/Validation/Night1Dialogue.png`, `Night3Reveal.png`, `Night3FaceRevealed.png`, `CorpseResistance.png` đã tồn tại.

Phiên khảo sát chỉ xác nhận tệp tồn tại, chưa đánh giá hình ảnh từng ảnh hoặc tính phù hợp với phiên bản hiện tại. Nên chụp lại bản chốt để tránh dùng ảnh của UI/model/config cũ.

### 14.3. Bộ sơ đồ cho khóa luận

1. **Use-case:** người chơi và các chức năng ở mục 4.2; thể hiện điều kiện mục tiêu/tắt đèn trước ngủ, điều kiện về giường trước phòng vệ.
2. **Activity vòng chơi:** thức dậy → mục tiêu/laptop/Truth → hoàn thành → tắt đèn → lên giường → giới thiệu → lặp quan sát/phòng vệ/đóng cửa → thắng hoặc thua → retry/sáng tiếp.
3. **State diagram:** dùng đúng hai enum phase/tư thế ở mục 5.1 và các enum encounter ở mục 7.2.
4. **Class diagram:** tách controller, dữ liệu ScriptableObject và UI; sử dụng các lớp/interface/event thực tế ở mục 3, 5 và 13.
5. **Sequence:** tương tác E; chọn chat; intro/reveal; Space dưới giường; R/Gasped ở cửa; F/exposure cửa sổ; đóng cửa; Q/resistance; thắng/retry/sang ngày.
6. **Sơ đồ triển khai:** ứng dụng Windows standalone, Unity runtime, dữ liệu local và PlayerPrefs ngôn ngữ; không thêm backend chưa tồn tại.

### 14.4. Hướng dẫn sử dụng báo cáo khi viết khóa luận

Khi chuyển nội dung thành văn phong khóa luận, giữ riêng ba lớp: thiết kế dự định, phần đã cài đặt và kết quả kiểm thử có ngày/phiên bản. Có thể dùng các thông số, đường dẫn, tên lớp và quan hệ trên để mô tả phương pháp triển khai; mọi kết luận về hiệu quả trải nghiệm, hiệu năng, chất lượng mỹ thuật hoặc mức hoàn thiện cần thêm bằng chứng thực nghiệm.

Không biến số check trong JSON thành số người thử nghiệm; không gọi ảnh cũ là ảnh chụp mới; không gọi mô phỏng chọn trọng số là benchmark hiệu năng; không gọi snapshot Console sạch là chứng minh không có lỗi. Báo cáo không cung cấp tài liệu tham khảo học thuật, ảnh chụp mới hay số đo hiệu năng được tạo ra trong phiên khảo sát.
