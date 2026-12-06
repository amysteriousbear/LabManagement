using System;
using System.Collections.Generic;

namespace LabManager.Shared.Models
{
    // =========================================================================
    // 1. DTO PHÂN HỆ KẾT NỐI & ĐỊNH DANH (Core / Session)
    // =========================================================================

    /// <summary>
    /// Dữ liệu Student gửi lên Teacher ngay khi kết nối thành công để khai báo danh tính.
    /// </summary>
    public class RegisterStudentPayload
    {
        /// <summary>Mã định danh duy nhất của máy Student (ví dụ: GUID hoặc tên máy chuẩn hóa).</summary>
        public string StudentId { get; set; } = string.Empty;

        /// <summary>Tên máy tính trên hệ điều hành (MachineName, ví dụ: "LAB1-PC05").</summary>
        public string MachineName { get; set; } = string.Empty;

        /// <summary>Tên tài khoản sinh viên hoặc tên người dùng đăng nhập (ví dụ: "66ANM2 - Nguyễn Văn A").</summary>
        public string StudentName { get; set; } = string.Empty;

        /// <summary>Địa chỉ IP cục bộ trong mạng LAN của máy Student.</summary>
        public string IpAddress { get; set; } = string.Empty;

        /// <summary>Địa chỉ MAC của card mạng chính.</summary>
        public string MacAddress { get; set; } = string.Empty;

        /// <summary>Phiên bản hệ điều hành đang chạy (ví dụ: "Windows 11 Pro").</summary>
        public string OsVersion { get; set; } = string.Empty;
    }

    /// <summary>
    /// Phản hồi từ Teacher xác nhận việc đăng ký máy Student.
    /// </summary>
    public class RegisterAckPayload
    {
        /// <summary>Cho biết đăng ký thành công hay bị từ chối.</summary>
        public bool IsAccepted { get; set; }

        /// <summary>Thông báo chi tiết từ Server (ví dụ: "Kết nối thành công tới phòng Lab A2").</summary>
        public string Message { get; set; } = string.Empty;

        /// <summary>Chu kỳ gửi Heartbeat tính bằng giây mà Teacher quy định (mặc định 5 giây).</summary>
        public int HeartbeatIntervalSeconds { get; set; } = 5;

        /// <summary>Chu kỳ chụp ảnh Thumbnail tính bằng giây (mặc định 10 giây).</summary>
        public int ThumbnailIntervalSeconds { get; set; } = 10;
    }

    /// <summary>
    /// Dữ liệu nhịp tim (Heartbeat) Student gửi định kỳ để báo cáo trạng thái hoạt động.
    /// </summary>
    public class HeartbeatPayload
    {
        /// <summary>Mã định danh của máy Student.</summary>
        public string StudentId { get; set; } = string.Empty;

        /// <summary>Phần trăm sử dụng CPU hiện tại (0 - 100%).</summary>
        public double CpuUsagePercent { get; set; }

        /// <summary>Phần trăm sử dụng RAM hiện tại (0 - 100%).</summary>
        public double RamUsagePercent { get; set; }

        /// <summary>Cho biết máy Student có đang bị khóa màn hình bởi lệnh Teacher hay không.</summary>
        public bool IsScreenLocked { get; set; }
    }


    // =========================================================================
    // 2. DTO PHÂN HỆ QUẢN TRỊ NGUỒN & HỆ THỐNG (Administration)
    // =========================================================================

    /// <summary>
    /// Các loại lệnh quản trị nguồn và trạng thái máy tính từ Teacher xuống Student.
    /// </summary>
    public enum PowerActionType
    {
        /// <summary>Khóa màn hình máy trạm (hiển thị màn hình chờ toàn màn hình).</summary>
        LockScreen = 1,

        /// <summary>Mở khóa màn hình cho phép sinh viên tiếp tục thao tác.</summary>
        UnlockScreen = 2,

        /// <summary>Tắt máy tính từ xa.</summary>
        Shutdown = 3,

        /// <summary>Khởi động lại máy tính từ xa.</summary>
        Restart = 4,

        /// <summary>Đăng xuất phiên làm việc Windows hiện tại.</summary>
        LogOff = 5
    }

    /// <summary>
    /// Gói dữ liệu lệnh quản trị từ Teacher gửi xuống Student.
    /// </summary>
    public class PowerCommandPayload
    {
        /// <summary>Hành động cần thực thi.</summary>
        public PowerActionType Action { get; set; }

