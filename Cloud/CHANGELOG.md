# Lịch sử thay đổi

Dành cho dev game và người bảo trì package; cấu trúc theo Keep a Changelog.

## [Unreleased]

## [3.0.2] - 2026-12-11

- Achievement.Cloud generated bindings no longer insert a linker assembly attribute, avoiding duplicates with other generators in the binding assembly.
- Consumers do not need to declare `AlwaysLinkAssembly`; remove any temporary consumer declaration after upgrading to this version.
- The EditMode fixture registers its own Data/Achievement state in a clean project instead of depending on a consumer-generated catalog.
- The linked-pack review now validates generated registration as a consumer-owned contract, with pinned cross-pack generator coverage and metadata/byte checks.

## [3.0.1] - 2026-12-09

- Dev dùng theme control chung của Utils cho toàn bộ control con trong view giả lập, kể cả thanh cuộn khi nội dung tràn.

## [3.0.0] - 2026-12-08

- Người bảo trì chạy fixture mô phỏng/local cùng sandbox nhiều pack mà không phụ thuộc catalog có sẵn: Cloud khai progress key riêng, local chờ ghi cũ hoàn tất rồi chỉ boot slot test và phục hồi catalog sau test.


### Thay đổi

- Dev cấu hình lịch boot theo profile của Bootstrapper 4.0.0; pack khai mặc định qua `CreateDefaults()` và giữ cấu hình nghiệp vụ riêng.
- Consumer nhận lỗi rõ khi chờ trước kích hoạt hoặc khi profile tắt step; dependency RiseOn khớp các version đã kiểm trong sandbox local.

## [2.0.2] - 2026-12-08

### Thay đổi

- Debug là module tùy chọn, bỏ dependency trực tiếp và tham chiếu Debug khỏi assembly lõi. Cài Debug major 3 để dùng lệnh/panel; trang settings luôn có trạng thái và Install, cảnh báo khi sai major. API chính và dữ liệu lưu giữ nguyên. Dùng Bootstrapper 3.1.0 và Achievement 1.0.4 đã kiểm cùng bản này.

- Dev tích hợp dùng Utils 6.0.0; compiler/scanner rename theo dõi tiến triển và hỗ trợ hủy theo contract của Utils.

## [2.0.1] - 2026-12-07

### Thay đổi

- Người bảo trì dùng lowerCamelCase cho field identity/native achievement nội bộ; dev giữ nguyên API public và dữ liệu receipt.

- Người bảo trì chạy fixture mô phỏng với dữ liệu local đã flush trước khi domain PlayMode đóng.

- Dev tích hợp cài `com.riseon.utils` tối thiểu 5.1.3 theo bản registry đã served.

- Dev tích hợp dùng các bản cùng đợt: `com.riseon.achievement` 1.0.2, `com.riseon.auth` 2.0.1.

- Dev tích hợp cài `com.riseon.bootstrapper` 3.0.1 theo bảng dependency trong README.
- Dev nhận ROAC001 cho thao tác có API AchievementSdk/AchievementCloudSdk; dev dùng reveal/reset đặt `#pragma warning disable ROAC002` cục bộ kèm lý do nền tảng để giữ kiểm wrapper.

## [2.0.0] - 2026-12-06

### Thay đổi

- Dev tạo settings mới có mốc Discard ngay từ lúc tạo; dev mở asset chưa có mốc cần Apply một lần.

- Dev nâng cấp chuyển settings từ `Assets/RiseOn/AchievementCloud/Resources/` sang `Assets/RiseOn/Achievement.Cloud/Resources/`, chuyển generated files sang `Assets/RiseOn/Achievement.Cloud/Generated/`, giữ `.meta`, rồi Apply bindings; không giữ bản sao generated ở đường dẫn cũ. Thay đổi đường dẫn artifact yêu cầu major.
- Dev tìm trang con tại **Project Settings > RiseOn > Achievement > Cloud**, dùng Discard cho sửa bindings chưa Apply và chọn Apply/Discard khi rời trang.
- Dev kiểm desktop/WebGL nhận Unsupported và Boot NotApplicable có lý do; local data/thành tựu tiếp tục dùng được.
- Dev mở Debug thấy caption bắt đầu bằng động từ; Debug cùng đợt nhóm theo displayName của package.
- Dev cài các dependency đúng version trong package.json từ registry; dev cài Odin riêng trước khi dùng pack.

## [1.0.0] - 2026-12-05

### Thêm

- Dev đồng bộ commit/import của Achievement qua Auth SignedIn sau boot, với receipt metadata, owner/generation, retry mốc tuyệt đối và lỗi từng key.
- Dev đọc definition/state nullable bằng LoadAsync, mở UI nền tảng bằng ShowAsync, hoặc gọi RetryPendingAsync có CancellationToken.
- Dev cấu hình mapping GUID tại Project Settings > RiseOn > Achievement.Cloud; Apply sinh binding/fingerprint, stale/missing/target mismatch chặn key/build.
- Dev dùng Auth session + Achievement/Data fixture để mô phỏng, Debug để xem local/ACK/pending, ROAC001 để phát hiện bypass API native.

### Sửa

- Dev cài package vào project mới import được metadata của asmdef, analyzer, theme và plugin native; GUID/importer được giữ nguyên.
- Người bảo trì giữ helper đơn dụng trong static local function, truyền context tường minh khi cần.
- Dev mô phỏng theo đúng profile Auth Android/iOS; mapping từ chối platform không được hỗ trợ thay vì lấy ID iOS.

### Tích hợp

- Dev giữ gameplay trên AchievementSdk, không report thêm lần hai; dev thêm AchievementCloudSdk.Boot vào boot plan.
- Dev iOS cài rõ ràng Apple GameKit 4.1.0/Core 3.3.0 trên Mac; dev Windows không cần Apple SDK. Người bảo trì dùng Bootstrapper/Debug 2.0.0 và Utils 5.0.0 phù hợp API hiện hành.
