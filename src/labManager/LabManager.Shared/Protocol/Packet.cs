using System;
using System.Text.Json;

namespace LabManager.Shared.Protocol
{
    public class Packet
    {
        /// <summary>Loại gói tin để PacketRouter điều hướng tới đúng module xử lý</summary>
        public PacketType Type { get; set; }

        /// <summary>ID định danh duy nhất của máy sinh viên (VD: "MAY-01" hoặc GUID)</summary>
        public string MachineId { get; set; } = string.Empty;

        /// <summary>ID của yêu cầu (dùng để khớp Request - Response khi cần phản hồi đồng bộ)</summary>
        public string RequestId { get; set; } = Guid.NewGuid().ToString("N");

        /// <summary>Thời điểm tạo gói tin (UTC)</summary>
        public DateTime Timestamp { get; set; } = DateTime.UtcNow;

        /// <summary>Dữ liệu chi tiết (DTO) được serialize thành chuỗi JSON</summary>
        public string Payload { get; set; } = string.Empty;

        private static readonly JsonSerializerOptions _jsonOptions = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        };

        /// <summary>Đóng gói một object DTO thành chuỗi JSON gán vào Payload</summary>
        public static Packet Create<T>(PacketType type, string machineId, T data, string? requestId = null)
        {
            return new Packet
            {
                Type = type,
                MachineId = machineId,
                RequestId = requestId ?? Guid.NewGuid().ToString("N"),
                Timestamp = DateTime.UtcNow,
                Payload = data is string str ? str : JsonSerializer.Serialize(data, _jsonOptions)
            };
        }

        /// <summary>Giải mã chuỗi JSON trong Payload ra lại object DTO ban đầu</summary>
        public T? GetPayload<T>()
        {
            if (string.IsNullOrWhiteSpace(Payload))
                return default;

            return JsonSerializer.Deserialize<T>(Payload, _jsonOptions);
        }

        public string ToJson() => JsonSerializer.Serialize(this, _jsonOptions);

        public static Packet? FromJson(string json) => JsonSerializer.Deserialize<Packet>(json, _jsonOptions);
    }
}