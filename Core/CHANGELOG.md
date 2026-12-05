# Lịch sử thay đổi

Dành cho người tích hợp và bảo trì; định dạng theo Keep a Changelog, phiên bản theo SemVer.

## [Unreleased]

## [1.0.0] - 2026-12-05

### Thêm

- Người tích hợp cấu hình catalog local, typed keys, GUID bền và generated Data slot bằng Apply.
- Game dùng Boot sau Data, tiến độ tuyệt đối, unlock, snapshot và subscribe/replay committed state cùng Data import.
- Người phát triển dùng Settings, Undo, Preview/Refactor/Revert, kiểm artifacts khi build, simulation và Debug.
- Người bảo trì chạy test local commit, cạnh tranh với import, cancellation, restart, backup, I/O, migration và generator artifacts.

### Sửa

- Người tích hợp dùng instance `AchievementSdk.Boot`; constructor của `AchievementBootStep` chỉ còn internal. Code từng tự tạo boot step cần chuyển sang `AchievementSdk.Boot`.
- Người bảo trì dùng rename với executable được chọn rõ cho Windows, macOS và Linux Editor; platform ngoài tập hỗ trợ báo lỗi.

### Tích hợp

- Người tích hợp cài Data 1.0.0 và Serializables 2.3.1 từ registry cùng các dependency trong package.json.
- Người tích hợp cần Bootstrapper 2.0.0, Debug 2.0.0 và Utils 5.0.0 cho API đang dùng.
- Người thay target/schema chủ động migrate snapshot qua Data import; không giữ alias API cũ.
