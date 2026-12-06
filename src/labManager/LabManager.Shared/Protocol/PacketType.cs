namespace LabManager.Shared.Protocol
{
    /// <summary>
    /// Định nghĩa toàn bộ các loại gói tin giao tiếp trong hệ thống quản lý phòng Lab.
    /// Quy ước đặt tên:
    /// - Từ Student gửi lên Teacher: thường mang tính chất báo cáo, đăng ký, phản hồi.
    /// - Từ Teacher gửi xuống Student: thường mang tính chất yêu cầu, lệnh điều khiển, cấu hình.
    /// </summary>
    public enum PacketType
    {
        // =====================================================================
        // 1. PHÂN HỆ KẾT NỐI & ĐỊNH DANH (Core / Session Management)
        // =====================================================================

        /// <summary>Student gửi thông tin định danh máy lên Teacher ngay khi vừa kết nối TCP.</summary>
        RegisterStudent = 100,

        /// <summary>Teacher phản hồi xác nhận kết quả đăng ký cho Student.</summary>
        RegisterAck = 101,

        /// <summary>Student gửi tín hiệu duy trì kết nối định kỳ kèm thông số tài nguyên cơ bản.</summary>
        Heartbeat = 102,

        /// <summary>Teacher phản hồi tín hiệu Heartbeat để Student biết Server vẫn hoạt động.</summary>
        HeartbeatAck = 103,

        /// <summary>Thông báo ngắt kết nối chủ động từ một trong hai phía.</summary>
        Disconnect = 104,


        // =====================================================================
        // 2. PHÂN HỆ QUẢN TRỊ NGUỒN & HỆ THỐNG (Administration)
        // =====================================================================

        /// <summary>Teacher gửi lệnh điều khiển nguồn hoặc khóa máy (Lock, Unlock, Shutdown, Restart, LogOff).</summary>
        PowerCommand = 200,

        /// <summary>Student phản hồi trạng thái sau khi tiếp nhận hoặc thực thi lệnh quản trị.</summary>
        PowerCommandAck = 201,


        // =====================================================================
        // 3. PHÂN HỆ GIÁM SÁT & CẤU HÌNH (Monitoring & Configuration)
        // =====================================================================

        /// <summary>Teacher đồng bộ danh sách tiến trình/trang web bị cấm xuống Student.</summary>
        SyncBlacklist = 300,

        /// <summary>Teacher yêu cầu Student chụp và gửi ảnh thu nhỏ (Thumbnail) màn hình ngay lập tức.</summary>
        RequestThumbnail = 301,

        /// <summary>Student gửi ảnh Thumbnail màn hình (Base64 JPEG) kèm tiêu đề cửa sổ đang mở lên Teacher.</summary>
        ScreenThumbnail = 302,

        /// <summary>Student gửi cảnh báo vi phạm khi phát hiện tiến trình/từ khóa nằm trong Blacklist.</summary>
        ViolationAlert = 303,


        // =====================================================================
        // 4. PHÂN HỆ TRAO ĐỔI TIN NHẮN (Messaging)
        // =====================================================================

        /// <summary>Gửi tin nhắn riêng tư 1-1 giữa Teacher và một Student cụ thể.</summary>
        PrivateChat = 400,

        /// <summary>Teacher gửi thông báo hàng loạt tới tất cả các máy Student trong phòng Lab.</summary>
        BroadcastMessage = 401,


        // =====================================================================
        // 5. PHÂN HỆ ĐIỀU KHIỂN TỪ XA (Remote Desktop)
        // =====================================================================

        /// <summary>Teacher yêu cầu bắt đầu phiên điều khiển/xem màn hình trực tiếp một Student.</summary>
        StartRemoteSession = 500,

        /// <summary>Teacher yêu cầu kết thúc phiên điều khiển từ xa.</summary>
        StopRemoteSession = 501,

        /// <summary>Student gửi khung hình chất lượng cao (Base64 JPEG) liên tục lên Teacher.</summary>
        RemoteScreenFrame = 502,

        /// <summary>Teacher gửi sự kiện thao tác chuột (tọa độ chuẩn hóa 0.0 -> 1.0) xuống Student.</summary>
        RemoteMouseEvent = 503,

        /// <summary>Teacher gửi sự kiện thao tác bàn phím (mã phím ảo VirtualKey) xuống Student.</summary>
        RemoteKeyboardEvent = 504
    }
}