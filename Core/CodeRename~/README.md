# Refactor semantic

Người bảo trì giữ Utils CodeRename làm đường refactor Editor. Phần bổ sung biên dịch Roslyn bằng toolchain Unity để kiểm các nhánh `#if` của source Assets/embedded packages, union các thay thế đã bind đúng symbol và giữ nguyên BOM/encoding.

Người phát triển xem Preview trước khi Refactor; source đổi sau Preview làm thao tác thất bại mà không ghi đè sửa đổi mới. Tool giới hạn 10 symbol điều kiện trong mỗi file; vượt giới hạn hoặc không chứng minh được binding thì báo lỗi trước khi sửa source.

Người bảo trì kiểm rename và reverse với key access ở Android/iOS/Editor, XML cref, literal và field trùng tên của type khác. Người bảo trì cũng khóa một artifact chỉ đọc để kiểm Apply giữ source, rồi sửa source sau Preview để kiểm refactor giữ sửa đổi đó.

[README chính](../README.md)
