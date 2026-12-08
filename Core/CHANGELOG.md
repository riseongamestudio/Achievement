# Lịch sử thay đổi

Dành cho người tích hợp và bảo trì; định dạng theo Keep a Changelog, phiên bản theo SemVer.

## [Unreleased]

## [2.0.0] - 2026-12-08

- Người bảo trì chạy fixture mô phỏng/local cùng sandbox nhiều pack mà không phụ thuộc catalog có sẵn: Cloud khai progress key riêng, local chờ ghi cũ hoàn tất rồi chỉ boot slot test và phục hồi catalog sau test.

- Người bảo trì preview rename chỉ phân tích assembly chứa key và các assembly tham chiếu, vẫn hợp nhất Editor/Player và scripts bị loại bởi điều kiện; không tạo Roslyn compilation cho mọi package không liên quan.


### Thay đổi

- Dev cấu hình lịch boot theo profile của Bootstrapper 4.0.0; pack khai mặc định qua `CreateDefaults()` và giữ cấu hình nghiệp vụ riêng.
- Consumer nhận lỗi rõ khi chờ trước kích hoạt hoặc khi profile tắt step; dependency RiseOn khớp các version đã kiểm trong sandbox local.

## [1.0.4] - 2026-12-08

### Thay đổi

- Debug là module tùy chọn, bỏ dependency trực tiếp và tham chiếu Debug khỏi assembly lõi. Cài Debug major 3 để dùng lệnh/panel; trang settings luôn có trạng thái và Install, cảnh báo khi sai major. API chính và dữ liệu lưu giữ nguyên.
- Dev tích hợp dùng Data 2.0.3; Preview/Refactor tiếp tục dùng contract snapshot của Utils 6.0.0.

## [1.0.3] - 2026-12-08

### Sửa

- Người bảo trì dùng Utils 6.0.0 cho helper test và điều phối rename dùng chung; không còn bản sao FileGuard hoặc compiler runner trong pack.


### Sửa

- Bỏ hướng dẫn cài và cấu hình dịch vụ mở rộng khỏi README package lõi và catalog; người dùng lõi chỉ cần API Achievement/Data local. Danh mục package ở README gốc repo giữ nguyên.
- Test import dùng nhãn snapshot chung, không gắn với nhà cung cấp. Cài Data 2.0.2, Bootstrapper 3.1.0, Debug 3.0.1 và Serializables 3.0.1 đã được kiểm cùng bản này; API và dữ liệu lưu không đổi.

## [1.0.2] - 2026-12-07

### Thay đổi

- Dev Preview/Refactor/Undo rename dùng một lượt phân tích symbol cho Editor, Player và nhánh điều kiện; runner bỏ assembly không có source ứng viên trước khi tạo metadata, giữ kiểm snapshot trước khi ghi.

- Dev tích hợp cài `com.riseon.utils` tối thiểu 5.1.3 để rename trong settings (Preview/Refactor/Undo qua CodeRename) chạy tiến trình phân tích bằng GC workstation, không vượt giới hạn 60 giây ở lần chạy đầu.

- Dev tích hợp dùng các bản cùng đợt: `com.riseon.data` 2.0.1.

- Dev tích hợp cài `com.riseon.bootstrapper` 3.0.1, `com.riseon.serializables` 3.0.0 theo bảng dependency trong README.
- Dev cấu hình catalog bằng serialization Unity; dev lưu snapshot Data dùng model JSON concrete theo contract Data và không gắn converter SerRef/EnumMap.

## [1.0.1] - 2026-12-06

### Thay đổi

- Dev Apply hoặc Discard toàn bộ draft catalog trước khi Undo applied rename and usages; rename đang sửa cần Preview/Refactor trước. Tool từ chối trước mọi ghi nếu còn draft, giữ nguyên settings, usages và artifact. Dev tích hợp dùng Data 2.0.0.

- Dev tạo settings mới có mốc Discard ngay từ lúc tạo; dev mở asset chưa có mốc cần Apply một lần.

- Dev dùng nút Apply ghi catalog theo đúng phạm vi, Discard để bỏ authoring chưa Apply, và hộp Apply/Discard khi rời trang. Dev đảo rename đã Apply bằng nút riêng có xác nhận và kiểm source riêng với asset Undo.
- Dev mở Debug thấy caption bắt đầu bằng động từ; Debug cùng đợt nhóm theo displayName của package.
- Dev cài các dependency đúng version trong package.json từ registry; dev cài Odin riêng trước khi dùng pack.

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
