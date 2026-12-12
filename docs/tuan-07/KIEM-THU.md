# Kết quả kiểm thử TH7

Ngày 12/12/2026, chạy `dotnet test QTKD.slnx -c Release` với PostgreSQL 17 dành riêng cho kiểm thử. Kết quả **21/21 ca đạt**, gồm 10 unit test và 11 integration test. Bản nộp đính kèm file kết quả `TH7.trx`.

| Mã | Thao tác | Kết quả kiểm chứng | Cách chạy | Kết quả |
| --- | --- | --- | --- | --- |
| TC01 | Tạo khách hàng hợp lệ | HTTP 201. API đọc lại và bản ghi PostgreSQL khớp dữ liệu đã tạo. | Tự động | Pass |
| TC02 | Tạo khách hàng thiếu tên | HTTP 400, có lỗi trường tên. PostgreSQL không có khách hàng với mã đã gửi. | Tự động | Pass |
| TC03 | Sửa hợp đồng Draft | HTTP 200, phạm vi dịch vụ được lưu, trạng thái vẫn Draft. | Tự động | Pass |
| TC04 | Sửa hợp đồng PendingApproval | HTTP 409 với mã `contract_not_editable`. Nội dung, trạng thái và thời điểm gửi giữ nguyên. | Tự động | Pass |
| TC05 | Gửi hợp đồng thiếu phạm vi dịch vụ | HTTP 422 với mã `ctr_02_not_met` và lỗi `submissionContent`. Bản ghi vẫn Draft, chưa có thời điểm gửi. | Tự động | Pass |
| TC06 | Bổ sung phạm vi rồi gửi lại | HTTP 200. API đọc lại và PostgreSQL cùng trả PendingApproval với thời điểm gửi. | Tự động | Pass |
| TC07 | Gán Approved trực tiếp cho Draft | HTTP 400 báo lỗi trường trạng thái. Hợp đồng vẫn Draft trong PostgreSQL. | Tự động | Pass |
| TC08 | Gửi lại một hợp đồng đã trình | HTTP 409 với mã `contract_already_submitted`. Chỉ có một bản ghi theo mã hợp đồng và thời điểm gửi đầu tiên giữ nguyên. | Tự động | Pass |

Các ca tích hợp bổ sung kiểm tra gửi đồng thời, gửi khi thiếu token và từ chối đơn giá âm trước khi lưu dòng giá hợp lệ. [Mã integration test](../../tests/QTKD.Tests/Integration/Week07ApiTests.cs)

## Lỗi khi biên dịch project test

- Tái hiện bằng cách thêm project xUnit tham chiếu API và chạy `dotnet test QTKD.slnx`. Trước khi sửa, trình biên dịch báo `CS1705` khi test sử dụng `QtkdDbContext`.
- Project API biên dịch với EF Core `10.0.14`, trong khi project test nhận `10.0.4` qua chuỗi phụ thuộc Npgsql. Hai project vì vậy tải phiên bản tham chiếu khác nhau.
- Khai báo trực tiếp `Microsoft.EntityFrameworkCore.Relational` trong API và dùng chung phiên bản `10.0.14` với gói Design. Sau khi sửa, solution biên dịch và toàn bộ 21 ca kiểm thử đạt. [Commit sửa lỗi](https://github.com/fatloc/qtkd-phase2/commit/74f91e9158f7401256855d677f0f899bc11adbf1)
