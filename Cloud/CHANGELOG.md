# Lịch sử thay đổi

Dành cho dev game và người bảo trì package; cấu trúc theo Keep a Changelog.

## [Unreleased]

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