        /// <summary>Thời gian đếm ngược (giây) trước khi thực thi đối với lệnh Shutdown/Restart (0 = ngay lập tức).</summary>
        public int DelaySeconds { get; set; } = 0;

        /// <summary>Lời nhắn hiển thị trên màn hình khóa hoặc thông báo trước khi tắt máy.</summary>
        public string ReasonMessage { get; set; } = string.Empty;
    }

    /// <summary>
    /// Phản hồi từ Student sau khi nhận được lệnh quản trị.
    /// </summary>
    public class PowerCommandAckPayload
    {
        /// <summary>Mã định danh máy Student.</summary>
        public string StudentId { get; set; } = string.Empty;

        /// <summary>Loại hành động đã nhận.</summary>
        public PowerActionType Action { get; set; }

        /// <summary>Trạng thái thực thi thành công hay thất bại.</summary>
        public bool IsSuccess { get; set; }

        /// <summary>Ghi chú hoặc thông báo lỗi nếu có.</summary>
        public string Detail { get; set; } = string.Empty;
    }


    // =========================================================================
    // 3. DTO PHÂN HỆ GIÁM SÁT & CẤU HÌNH (Monitoring & Configuration)
    // =========================================================================

    /// <summary>
    /// Danh sách đen (Blacklist) chứa các ứng dụng và trang web bị cấm trong giờ thực hành.
    /// </summary>
    public class BlacklistPayload
    {
        /// <summary>Danh sách tên tiến trình bị cấm (không phân biệt hoa thường, ví dụ: "chrome", "valorant", "steam").</summary>
        public List<string> BlockedProcesses { get; set; } = new List<string>();

        /// <summary>Danh sách từ khóa tiêu đề cửa sổ hoặc tên miền bị cấm (ví dụ: "facebook.com", "youtube").</summary>
        public List<string> BlockedKeywords { get; set; } = new List<string>();

        /// <summary>Nếu true, Student sẽ tự động đóng (Kill) tiến trình vi phạm ngay khi phát hiện.</summary>
        public bool AutoKillProcess { get; set; } = false;
    }

    /// <summary>
    /// Dữ liệu ảnh thu nhỏ (Thumbnail) màn hình Student gửi lên Teacher để hiển thị trên lưới giám sát.
    /// </summary>
    public class ScreenThumbnailPayload
    {
        /// <summary>Mã định danh máy Student.</summary>
        public string StudentId { get; set; } = string.Empty;

        /// <summary>Chuỗi Base64 của ảnh màn hình đã thu nhỏ và nén định dạng JPEG.</summary>
        public string ImageBase64 { get; set; } = string.Empty;

        /// <summary>Chiều rộng ảnh Thumbnail (pixel).</summary>
        public int Width { get; set; }

        /// <summary>Chiều cao ảnh Thumbnail (pixel).</summary>
        public int Height { get; set; }

        /// <summary>Tiêu đề cửa sổ ứng dụng đang hoạt động (Active Window Title) của sinh viên.</summary>
        public string ActiveWindowTitle { get; set; } = string.Empty;
    }

    /// <summary>
    /// Cảnh báo vi phạm được gửi từ Student lên Teacher khi phát hiện sinh viên mở ứng dụng/web cấm.
    /// </summary>
    public class ViolationAlertPayload
    {
        /// <summary>Mã định danh máy Student vi phạm.</summary>
        public string StudentId { get; set; } = string.Empty;

        /// <summary>Tên máy tính vi phạm.</summary>
        public string MachineName { get; set; } = string.Empty;

        /// <summary>Tên tiến trình hoặc từ khóa vi phạm bị phát hiện.</summary>
        public string ViolatedItem { get; set; } = string.Empty;

        /// <summary>Tiêu đề đầy đủ của cửa sổ vi phạm.</summary>
        public string WindowTitle { get; set; } = string.Empty;

        /// <summary>Cho biết tiến trình vi phạm đã bị tự động tắt hay chưa.</summary>
        public bool WasKilled { get; set; }

        /// <summary>Thời điểm phát hiện vi phạm (giờ địa phương).</summary>
        public DateTime DetectedAt { get; set; } = DateTime.Now;
    }


    // =========================================================================
    // 4. DTO PHÂN HỆ TRAO ĐỔI TIN NHẮN (Messaging)
    // =========================================================================

