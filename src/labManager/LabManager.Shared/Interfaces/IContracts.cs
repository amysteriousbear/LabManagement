using System;
using System.Threading.Tasks;
using LabManager.Shared.Protocol;

namespace LabManager.Shared.Interfaces
{
    /// <summary>
    /// Giao diện chuẩn cho các phân hệ nghiệp vụ (Administration, Monitoring, Messaging, Remote...).
    /// Mỗi thành viên chỉ cần triển khai giao diện này để nhận gói tin từ tầng Core mà không cần biết chi tiết Socket.
    /// </summary>
    public interface IPacketHandler
    {
        /// <summary>
        /// Kiểm tra xem phân hệ này có chịu trách nhiệm xử lý loại gói tin được truyền vào hay không.
        /// </summary>
        bool CanHandle(PacketType packetType);

        /// <summary>
        /// Xử lý gói tin nhận được một cách bất đồng bộ.
        /// </summary>
        /// <param name="packet">Gói tin đã giải mã từ luồng TCP.</param>
        /// <param name="connectionId">Mã định danh phiên kết nối gửi gói tin tới.</param>
        Task HandlePacketAsync(Packet packet, string connectionId);
    }

    /// <summary>
    /// Giao diện bộ điều phối gói tin (Dispatcher) nằm ở tầng Core.
    /// Nhận gói tin từ mạng và chuyển tiếp đến đúng IPacketHandler đã đăng ký.
    /// </summary>
    public interface IMessageDispatcher
    {
        /// <summary>
        /// Đăng ký một phân hệ xử lý gói tin vào hệ thống.
        /// </summary>
        void RegisterHandler(IPacketHandler handler);

        /// <summary>
        /// Phân phối gói tin vừa nhận được tới các phân hệ phù hợp.
        /// </summary>
        Task DispatchAsync(Packet packet, string connectionId);
    }

    /// <summary>
    /// Giao diện ghi nhật ký sự kiện hệ thống, giúp tầng Core đẩy thông báo trạng thái lên UI
    /// hoặc ghi ra file mà không phụ thuộc trực tiếp vào các Control của WinForms.
    /// </summary>
    public interface IEventLogger
    {
        /// <summary>Ghi thông tin hoạt động bình thường (ví dụ: "Server đã khởi động tại cổng 9000").</summary>
        void LogInfo(string source, string message);

        /// <summary>Ghi cảnh báo (ví dụ: "Máy PC03 phản hồi chậm").</summary>
        void LogWarning(string source, string message);

        /// <summary>Ghi lỗi hệ thống kèm ngoại lệ (nếu có).</summary>
        void LogError(string source, string message, Exception? exception = null);
    }
}