using System;
using System.Buffers.Binary;
using System.IO;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace LabManager.Shared.Protocol
{
    public static class TcpFraming
    {
        // Giới hạn kích thước gói tin tối đa 10MB để chống tấn công tràn bộ nhớ (OOM)
        private const int MaxPacketSize = 10 * 1024 * 1024;

        /// <summary>
        /// Đóng gói Packet thành mảng byte [4-byte độ dài][N-byte JSON UTF8] và gửi qua NetworkStream
        /// </summary>
        public static async Task SendPacketAsync(NetworkStream stream, Packet packet, CancellationToken ct = default)
        {
            string json = packet.ToJson();
            byte[] payloadBytes = Encoding.UTF8.GetBytes(json);
            int length = payloadBytes.Length;

            if (length > MaxPacketSize)
                throw new InvalidOperationException($"Gói tin vượt quá kích thước cho phép ({length} bytes).");

            // Cấp phát buffer gồm 4 byte header + dữ liệu JSON
            byte[] frame = new byte[4 + length];
            BinaryPrimitives.WriteInt32BigEndian(frame.AsSpan(0, 4), length);
            Buffer.BlockCopy(payloadBytes, 0, frame, 4, length);

            await stream.WriteAsync(frame, 0, frame.Length, ct);
            await stream.FlushAsync(ct);
        }

        /// <summary>
        /// Đọc trọn vẹn 1 gói tin từ NetworkStream. Trả về null nếu kết nối đã đóng sạch sẽ.
        /// </summary>
        public static async Task<Packet?> ReceivePacketAsync(NetworkStream stream, CancellationToken ct = default)
        {
            // Bước 1: Đọc đúng 4 byte đầu tiên để lấy kích thước gói tin
            byte[] lengthBuffer = new byte[4];
            bool headerRead = await ReadExactBytesAsync(stream, lengthBuffer, 4, ct);
            if (!headerRead)
                return null; // Client/Server đã ngắt kết nối

            int payloadLength = BinaryPrimitives.ReadInt32BigEndian(lengthBuffer);

            if (payloadLength <= 0 || payloadLength > MaxPacketSize)
                throw new InvalidDataException($"Độ dài gói tin không hợp lệ: {payloadLength}");

            // Bước 2: Đọc đúng số byte của phần thân JSON
            byte[] payloadBuffer = new byte[payloadLength];
            bool bodyRead = await ReadExactBytesAsync(stream, payloadBuffer, payloadLength, ct);
            if (!bodyRead)
                throw new EndOfStreamException("Kết nối bị ngắt giữa chừng khi đang nhận dữ liệu gói tin.");

            string json = Encoding.UTF8.GetString(payloadBuffer);
            return Packet.FromJson(json);
        }

        /// <summary>
        /// Vòng lặp đảm bảo đọc đủ chính xác 'count' bytes từ luồng TCP (tránh lỗi đọc thiếu gói)
        /// </summary>
        private static async Task<bool> ReadExactBytesAsync(NetworkStream stream, byte[] buffer, int count, CancellationToken ct)
        {
            int totalRead = 0;
            while (totalRead < count)
            {
                int bytesRead = await stream.ReadAsync(buffer, totalRead, count - totalRead, ct);
                if (bytesRead == 0)
                {
                    // Stream trả về 0 nghĩa là đầu bên kia đã đóng socket
                    return false;
                }
                totalRead += bytesRead;
            }
            return true;
        }
    }
}