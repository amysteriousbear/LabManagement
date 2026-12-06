using System;
using System.Buffers.Binary;
using System.IO;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace LabManager.Shared.Protocol
{
    /// <summary>
    /// Cung cấp các phương thức đọc và ghi gói tin qua NetworkStream theo chuẩn Length-Prefix Framing:
    /// [4-byte Header: Độ dài Payload theo chuẩn Big-Endian] + [N-byte Body: Chuỗi JSON UTF-8 của Packet].
    /// </summary>
    public static class TcpFraming
    {
        /// <summary>Kích thước phần đầu chứa độ dài gói tin (4 bytes = 32-bit integer).</summary>
        public const int HeaderSize = 4;

        /// <summary>
        /// Giới hạn kích thước gói tin tối đa (10 MB) để tránh lỗi tràn bộ nhớ khi nhận dữ liệu rác
        /// và đủ sức chứa các khung hình Remote Desktop nén JPEG Base64.
        /// </summary>
        public const int MaxPacketSize = 10 * 1024 * 1024;

        /// <summary>
        /// Đóng gói và gửi bất đồng bộ một Packet xuống NetworkStream.
        /// </summary>
        public static async Task SendPacketAsync(
            NetworkStream stream,
            Packet packet,
            CancellationToken cancellationToken = default)
        {
            if (stream == null) throw new ArgumentNullException(nameof(stream));
            if (packet == null) throw new ArgumentNullException(nameof(packet));

            string json = packet.ToJson();
            byte[] bodyBytes = Encoding.UTF8.GetBytes(json);
            int bodyLength = bodyBytes.Length;

            if (bodyLength > MaxPacketSize)
            {
                throw new InvalidOperationException(
                    $"Kích thước gói tin ({bodyLength} bytes) vượt quá giới hạn cho phép ({MaxPacketSize} bytes).");
            }

            // Cấp phát mảng chứa cả 4 byte header và phần thân dữ liệu để gửi trong một lần gọi WriteAsync
            byte[] frameBuffer = new byte[HeaderSize + bodyLength];

            // Ghi độ dài body vào 4 byte đầu theo chuẩn Big-Endian (Network Byte Order)
            BinaryPrimitives.WriteInt32BigEndian(frameBuffer.AsSpan(0, HeaderSize), bodyLength);

            // Sao chép dữ liệu JSON vào phần thân phía sau
            Buffer.BlockCopy(bodyBytes, 0, frameBuffer, HeaderSize, bodyLength);

            await stream.WriteAsync(frameBuffer, 0, frameBuffer.Length, cancellationToken).ConfigureAwait(false);
            await stream.FlushAsync(cancellationToken).ConfigureAwait(false);
        }

        /// <summary>
        /// Đọc bất đồng bộ một Packet hoàn chỉnh từ NetworkStream.
        /// Trả về null nếu phía bên kia đã đóng kết nối một cách hợp lệ (EOF).
        /// </summary>
        public static async Task<Packet?> ReceivePacketAsync(
            NetworkStream stream,
            CancellationToken cancellationToken = default)
        {
            if (stream == null) throw new ArgumentNullException(nameof(stream));

            // Bước 1: Đọc đủ 4 byte Header để biết độ dài của gói tin sắp tới
            byte[] headerBuffer = new byte[HeaderSize];
            bool isHeaderRead = await ReadExactBytesAsync(stream, headerBuffer, HeaderSize, cancellationToken)
                .ConfigureAwait(false);

            if (!isHeaderRead)
            {
                // Kết nối đã đóng sạch sẽ trước khi đọc gói tin mới
                return null;
            }

            // Giải mã 4 byte Big-Endian thành số nguyên độ dài
            int bodyLength = BinaryPrimitives.ReadInt32BigEndian(headerBuffer);

            if (bodyLength <= 0 || bodyLength > MaxPacketSize)
            {
                throw new InvalidDataException(
                    $"Độ dài gói tin không hợp lệ: {bodyLength} bytes. Dữ liệu luồng TCP có thể bị sai lệch.");
            }

            // Bước 2: Đọc đủ số byte phần thân (Body) theo đúng độ dài đã đọc ở Header
            byte[] bodyBuffer = new byte[bodyLength];
            bool isBodyRead = await ReadExactBytesAsync(stream, bodyBuffer, bodyLength, cancellationToken)
                .ConfigureAwait(false);

            if (!isBodyRead)
            {
                throw new EndOfStreamException(
                    "Kết nối bị ngắt đột ngột trong khi đang nhận phần thân dữ liệu của gói tin.");
            }

            // Bước 3: Chuyển mảng byte UTF-8 thành chuỗi JSON và Deserialize thành đối tượng Packet
            string json = Encoding.UTF8.GetString(bodyBuffer, 0, bodyLength);
            return Packet.FromJson(json);
        }

        /// <summary>
        /// Hàm hỗ trợ đọc chính xác số lượng byte yêu cầu từ luồng mạng (xử lý phân mảnh TCP).
        /// </summary>
        private static async Task<bool> ReadExactBytesAsync(
            NetworkStream stream,
            byte[] buffer,
            int bytesToRead,
            CancellationToken cancellationToken)
        {
            int totalBytesRead = 0;

            while (totalBytesRead < bytesToRead)
            {
                int bytesRead = await stream.ReadAsync(
                    buffer,
                    totalBytesRead,
                    bytesToRead - totalBytesRead,
                    cancellationToken).ConfigureAwait(false);

                if (bytesRead == 0)
                {
                    // Nếu chưa đọc được byte nào thì đây là ngắt kết nối bình thường (trả về false).
                    // Nếu đã đọc dở dang một phần thì ném ngoại lệ mất kết nối giữa chừng.
                    if (totalBytesRead == 0)
                    {
                        return false;
                    }

                    throw new EndOfStreamException("Luồng dữ liệu kết thúc trước khi nhận đủ số byte cần thiết.");
                }

                totalBytesRead += bytesRead;
            }

            return true;
        }
    }
}