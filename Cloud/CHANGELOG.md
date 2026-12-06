# Lịch sử thay đổi

Dành cho dev game và người bảo trì package; cấu trúc theo Keep a Changelog.

## [Unreleased]

### Đề xuất 2.0.0

- Dev tạo settings mới có mốc Discard ngay từ lúc tạo; dev mở asset chưa có mốc cần Apply một lần.

- Dev nâng cấp chuyển settings từ `Assets/RiseOn/AchievementCloud/Resources/` sang `Assets/RiseOn/Achievement.Cloud/Resources/`, chuyển generated files sang `Assets/RiseOn/Achievement.Cloud/Generated/`, giữ `.meta`, rồi Apply bindings; không giữ bản sao generated ở đường dẫn cũ. Thay đổi đường dẫn artifact yêu cầu major.
- Dev tìm trang con tại **Project Settings > RiseOn > Achievement > Cloud**, dùng Discard cho sửa bindings chưa Apply và chọn Apply/Discard khi rời trang.
- Dev kiểm desktop/WebGL nhận Unsupported và Boot NotApplicable có lý do; local data/thành tựu tiếp tục dùng được.
- Dev mở Debug thấy caption bắt đầu bằng động từ; Debug cùng đợt nhóm theo displayName của package.
- Người phát hành giữ version trong package.json tới bước phát hành; chờ Bootstrapper 3.0.0, Debug 3.0.0, Auth 2.0.0 và dependency nội bộ trong package.json được served. Dev dùng Utils 5.1.1 và Serializables 2.3.1 khi có dependency này.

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