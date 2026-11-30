using System;
using System.Collections.Generic;
using System.Text;

namespace LabManager.Shared.Protocol
{
    public enum PacketType : int
    {
        // --- 1. Nhóm Kết nối & Trạng thái (Tùng Dương & Anh Dũng) ---
        RegisterRequest = 100,      // Client gửi thông tin máy (Tên, IP, Dãy) khi mới kết nối
        RegisterResponse = 101,     // Server xác nhận chấp nhận/từ chối kết nối
        Heartbeat = 102,            // Client gửi định kỳ (5s/lần) báo vẫn đang online
        MachineStatusUpdate = 103,  // Server cập nhật trạng thái lên UI

        // --- 2. Nhóm Giám sát & Cảnh báo (Chí Đức) ---
        ThumbnailData = 200,        // Client gửi ảnh chụp màn hình thu nhỏ (JPEG nén)
        BlacklistSync = 201,        // Server đẩy danh sách ứng dụng cấm mới xuống Client
        ViolationAlert = 202,       // Client báo động khi phát hiện sinh viên mở app cấm

        // --- 3. Nhóm Tin nhắn & Thông báo (Thùy Linh) ---
        ChatDirect = 300,           // Tin nhắn 1-1 giữa Giáo viên <-> Sinh viên
        ChatBroadcast = 301,        // Thông báo toàn phòng từ Giáo viên -> Tất cả Client

        // --- 4. Nhóm Lệnh quản trị hệ thống (Anh Dũng) ---
        AdminCommand = 400,         // Lệnh: LockScreen, UnlockScreen, Shutdown, Restart, LogOff
        CommandResult = 401,        // Client phản hồi đã thực thi lệnh thành công hay lỗi

        // --- 5. Nhóm Điều khiển từ xa - Remote Control (Đại Dương) ---
        RemoteRequest = 500,        // Giáo viên yêu cầu mở phiên điều khiển máy sinh viên
        RemoteConsentResult = 501,  // Sinh viên bấm Đồng ý / Từ chối trên RemoteConsentDialog
        RemoteFrame = 502,          // Client stream khung hình chất lượng cao lên Server
        RemoteInput = 503,          // Server gửi tọa độ chuột, click, phím bấm xuống Client
        RemoteStop = 504            // Một trong hai bên ngắt phiên điều khiển từ xa
    }
}