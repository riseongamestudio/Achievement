# Mutation và quan sát

Người bảo trì giữ nguyên tắc đọc detached state, kiểm schema và ghi qua Data với expected version. Mutation được xếp hàng trước khi chạy; StaleLocal do import khiến mutation đọc lại snapshot đã chọn. Tổng bước chỉ tăng trong một snapshot local; import có thể chọn snapshot thấp hơn.

Game hủy waiter vẫn để mutation đã nhận chạy trong hàng đợi. Observer nhận replay hiện tại, commit và import trên main thread; dispose/shutdown ngừng giao thông báo. Lỗi callback được log rõ, không làm mất kết quả commit của subscriber khác.

Người bảo trì đối chiếu các điểm lỗi sau khi sửa luồng:

| Bên ghi → bên đọc | Lỗi | Hành vi cần giữ |
|---|---|---|
| Settings → Apply/build | Tên/GUID trùng, target/schema sai, artifacts stale | Issue đầu trang và chặn build; Apply chỉ chạy khi người phát triển bấm |
| Apply → source/game usages | File đổi sau preview, read-only, lỗi ghi/refactor | Báo lỗi cụ thể, khôi phục source/settings; báo aggregate nếu rollback lỗi |
| Data → boot/view | Missing | Trạng thái chưa đạt trong bộ nhớ, chưa tự ghi |
| Data → boot/view | Corrupt, I/O, future schema | Giữ DataFailure cùng Data result; không reset hoặc giả thành công |
| Model → boot/mutation | Progress sai, target/schema khác catalog | InvalidState hoặc MigrationRequired; không thay snapshot |
| Game → mutation | Key lạ, tổng âm/quá target | InvalidKey/InvalidProgress trước khi gửi write |
| Import → mutation đang chờ | Expected version cũ | Đọc lại snapshot Data đã chọn rồi áp mốc tuyệt đối |
| Data commit → game | WriteFailed/ExternalChange | DataFailure; view tiếp tục đọc snapshot committed, giữ lỗi gốc |
| Game cancel → waiter | Dừng chờ sau khi đã nhận mutation | Canceled; mutation đã nhận vẫn được xử lý |
| Callback → subscriber khác | Observer throw | Log exception rõ và tiếp tục giao snapshot cho subscriber khác |
| Reload/shutdown → observer | Callback cũ | Dispose subscription; không phát lại reward/claim |

[README chính](../../README.md)
