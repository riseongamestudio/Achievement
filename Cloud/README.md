# RiseOn Achievement.Cloud

Dev game dùng `com.riseon.achievement.cloud` để đồng bộ thành tựu đã commit của Achievement lên Play Games hoặc Game Center. Gameplay chỉ gọi `AchievementSdk`; Cloud quan sát commit/import và phiên Auth, không yêu cầu report lần hai.

## Mục lục

- [Yêu cầu](#yêu-cầu)
- [Cài đặt](#cài-đặt)
- [Tổng quan](#tổng-quan)
- [Hướng dẫn nhanh](#hướng-dẫn-nhanh)
- [Thành phần](#thành-phần)
- [Lịch sử thay đổi](#lịch-sử-thay-đổi)
- [Giấy phép](#giấy-phép)

## Yêu cầu

Dev cài các dependency theo bảng; UPM resolve version trong package.json. Dev cài Odin riêng trước khi dùng pack.

| Package hoặc công cụ | Version tối thiểu | Cách có | Dev dùng cho |
|---|---|---|---|
| Unity | 6000.3 | Unity Hub | Chạy Editor và Player |
| Odin Inspector | Bản hỗ trợ Unity 6000.3 | Asset Store, cài tay | Mở Settings và bật gate assembly `ODIN_INSPECTOR` |
| `com.riseon.achievement` | 2.0.0 | UPM, registry RiseOn | Khai catalog và cập nhật thành tựu local |
| `com.riseon.auth` | 3.0.0 | UPM, registry RiseOn | Dùng phiên Play Games hoặc Game Center |
| `com.riseon.bootstrapper` | 4.0.2 | UPM, registry RiseOn | Đăng ký bước khởi tạo và kết quả boot |
| `com.riseon.debug`, tùy chọn | >=3.0.0 <4.0.0 | UPM, cài riêng | Lệnh/panel trong Editor hoặc DEBUG_TOOLS; không cần cho API chính |
| `com.riseon.utils` | 6.1.3 | UPM, registry RiseOn | Dùng Settings controls, DeferredSave và CodeRename |
| `com.google.play.games` | 2.3.0 | UPM, registry RiseOn | Gọi Play Games Android; bridge dùng games-v2 22.1.0 |
| `com.annulusgames.lit-motion` | 2.0.2 | UPM, OpenUPM | Chạy chuyển động giao diện mô phỏng |
| `com.unity.nuget.newtonsoft-json` | 3.2.2 | UPM, Unity Registry | Đọc và ghi snapshot JSON |
| `com.apple.unityplugin.gamekit` | 4.1.0 | Dev iOS cài trên macOS theo Auth | Gọi Game Center hoặc saved-game container |
| `com.apple.unityplugin.core` | 3.3.0 | Dev iOS cài trên macOS theo Auth | Dùng Apple Build Settings và native libraries |

Dev Windows chạy Editor simulation và Android mà không cần Apple SDK. Dev iOS cài Apple packages và native libraries trên Mac theo [Auth](https://github.com/riseongamestudio/Auth#cài-đặt), rồi cấu hình entitlement/container trong Apple Build Settings.

Dev cài các dependency trong bảng từ registry. Người phát triển checkout local có thể override bằng `file:` trong project thử riêng.

## Cài đặt

Dev cài Achievement.Cloud từ registry bằng cấu hình sau; scope cụ thể cho mirror Google ưu tiên hơn scope rộng của OpenUPM.

<!-- riseon:self-install -->
```json
{
  "scopedRegistries": [
    { "name": "RiseOn", "url": "https://upm.riseongamestudio.com", "scopes": ["com.riseon", "com.google.play.games", "com.apple.unityplugin"] },
    { "name": "OpenUPM", "url": "https://package.openupm.com", "scopes": ["com.google", "com.cysharp", "com.annulusgames"] }
  ],
  "dependencies": { "com.riseon.achievement.cloud": "3.0.2" }
}
```
<!-- /riseon:self-install -->

Dev lấy source Git bằng `https://github.com/riseongamestudio/Achievement.git?path=/Cloud`. Người bảo trì thử checkout local bằng `file:D:/Unity/Projects/Achievement/Cloud`. Dev iOS thêm `com.apple.unityplugin.gamekit` 4.1.0 và `com.apple.unityplugin.core` 3.3.0 từ mirror đã kiểm hoặc artifact release 27.0 đã build; version pin không tự chứng minh registry đang phục vụ artifact đó.

## Tổng quan

Dev giữ một catalog Achievement làm nguồn key/target/hidden. Cloud mapping theo GUID, không tạo catalog tiến độ khác. Dev đổi tên key bằng công cụ CodeRename của lõi; binding Cloud không chứa tên symbol nên rename giữ nguyên binding. Dev thay target/schema/ID phải Apply lại; receipt cũ không xác nhận mapping mới.

Game có một BootStep `AchievementCloudSdk.Boot`, Requires Achievement/Auth. Pack subscribe+replay rồi chờ `BootSdk.Completed` trước khi dispatch; completion này là ranh giới các bước chặn của Bootstrapper. Dev giữ bước import/chọn bản Data.Cloud ở nhánh chặn nếu muốn hoàn tất import trước khi đồng bộ. Cloud không tham chiếu Data.Cloud, không chờ mạng để Boot ready. Auth LocalOnly cho Boot Degraded; Achievement vẫn chạy local.

Game có pending khi mốc local cao hơn mốc ACK. Pack lưu owner hash và mốc ACK nhỏ trong metadata opaque của chính DataKey state lõi; Data sở hữu file writer/codec/backup. Pack không có outbox hoặc lịch sử lệnh. Pack claim owner bền trước dispatch đầu tiên. Game đổi từ owner A sang B nhận OwnerMismatch, giữ pending; pack không mở popup hay chuyển thành tựu A sang B.

Game nhận ACK cho đúng owner/generation/mapping và mốc đã gửi. Commit mới trong lúc chờ vẫn pending; import được đọc lại trước dispatch. Crash/mất ACK gửi lại mốc tuyệt đối. Pack giữ high-water ACK khi import local thấp hơn; pack không reset/hạ thành tựu server và không hứa banner exactly-once.

Game tự động được thử đồng bộ khi boot xong, Auth SignedIn trở lại, commit/import hoặc resume. Dev có thể bấm Retry; pack không có retry timer. Game không dùng kết quả ACK làm bằng chứng thiết bị khác đã thấy thành tựu.

## Hướng dẫn nhanh

1. Dev Apply catalog và Data preservation của Achievement; cấu hình Auth theo nền tảng.
2. Dev mở **Project Settings > RiseOn > Achievement > Cloud**, tạo settings, dùng `+` chọn key từ lõi rồi điền Android/iOS ID. Dev có thể tham chiếu constant Android public bằng tên đầy đủ nếu constants nằm trong asmdef; constants thuộc Assembly-CSharp cần được chuyển vào asmdef trước. Dev iOS có một nguồn ID local; tùy chọn GC banners mặc định tắt.
3. Dev bấm **Apply bindings** để sinh source/fingerprint deterministic. Dev sửa source/ID/target bên ngoài sẽ nhận Issues và build guard; mở trang/import/build chỉ kiểm, không tự sửa artifact hay publish console.
4. Dev đưa `AchievementCloudSdk.Boot` vào boot plan. Gameplay tiếp tục gọi `AchievementSdk.UnlockAsync` hoặc `IncrementAsync(key, totalSteps)`.
5. Dev dùng Auth simulation để chọn phiên; Achievement/Data cung cấp fixture local. Dev chọn Success/Offline/Quota/LostAcknowledgment tại Simulation, rồi gọi Retry/Load/Show rõ ràng. Mô phỏng không chứng minh native ACK hoặc console binding.

```csharp
var retry = await AchievementCloudSdk.RetryPendingAsync(cancellationToken);
foreach (var key in retry.Keys) Debug.Log(key.Result);
var platform = await AchievementCloudSdk.LoadAsync(forceReload: true, token: cancellationToken);
var closed = await AchievementCloudSdk.ShowAsync(cancellationToken);
```

Game đọc `CloudRetryResult.Keys` để phân biệt lỗi từng key và pending. Game không SignedIn nhận NotAuthenticated từ Load/Show/Retry, không sign-in ngầm. Game gọi trước Boot nhận NotInitialized; game đang chờ toàn bộ boot nhận NotReady. Caller hủy CancellationToken chỉ hủy waiter; native operation/handle được giữ đến callback cuối. Completion và observer của pack chạy trên Unity thread.

Game dùng Load để đọc DTO managed gồm definition/state/ảnh với nguồn, thời điểm quan sát và freshness nullable. PGS trả một description cho cả trước/sau, XP và URI ảnh; GC ghép descriptions với states theo ID, sao chép PNG rồi release handle. GC không cung cấp exact steps; state/ảnh thiếu giữ null, lỗi từng phần giữ vendor domain/code. Game không suy ngược phần trăm thành counter local. `forceReload` được chuyển cho PGS; GameKit không cung cấp cache freshness hay tham số force tương đương.

Game Android gửi standard unlock khi target=1, incremental bằng setStepsImmediate(totalSteps), không dùng delta; bridge chặn ID/type/target không khớp dữ liệu PGS và không gửi bước 0. Game iOS gửi `floor(100 × steps / target)` bằng decimal đủ rộng, chỉ 100 khi đủ bước. Game không có Reveal/reset API; native hidden và banner có thể khác hidden local. GC có tùy chọn banner, PGS không có công tắc tương đương được pack hứa hỗ trợ.

Game Show mở PGS achievements intent hoặc GKGameCenterViewController achievements. Result Closed chỉ đến từ callback kết thúc; pack không bịa Presented. UI đang mở trả Busy; cancel waiter không thu hồi UI đã gửi. Editor Show dùng UIDocument, skin Editor, sorting order mặc định 31000 chỉnh được trong Simulation; pack không tạo EventSystem hoặc view prefab cho UI mô phỏng chỉ có trong Editor.

Dev dùng **Discard unapplied binding edits** để khôi phục bindings về lần Apply hoặc lúc tạo settings; cấu hình Boot và simulation được giữ. Dev rời trang khi còn sửa bindings sẽ chọn Apply hoặc Discard. Dev đặt settings tại `Assets/RiseOn/Achievement.Cloud/Resources/`, giữ code Apply tại `Assets/RiseOn/Achievement.Cloud/Generated/`, rồi đưa asset và generated files vào source control.

Dev build desktop/WebGL nhận một lỗi khởi tạo rõ và kết quả `Unsupported`; Boot trả `NotApplicable` cho cloud, cho phép phần local tiếp tục. Validator không chặn Player chỉ vì nền tảng ngoài Android/iOS.

Dev mở asset có sẵn nhưng chưa có mốc Discard cần Apply bindings một lần; dev tạo settings mới có mốc Discard ngay từ lúc tạo.

## Thành phần

| Thành phần | Người đọc và công việc |
|---|---|
| Runtime/Contracts | Game đọc result, lỗi và dữ liệu platform managed. |
| Runtime/State | Người bảo trì xem receipt, owner/generation, CAS metadata và pending từ local state. |
| Runtime/Platforms | Người bảo trì xem bridge Android immediate và adapter GameKit giữ handle qua await. |
| Editor | Dev cấu hình một trang Issues → Mappings → Boot → Simulation, với Undo/DeferredSave và thao tác Apply rõ ràng. |
| Analyzer, Generator~ | Dev nhận ROAC001 cho API có wrapper và ROAC002 cho reveal/reset; người bảo trì build/test Roslyn bằng SDK 9.0.321. |
| Tests | Người bảo trì kiểm commit/import/ACK/session, mapping/codegen và mô phỏng trên project thử riêng. |

Dev sửa game gọi native trực tiếp theo ROAC001: mutation dùng AchievementSdk, đọc/UI dùng AchievementCloudSdk. Dev cần reveal/reset ngoài API phải có `#pragma warning disable ROAC002` cục bộ kèm lý do nền tảng. Analyzer kiểm semantic symbol/assembly, chỉ áp cho assembly reference Cloud, miễn đúng identity pack/adapter/vendor. Guard generation có giới hạn trước lệnh đã gửi hoặc bypass native cùng account.

Dev xử lý InvalidMapping bằng sửa/relink/Apply hoặc sửa console; lỗi key đó không biến thành ACK. Dev xử lý NativeFailure theo vendor domain/code rồi retry chủ đích; mạng/quota giữ pending. Dev xử lý DataFailure bằng công cụ Data, không xóa receipt để che lỗi. Dev account-switch giữ state đúng owner; pack không cung cấp reset/claim/reward/backend hay migration owner tự động.

## Lịch sử thay đổi

Dev đọc [CHANGELOG](CHANGELOG.md) để xem API hiện tại.

## Profile khởi động

Dev cấu hình bật/tắt, chặn/nền, predecessor, weight, text, action lỗi và ngưỡng chậm trong **Project Settings > RiseOn > Bootstrapper**, theo từng profile. Pack chỉ khai `CreateDefaults()` và dependency bắt buộc; settings nghiệp vụ vẫn thuộc pack này.

Auto mặc định kích hoạt boot một lần từ scene đầu tiên (scene chưa gán dùng Default). Dev muốn kích hoạt chủ động tắt Auto và gọi `BootSdk.Start(BootProfiles.Gameplay)` sau khi Apply profile keys; hàm trả ngay cùng `BootRun` khi gọi lại cùng profile. Dev `await BootSdk.Completed` để chờ bước chặn hoặc gọi `WhenReady()` trên BootStep tương ứng của pack để đọc kết quả bước. Chờ trước kích hoạt hoặc bước bị tắt báo lỗi rõ; profile khác sau kích hoạt bị từ chối. Dev đọc Snapshot/Report để xem cả bước nền.

## Giấy phép

Dev dùng mã RiseOn theo [MIT](LICENSE.md), phân phối vendor theo license/notice tương ứng. Người bảo trì đối chiếu [PGS AchievementsClient](https://developers.google.com/android/reference/com/google/android/gms/games/AchievementsClient), [GC percentComplete](https://developer.apple.com/documentation/gamekit/gkachievement/percentcomplete) và [Apple release 27.0](https://github.com/apple/unityplugins/releases/tag/27.0) khi cập nhật adapter.

Người phát triển xem **Debug commands** trên trang settings của chính pack. Thiếu Debug có **Install**; sai major có cảnh báo và **Install supported Debug** đầu trang. Module riêng hỗ trợ `[3.0.0,4.0.0)`, không có asset hay trang settings riêng; chỉ thực hiện lệnh khi được gọi.

Người bảo trì chạy `tools/test-debug-module.py` tại gốc repo với Unity/Odin/HiddenDesk. Profile Core kiểm có/vắng Debug thật; Cloud kiểm Debug được hỗ trợ, fixture metadata sai major và fixture Auth loại lệnh/dependency Debug trong bản chép để cô lập module vắng Debug. Auth hiện vẫn kéo Debug bắt buộc, nên consumer Cloud chưa thể vắng Debug hoàn toàn.
