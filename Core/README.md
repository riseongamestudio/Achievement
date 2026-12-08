# RiseOn Achievement

Dành cho lập trình viên Unity: `com.riseon.achievement` quản lý thành tựu local, lưu trạng thái qua RiseOn Data và cung cấp typed key để game tự vẽ giao diện.

## Mục lục

- [Yêu cầu](#yêu-cầu)
- [Cài đặt](#cài-đặt)
- [Tổng quan](#tổng-quan)
- [Hướng dẫn nhanh](#hướng-dẫn-nhanh)
- [Đổi tên và migration](#đổi-tên-và-migration)
- [Công cụ](#công-cụ)
- [Thành phần](#thành-phần)
- [Kiểm thử](#kiểm-thử)
- [Lịch sử thay đổi](#lịch-sử-thay-đổi)
- [Giấy phép](#giấy-phép)

## Yêu cầu

Dev cài các dependency theo bảng; UPM resolve version trong package.json. Dev cài Odin riêng trước khi dùng pack.

| Package hoặc công cụ | Version tối thiểu | Cách có | Dev dùng cho |
|---|---|---|---|
| Unity | 6000.3 | Unity Hub | Chạy Editor và Player |
| Odin Inspector | Bản hỗ trợ Unity 6000.3 | Asset Store, cài tay | Mở Settings và bật gate assembly `ODIN_INSPECTOR` |
| `com.riseon.data` | 3.0.0 | UPM, registry RiseOn | Lưu snapshot, backup, import và metadata local |
| `com.riseon.bootstrapper` | 4.0.0 | UPM, registry RiseOn | Đăng ký bước khởi tạo và kết quả boot |
| `com.riseon.debug`, tùy chọn | >=3.0.0 <4.0.0 | UPM, cài riêng | Lệnh/panel trong Editor hoặc DEBUG_TOOLS; không cần cho API chính |
| `com.riseon.utils` | 6.0.0 | UPM, registry RiseOn | Dùng Settings controls và DeferredSave |
| `com.riseon.serializables` | 3.0.1 | UPM, registry RiseOn | Chọn kiểu và cấu hình được serialize |
| `com.unity.nuget.newtonsoft-json` | 3.2.2 | UPM, Unity Registry | Đọc và ghi snapshot JSON |

Dev cài các dependency trong bảng từ registry. Người phát triển checkout local có thể override bằng `file:` trong project thử riêng.

## Cài đặt

Người phát triển từ checkout thêm vào `Packages/manifest.json`:

```json
"com.riseon.achievement": "file:D:/Unity/Projects/Achievement/Core"
```

Người cài từ Git dùng `https://github.com/riseongamestudio/Achievement.git?path=/Core`. Người tích hợp cài Odin riêng.

Người tích hợp cài từ registry bằng cấu hình:

<!-- riseon:self-install -->
```json
{
  "scopedRegistries": [
    { "name": "RiseOn", "url": "https://upm.riseongamestudio.com", "scopes": ["com.riseon"] },
    { "name": "OpenUPM", "url": "https://package.openupm.com", "scopes": ["com.annulusgames"] }
  ],
  "dependencies": { "com.riseon.achievement": "2.0.0" }
}
```
<!-- /riseon:self-install -->

## Tổng quan

Game gọi `AchievementSdk.UnlockAsync(key)` hoặc `IncrementAsync(progressKey, totalSteps)`. `totalSteps` là **tổng đã đạt**, trong khoảng 0..target; gọi lại cùng mốc hoặc mốc thấp hơn là no-op. Kết quả `CommittedLocal` xác nhận Data đã ghi local. Hủy chờ không rút mutation đã nhận vào hàng đợi.

Game gọi API và dispose subscription trên main thread Unity. Game dùng `Load()` để đọc định nghĩa và trạng thái, dùng `ObserveChanges()` để nhận ngay snapshot hiện tại rồi nhận từng commit, kể cả Data import. Getter không tự boot. Game kiểm `snapshot.Result` trước khi vẽ; lỗi corrupt, I/O và schema được giữ nguyên qua `Result.Data`.

Game dùng `entry.Visible`: thành tựu hidden chưa có tiến độ thì ẩn, có bước đầu tiên thì lộ. Game sở hữu UI danh sách, placeholder, luật gameplay, thưởng và claim. Observer thông báo trạng thái, không phải yêu cầu phát thưởng; snapshot được chọn qua Data import có thể thấp hơn snapshot trước và không được merge tự động.

## Hướng dẫn nhanh

1. Người tích hợp mở **Project Settings > RiseOn > Achievement**, bấm **Create settings**, thêm các row `FirstWin` (target 1) và `WinTen` (target 10), rồi bấm **Apply catalog**. Catalog rỗng cũng hợp lệ.
2. Sau khi Unity compile, người tích hợp mở **Data**, bấm **Apply catalog and preservation** để Data sinh preservation cho model tiêu dùng. Data tự nhận một slot `AchievementState`; game không khai thêm key lưu.
3. Người tích hợp thêm `AchievementSdk.Boot` vào boot plan. Bootstrapper tự yêu cầu `DataSdk.Boot` trước bước này.
4. Game dùng typed keys do Apply sinh:

```csharp
using RiseOn.Achievement;
using RiseOn.Achievement.Generated;

var unlocked = await AchievementSdk.UnlockAsync(AchievementKeys.FirstWin);
var progressed = await AchievementSdk.IncrementAsync(AchievementKeys.WinTen, 4);
if (!progressed.IsSuccess) UnityEngine.Debug.LogError(progressed);

var subscription = AchievementSdk.ObserveChanges(change => {
    if (!change.Snapshot.Result.IsSuccess) return;
    foreach (var entry in change.Snapshot.Entries) {
        // Draw the committed state. Rewards belong to gameplay.
    }
});
// Dispose on the main thread when the view closes.
subscription.Dispose();
```

## Đổi tên và migration

Người chỉnh catalog đổi tên row rồi bấm **Preview renames > Refactor usages and apply catalog**. Tool dùng runner Roslyn của pack để kiểm semantic ở Editor, Player và các nhánh điều kiện; GUID định nghĩa và GUID slot Data giữ nguyên. Người muốn hoàn tác refactor dùng **Undo applied rename and usages** (Apply hoặc Discard toàn bộ draft catalog trước; rename đang sửa cần Preview/Refactor) và xác nhận để đảo rename gần nhất trong catalog và source; Undo phần settings riêng khiến artifacts stale và cần Apply đúng tên.

Người xóa row xem danh sách usages và trạng thái trước khi xác nhận. Tool yêu cầu gỡ usages trước và giữ dữ liệu đã lưu. Người thay target/schema thực hiện migration explicit qua snapshot `AchievementState` và `DataSdk.ImportAsync`; giữ GUID, cập nhật `AchievementProgress.Target/Schema`, chọn quy tắc chuyển `Steps`, kiểm kết quả import rồi boot lại. Pack trả `MigrationRequired` khi trạng thái lưu không khớp; pack không tự scale/reset progress.

## Công cụ

Người phát triển dùng **RiseOn > Achievement > Simulation**, bấm **Open local fixture** rồi thử Unlock/Set total bằng cùng API local. Fixture dùng store Editor của Data tại `Library/RiseOn/DataSimulation`; nút **Reset Achievement fixture** chỉ reset slot Achievement sau xác nhận. Người đang Play dùng panel **Achievement / Inspect local achievements** của Debug.

Người sửa source/artifacts xem Issues đầu trang; build chặn catalog chưa Apply hoặc artifacts bị sửa ngoài. Import, mở trang và build không tự sinh code hay sửa cấu hình. Người phát triển có thể thu hẹp settings xuống 300–360 px, dùng Ctrl+Z và Alt+click foldout.

Dev dùng **Discard unapplied catalog edits** để khôi phục authoring về lần Apply hoặc lúc tạo settings; thao tác này giữ source và cấu hình Boot. Dev dùng Preview/Refactor trên trang trước khi rời nếu muốn sửa cả usages của rename; hộp Apply/Discard chỉ áp dụng catalog và artifact của pack. Dev mở lại asset đã tạo trước khi có snapshot cần Apply một lần để có mốc Discard.

## Thành phần

| Người đọc | Thành phần | Mục đích |
|---|---|---|
| Game | [AchievementSdk](Runtime/AchievementSdk.cs) | Boot, đọc, mutation và subscribe |
| Game và người làm migration | [Contracts](Runtime/Contracts/README.md) | Typed keys, result và JSON model |
| Người bảo trì | [Catalog](Runtime/Catalog/README.md) | Generated keys và slot Data |
| Người bảo trì | [State](Runtime/State/README.md) | Queue, phiên bản và observer |
| Người bảo trì | [Generator](Generator~/README.md) | Tích hợp source generators sẵn có |
| Người phát triển | [Editor](Editor/Settings/AchievementSettingsProvider.cs) | Settings, Apply, rename và simulation |

## Kiểm thử

Người bảo trì thêm `com.riseon.achievement` vào `testables` của project thử có Odin rồi chạy Unity Test Runner EditMode và PlayMode. Test fault injection chỉ thay slot fixture của test trong project thử; người chạy dùng bản chép PackageSandbox, không chạy test trên game đang phát triển. Người kiểm player chạy compile Android/iOS riêng; compile chưa xác nhận IL2CPP/stripping trên thiết bị.

Người kiểm lỗi ghi chạy riêng explicit test `RiseOn.Achievement.FaultTests.AchievementFaultTests.WriteFailureRetainsCommittedProgress` bằng `-testFilter` trong một process Unity mới. Data giữ lỗi write cho Flush diagnostics, nên fixture lỗi ghi kết thúc process sau khi kiểm snapshot và file vẫn nguyên.

## Lịch sử thay đổi

Người nâng cấp đọc [CHANGELOG](CHANGELOG.md).

## Profile khởi động

Dev cấu hình bật/tắt, chặn/nền, predecessor, weight, text, action lỗi và ngưỡng chậm trong **Project Settings > RiseOn > Bootstrapper**, theo từng profile. Pack chỉ khai `CreateDefaults()` và dependency bắt buộc; settings nghiệp vụ vẫn thuộc pack này.

Auto mặc định kích hoạt boot một lần từ scene đầu tiên (scene chưa gán dùng Default). Dev muốn kích hoạt chủ động tắt Auto và gọi `BootSdk.Start(BootProfiles.Gameplay)` sau khi Apply profile keys; hàm trả ngay cùng `BootRun` khi gọi lại cùng profile. Dev `await BootSdk.Completed` để chờ bước chặn hoặc gọi `WhenReady()` trên BootStep tương ứng của pack để đọc kết quả bước. Chờ trước kích hoạt hoặc bước bị tắt báo lỗi rõ; profile khác sau kích hoạt bị từ chối. Dev đọc Snapshot/Report để xem cả bước nền.

## Giấy phép

Người phân phối đọc [MIT](LICENSE.md).

Người bảo trì dùng `Utils.CodeRename` dùng chung để hợp nhất symbol-bound edits từ Editor, Player và các nhánh điều kiện trong một preview; dev xem Paths trước khi Refactor, tạo preview mới nếu tập source hoặc bytes đã đổi.

Người phát triển xem **Debug commands** trên trang settings của chính pack. Thiếu Debug có **Install**; sai major có cảnh báo và **Install supported Debug** đầu trang. Module riêng hỗ trợ `[3.0.0,4.0.0)`, không có asset hay trang settings riêng; chỉ thực hiện lệnh khi được gọi.

Người bảo trì chạy `tools/test-debug-module.py` tại gốc repo với Unity/Odin/HiddenDesk, `--package Core --debug with` và `--package Core --debug without` để kiểm có/vắng Debug thật. Thêm `--no-odin` trong project mới để kiểm Requirements; script kiểm Editor, Android/iOS và EditMode/PlayMode.
