# Đóng góp

Tác giả và reviewer đọc [luật RiseOn tại revision tooling đã pin](https://github.com/riseongamestudio/upm/blob/f2dcb42dfeb35108ad7bb104513df4f76eb5b317/CONTRIBUTING.md), kiểm sandbox và ghi thay đổi trong Core/CHANGELOG.md trước khi phát hành.

Tác giả giữ `.cs` UTF-8 BOM + CRLF, không newline cuối; comment tiếng Anh Mỹ. Tác giả giới hạn public API cho game/generated code, dùng Data làm nơi lưu duy nhất và giữ GUID qua rename. Người sửa Editor dùng Utils Section, Undo, DeferredSave; import/open/build chỉ kiểm artifacts, không sinh lại code hoặc sửa game.

Người kiểm dùng bản chép PackageSandbox, thêm Core qua `file:` và vào `testables`; chạy EditMode/PlayMode, compile Android/iOS và profile không Odin. Người chụp settings dùng batchmode trên desktop Win32 riêng, không mở cửa sổ trên desktop người dùng. Người bảo trì Apply catalog Achievement trước, Apply Data preservation sau khi generated assembly compile.

Người phát hành kiểm dependency registry, documentationUrl đúng tag và artifact/preservation rồi thực hiện quy trình phát hành được cấp phép. Người triển khai không push/tag/release trong nhiệm vụ chỉ cho phép commit local.
