# Demo tuần 06

Chạy theo hướng dẫn trong [README](../../README.md). Cấu hình token theo [tài liệu API](API.md). Ảnh Swagger chụp từ API kết nối PostgreSQL trên Supabase của tuần 05. Database đã áp InitialCreate và AddContractSubmission. Lượt chụp dùng cổng 5186. Header Bearer được truyền vào request trình duyệt và giá trị không hiển thị trong ảnh.

Giá trị trong lượt chụp là khách hàng KH06-MXA582W8, hợp đồng HD-2026-018-TH06-MXA582W8 và bảng giá BG06-MXA582W8.

## Khách hàng → Hợp đồng → Trình duyệt

| Ảnh | Request | HTTP | Quan sát |
| --- | --- | --- | --- |
| [01](minh-chung/01-customer-contract-submit/01-tao-khach-hang.png) | `POST /api/customers` | 201 | Tạo khách hàng Minh Phát cho TH06. Lấy ID trong response. |
| [02](minh-chung/01-customer-contract-submit/02-danh-sach-khach-hang.png) | `GET /api/customers` | 200 | Danh sách đọc được khách hàng vừa tạo cùng dữ liệu tuần 5. |
| [03](minh-chung/01-customer-contract-submit/03-chi-tiet-khach-hang.png) | `GET /api/customers/{id}` | 200 | Chi tiết trả đúng ID và mã khách hàng. |
| [04](minh-chung/01-customer-contract-submit/04-cap-nhat-khach-hang.png) | `PUT /api/customers/{id}` | 200 | Đổi tên thành Công ty Minh Phát Logistics (TH06). |
| [05](minh-chung/01-customer-contract-submit/05-tao-hop-dong-draft.png) | `POST /api/contracts` | 201 | Dùng ID khách hàng đã tạo. Hợp đồng Draft, nội dung và thời điểm gửi đều rỗng. |
| [06](minh-chung/01-customer-contract-submit/06-submit-thieu-quyen.png) | `POST /api/contracts/{id}/submit` | 401 | Request chưa mang token demo. US03 AC01 từ chối. |
| [07](minh-chung/01-customer-contract-submit/07-submit-thieu-noi-dung.png) | `POST /api/contracts/{id}/submit` | 422 | Có token hợp lệ và thiếu phạm vi dịch vụ. CTR-02 trả lỗi tại submissionContent. |
| [08](minh-chung/01-customer-contract-submit/08-doc-lai-van-draft.png) | `GET /api/contracts/{id}` | 200 | Sau lỗi, đúng hợp đồng vẫn Draft và submittedAt vẫn rỗng. |
| [09](minh-chung/01-customer-contract-submit/09-chan-chuyen-thang-approved.png) | `PUT /api/contracts/{id}` | 400 | Gửi thêm status Approved để kiểm tra CTR-03. |
| [10](minh-chung/01-customer-contract-submit/10-bo-sung-noi-dung.png) | `PUT /api/contracts/{id}` | 200 | Nhập phạm vi dịch vụ. Hợp đồng vẫn Draft. |
| [11](minh-chung/01-customer-contract-submit/11-submit-thanh-cong.png) | `POST /api/contracts/{id}/submit` | 200 | Hợp đồng chuyển PendingApproval và được lưu thời điểm gửi. |
| [12](minh-chung/01-customer-contract-submit/12-chan-submit-lap.png) | `POST /api/contracts/{id}/submit` | 409 | Cùng ID lần hai trả contract_already_submitted. |
| [13](minh-chung/01-customer-contract-submit/13-chan-sua-pending-approval.png) | `PUT /api/contracts/{id}` | 409 | CTR-01 chặn thay đổi phạm vi dịch vụ khi đang chờ duyệt. |
| [14](minh-chung/01-customer-contract-submit/14-doc-lai-pending-approval.png) | `GET /api/contracts/{id}` | 200 | Trạng thái, thời điểm gửi và nội dung khớp với bước 11. |

## Bảng giá và dòng giá

| Ảnh | Request | HTTP | Quan sát |
| --- | --- | --- | --- |
| [15](minh-chung/02-bang-gia/15-tao-bang-gia.png) | `POST /api/price-lists` | 201 | Tạo bảng giá gắn với hợp đồng đã trình. |
| [16](minh-chung/02-bang-gia/16-danh-sach-bang-gia.png) | `GET /api/price-lists` | 200 | Bảng giá mới xuất hiện trong danh sách. |
| [17](minh-chung/02-bang-gia/17-chi-tiet-bang-gia.png) | `GET /api/price-lists/{id}` | 200 | Đọc ID hợp đồng và thời gian hiệu lực từ bảng giá mới. |
| [18](minh-chung/02-bang-gia/18-chan-don-gia-khong-hop-le.png) | `POST /api/price-lists/{id}/items` | 400 | Từ chối đơn giá âm. |
| [19](minh-chung/02-bang-gia/19-them-dong-gia.png) | `POST /api/price-lists/{id}/items` | 201 | Thêm BOC-XEP với đơn giá 650.000. |
| [20](minh-chung/02-bang-gia/20-danh-sach-dong-gia.png) | `GET /api/price-lists/{id}/items` | 200 | Dòng giá hợp lệ xuất hiện dưới đúng ID bảng giá. |
| [21](minh-chung/02-bang-gia/21-chi-tiet-dong-gia.png) | `GET /api/price-lists/{id}/items/{itemId}` | 200 | Tra cứu đúng dòng giá theo hai ID. |

## Đối chiếu PostgreSQL và xử lý đồng thời

| Ảnh | Request | HTTP | Quan sát |
| --- | --- | --- | --- |
| [22](minh-chung/03-doi-chieu-va-dong-thoi/22-postgresql-truoc-sau-submit.png) | PostgreSQL | — | Kết quả truy vấn trực tiếp PostgreSQL ở hai mốc trước/sau, kèm dòng giá đã lưu. |
| [23](minh-chung/03-doi-chieu-va-dong-thoi/23-submit-dong-thoi.png) | `POST /api/contracts/{id}/submit` đồng thời | `200` và `409` | Dùng một hợp đồng kiểm chứng riêng. PostgreSQL lưu một thời điểm gửi duy nhất. |
| [24](minh-chung/03-doi-chieu-va-dong-thoi/24-supabase-sql-editor.png) | Supabase SQL Editor | — | Truy vấn trực tiếp liên kết khách hàng, hợp đồng PendingApproval, thời điểm gửi, bảng giá và đơn giá. |

Khi xem các ảnh 07, 08, 11 và 14, đối chiếu cùng ID hợp đồng. Ảnh 22 xác nhận dữ liệu trong PostgreSQL sau các request bị từ chối và sau lần gửi hợp lệ.

Trong lượt kiểm tra nâng cấp riêng, hợp đồng được đổi mã khi database còn ở InitialCreate. Sau khi áp AddContractSubmission, mã hợp đồng đã sửa, trạng thái Draft và hai dòng giá tuần 05 vẫn còn.
