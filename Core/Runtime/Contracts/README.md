# Hợp đồng Achievement

Game dùng `AchievementKey` cho unlock; key target lớn hơn 1 có kiểu `ProgressAchievementKey` để truyền tổng tiến độ. Game nhận snapshot bất biến gồm định nghĩa và số bước; game kiểm result trước khi đọc entries.

Người làm migration chỉnh bản detached `AchievementState` qua Data; mỗi entry có GUID dạng N, Steps, Target và Schema. Người xóa định nghĩa giữ entry lưu để có thể khôi phục cùng GUID; entry mồ côi vẫn phải hợp lệ. Người đổi target/schema phải chuyển trạng thái explicit, không suy bước từ phần trăm nền tảng.

Game phân biệt `CommittedLocal`, `NoChange`, lỗi dữ liệu và `MigrationRequired`; game đọc `Result.Data` để giữ nguyên mã/phase/exception của Data. Game không dùng observer như một lệnh phát thưởng.

[README chính](../../README.md)