    /// <summary>
    /// Dữ liệu tin nhắn văn bản dùng chung cho cả Chat 1-1 và thông báo Broadcast.
    /// </summary>
    public class ChatMessagePayload
    {
        /// <summary>Tên hiển thị của người gửi (ví dụ: "Giảng viên" hoặc "PC05 - Trần Văn B").</summary>
        public string SenderName { get; set; } = string.Empty;

        /// <summary>Nội dung tin nhắn.</summary>
        public string Content { get; set; } = string.Empty;

        /// <summary>Đánh dấu đây là thông báo toàn phòng (Broadcast) hay tin nhắn riêng tư (1-1).</summary>
        public bool IsBroadcast { get; set; }

        /// <summary>Thời điểm gửi tin nhắn.</summary>
        public DateTime SentAt { get; set; } = DateTime.Now;
    }


    // =========================================================================
    // 5. DTO PHÂN HỆ ĐIỀU KHIỂN TỪ XA (Remote Desktop)
    // =========================================================================

    /// <summary>
    /// Yêu cầu khởi tạo phiên điều khiển/xem màn hình trực tiếp từ Teacher.
    /// </summary>
    public class StartRemotePayload
    {
        /// <summary>Chất lượng nén ảnh JPEG mong muốn (từ 10 đến 100, khuyến nghị 50 - 70).</summary>
        public int JpegQuality { get; set; } = 60;

        /// <summary>Tỷ lệ thu phóng khung hình (ví dụ: 0.75 = giảm kích thước xuống 75% để mượt hơn).</summary>
        public double ScaleFactor { get; set; } = 0.75;

        /// <summary>Cho phép Teacher điều khiển chuột/phím hay chỉ xem màn hình (View-Only).</summary>
        public bool AllowControl { get; set; } = true;
    }

    /// <summary>
    /// Khung hình chất lượng cao truyền liên tục trong phiên Remote Desktop.
    /// </summary>
    public class RemoteFramePayload
    {
        /// <summary>Mã định danh máy Student.</summary>
        public string StudentId { get; set; } = string.Empty;

        /// <summary>Số thứ tự khung hình (dùng để bỏ qua khung hình cũ nếu mạng trễ).</summary>
        public long SequenceNumber { get; set; }

        /// <summary>Chuỗi Base64 của ảnh màn hình nén JPEG.</summary>
        public string ImageBase64 { get; set; } = string.Empty;

        /// <summary>Chiều rộng gốc của màn hình Student (pixel).</summary>
        public int ScreenWidth { get; set; }

        /// <summary>Chiều cao gốc của màn hình Student (pixel).</summary>
        public int ScreenHeight { get; set; }
    }

    /// <summary>
    /// Các loại thao tác chuột trong điều khiển từ xa.
    /// </summary>
    public enum RemoteMouseAction
    {
        Move = 1,
        LeftDown = 2,
        LeftUp = 3,
        RightDown = 4,
        RightUp = 5,
        DoubleClick = 6,
        Wheel = 7
    }

    /// <summary>
    /// Sự kiện chuột từ Teacher gửi xuống Student với tọa độ chuẩn hóa [0.0 -> 1.0].
    /// </summary>
    public class RemoteMouseEventPayload
    {
        /// <summary>Hành động chuột.</summary>
        public RemoteMouseAction Action { get; set; }

        /// <summary>Tọa độ X chuẩn hóa từ 0.0 (mép trái) đến 1.0 (mép phải).</summary>
        public double NormalizedX { get; set; }

        /// <summary>Tọa độ Y chuẩn hóa từ 0.0 (mép trên) đến 1.0 (mép dưới).</summary>
        public double NormalizedY { get; set; }

        /// <summary>Giá trị cuộn con lăn chuột (dương = cuộn lên, âm = cuộn xuống).</summary>
        public int WheelDelta { get; set; }
    }

    /// <summary>
    /// Sự kiện bàn phím từ Teacher gửi xuống Student.
    /// </summary>
    public class RemoteKeyboardEventPayload
    {
        /// <summary>Mã phím ảo Windows (Virtual-Key Code, tương ứng System.Windows.Forms.Keys).</summary>
        public int VirtualKeyCode { get; set; }

        /// <summary>True nếu là sự kiện nhấn phím xuống (KeyDown), False nếu nhả phím (KeyUp).</summary>
        public bool IsKeyDown { get; set; }
    }
}