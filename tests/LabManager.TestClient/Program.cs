using System.Net.Sockets;
using LabManager.Shared.Models;
using LabManager.Shared.Protocol;

Console.OutputEncoding = System.Text.Encoding.UTF8;
Console.WriteLine("=== LABMANAGER TEST CLIENT (GIẢ LẬP STUDENT) ===");

using var client = new TcpClient();
await client.ConnectAsync("127.0.0.1", 9000);
using NetworkStream stream = client.GetStream();
Console.WriteLine("[1] Đã kết nối TCP tới Server 127.0.0.1:9000");

// --- TEST 1: Gửi gói tin nghiệp vụ khi CHƯA đăng ký (Kỳ vọng: Server từ chối/bỏ qua) ---
var unauthorizedChat = new ChatMessagePayload { SenderName = "Hacker", Content = "Gửi lậu trước khi đăng ký" };
await TcpFraming.SendPacketAsync(stream, Packet.Create(PacketType.PrivateChat, unauthorizedChat, "UNKNOWN"));
Console.WriteLine("[2] Đã gửi thử gói tin chưa xác thực.");
await Task.Delay(500);

// --- TEST 2: Đăng ký máy Student chuẩn ---
var registerInfo = new RegisterStudentPayload
{
    StudentId = "PC-01",
    MachineName = "LAB-A2-MAY01",
    StudentName = "Ngô Đức Tùng Dương",
    IpAddress = "127.0.0.1",
    MacAddress = "00-11-22-33-44-55",
    OsVersion = "Windows 11"
};
await TcpFraming.SendPacketAsync(stream, Packet.Create(PacketType.RegisterStudent, registerInfo, "PC-01"));
Packet? ack = await TcpFraming.ReceivePacketAsync(stream);
var ackData = ack?.GetPayload<RegisterAckPayload>();
Console.WriteLine($"[3] Phản hồi đăng ký: Accepted={ackData?.IsAccepted} | Msg={ackData?.Message}");

// --- TEST 3: Kiểm tra dính gói (Packet Sticking) bằng cách bắn liên tiếp 20 gói Heartbeat không nghỉ ---
Console.WriteLine("[4] Bắt đầu bắn dồn dập 20 gói Heartbeat kiểm tra TcpFraming...");
for (int i = 1; i <= 20; i++)
{
    var hb = new HeartbeatPayload { StudentId = "PC-01", CpuUsagePercent = 15 + i, RamUsagePercent = 45.5 };
    await TcpFraming.SendPacketAsync(stream, Packet.Create(PacketType.Heartbeat, hb, "PC-01"));
    Packet? hbAck = await TcpFraming.ReceivePacketAsync(stream);
    if (hbAck?.Type != PacketType.HeartbeatAck)
    {
        Console.WriteLine($"LỖI tại gói thứ {i}: Nhận sai loại gói {hbAck?.Type}");
    }
}
Console.WriteLine("[5] Hoàn tất 20 gói liên tiếp không bị dính/vỡ khung!");

// --- TEST 4: Ngắt kết nối chủ động ---
await TcpFraming.SendPacketAsync(stream, Packet.CreateEmpty(PacketType.Disconnect, "PC-01"));
Console.WriteLine("[6] Đã gửi gói Disconnect. Nhấn phím bất kỳ để thoát.");
Console.ReadKey();