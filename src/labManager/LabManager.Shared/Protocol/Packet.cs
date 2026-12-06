using System;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace LabManager.Shared.Protocol
{
    /// <summary>
    /// Cấu trúc gói tin chuẩn của hệ thống. Mọi thông điệp qua TCP đều được bọc trong lớp này.
    /// </summary>
    public class Packet
    {
        private static readonly JsonSerializerOptions SerializerOptions = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            Converters = { new JsonStringEnumConverter() }
        };

        /// <summary>Mã định danh duy nhất của gói tin (hỗ trợ truy vết log và đối chiếu phản hồi).</summary>
        public string PacketId { get; set; } = Guid.NewGuid().ToString("N");

        /// <summary>Loại gói tin để bộ định tuyến (Dispatcher) phân luồng xử lý.</summary>
        public PacketType Type { get; set; }

        /// <summary>Mã định danh máy gửi (Ví dụ: "TEACHER-SERVER" hoặc mã máy Student).</summary>
        public string SenderId { get; set; } = string.Empty;

        /// <summary>Mã định danh máy nhận (Để trống hoặc "ALL" nếu là gói tin Broadcast).</summary>
        public string TargetId { get; set; } = string.Empty;

        /// <summary>Thời điểm khởi tạo gói tin theo chuẩn UTC.</summary>
        public DateTime TimestampUtc { get; set; } = DateTime.UtcNow;

        /// <summary>Chuỗi JSON chứa dữ liệu chi tiết (DTO) tương ứng với PacketType.</summary>
        public string PayloadJson { get; set; } = string.Empty;

        /// <summary>
        /// Tạo nhanh một gói tin hoàn chỉnh từ một đối tượng DTO bất kỳ.
        /// </summary>
        public static Packet Create<TPayload>(
            PacketType type,
            TPayload payload,
            string senderId = "",
            string targetId = "")
        {
            string json = payload != null
                ? JsonSerializer.Serialize(payload, SerializerOptions)
                : string.Empty;

            return new Packet
            {
                PacketId = Guid.NewGuid().ToString("N"),
                Type = type,
                SenderId = senderId,
                TargetId = targetId,
                TimestampUtc = DateTime.UtcNow,
                PayloadJson = json
            };
        }

        /// <summary>
        /// Tạo nhanh một gói tin không có dữ liệu đính kèm (ví dụ: HeartbeatAck, StopRemoteSession).
        /// </summary>
        public static Packet CreateEmpty(
            PacketType type,
            string senderId = "",
            string targetId = "")
        {
            return new Packet
            {
                PacketId = Guid.NewGuid().ToString("N"),
                Type = type,
                SenderId = senderId,
                TargetId = targetId,
                TimestampUtc = DateTime.UtcNow,
                PayloadJson = string.Empty
            };
        }

        /// <summary>
        /// Chuyển đổi chuỗi PayloadJson bên trong gói tin thành đối tượng DTO cụ thể.
        /// </summary>
        public TPayload? GetPayload<TPayload>()
        {
            if (string.IsNullOrWhiteSpace(PayloadJson))
            {
                return default;
            }

            return JsonSerializer.Deserialize<TPayload>(PayloadJson, SerializerOptions);
        }

        /// <summary>
        /// Chuyển toàn bộ đối tượng Packet thành chuỗi JSON UTF-8.
        /// </summary>
        public string ToJson()
        {
            return JsonSerializer.Serialize(this, SerializerOptions);
        }

        /// <summary>
        /// Khôi phục đối tượng Packet từ chuỗi JSON UTF-8 nhận được trên đường truyền.
        /// </summary>
        public static Packet? FromJson(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                return null;
            }

            return JsonSerializer.Deserialize<Packet>(json, SerializerOptions);
        }
    }
}