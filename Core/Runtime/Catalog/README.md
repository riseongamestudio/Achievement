# Catalog và slot Data

Người tích hợp bấm Apply tại Achievement để sinh `AchievementKeys.g.cs` và assembly `RiseOn.Achievement.Generated`. Data source generator xử lý `DataSlotAttribute`, tạo typed DataKey và đăng ký catalog Data; người tích hợp bấm Apply ở Data sau compile để cập nhật preservation.

Người bảo trì giữ `stateGuid` khi đổi tên row, thêm/xóa định nghĩa hoặc đổi thứ tự. Người tích hợp dùng generated DataKey trong catalog Data để truy cập snapshot; không thêm một registry lưu thứ hai.

[README chính](../../README.md)
