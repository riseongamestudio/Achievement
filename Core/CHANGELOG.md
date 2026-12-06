# Lịch sử thay đổi

Dành cho người tích hợp và bảo trì; định dạng theo Keep a Changelog, phiên bản theo SemVer.

## [Unreleased]

### Đề xuất 1.0.1

- Dev Apply hoặc Discard toàn bộ draft catalog trước khi Undo applied rename and usages; rename đang sửa cần Preview/Refactor trước. Tool từ chối trước mọi ghi nếu còn draft, giữ nguyên settings, usages và artifact. Dev tích hợp dùng Data 2.0.0.

- Dev tạo settings mới có mốc Discard ngay từ lúc tạo; dev mở asset chưa có mốc cần Apply một lần.

- Dev dùng nút Apply ghi catalog theo đúng phạm vi, Discard để bỏ authoring chưa Apply, và hộp Apply/Discard khi rời trang. Dev đảo rename đã Apply bằng nút riêng có xác nhận và kiểm source riêng với asset Undo.
- Dev mở Debug thấy caption bắt đầu bằng động từ; Debug cùng đợt nhóm theo displayName của package.
- Người phát hành giữ version trong package.json tới bước phát hành; dùng Bootstrapper 3.0.0 đã served và chờ Debug 3.0.0 và dependency nội bộ trong package.json được served. Dev dùng Utils 5.1.1 và Serializables 2.3.1 khi có dependency này.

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
