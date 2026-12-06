using System;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using LabManager.Shared.Interfaces;
using LabManager.Shared.Models;
using LabManager.Shared.Protocol;

namespace LabManager.Teacher.Core
{
    /// <summary>
    /// Đại diện cho một phiên kết nối của một máy Student trên Server (Teacher).
    /// Tách biệt hoàn toàn luồng đọc/ghi mạng của từng máy trạm.
    /// </summary>
    public class ClientSession : IDisposable
    {
        private readonly TcpClient _tcpClient;
        private readonly NetworkStream _networkStream;
        private readonly IMessageDispatcher _dispatcher;
        private readonly IEventLogger _logger;
        private readonly SemaphoreSlim _sendLock = new SemaphoreSlim(1, 1);
        private readonly CancellationTokenSource _sessionCts = new CancellationTokenSource();
        private bool _isDisposed;

        /// <summary>Mã định danh kết nối tạm thời ngay khi TCP vừa nối (trước khi Student gửi gói RegisterStudent).</summary>
        public string ConnectionId { get; }

        /// <summary>Thông tin định danh của máy Student sau khi đăng ký thành công.</summary>
        public RegisterStudentPayload? StudentInfo { get; private set; }

        /// <summary>Trạng thái đã hoàn tất bước đăng ký danh tính hay chưa.</summary>
        public bool IsRegistered => StudentInfo != null;

        /// <summary>Thời điểm nhận gói tin cuối cùng từ Student này (dùng để kiểm tra Timeout).</summary>
        public DateTime LastSeenUtc { get; private set; }

        /// <summary>Địa chỉ IP và cổng của máy Student.</summary>
        public string RemoteEndPoint { get; }

        /// <summary>Sự kiện kích hoạt khi phiên kết nối này bị đóng (do ngắt mạng hoặc lỗi).</summary>
        public event Action<ClientSession, string>? Disconnected;

        public ClientSession(
            TcpClient tcpClient,
            IMessageDispatcher dispatcher,
            IEventLogger logger)
        {
            _tcpClient = tcpClient ?? throw new ArgumentNullException(nameof(tcpClient));
            _dispatcher = dispatcher ?? throw new ArgumentNullException(nameof(dispatcher));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));

            _networkStream = _tcpClient.GetStream();
            ConnectionId = Guid.NewGuid().ToString("N");
            RemoteEndPoint = (_tcpClient.Client.RemoteEndPoint as IPEndPoint)?.ToString() ?? "Unknown";
            LastSeenUtc = DateTime.UtcNow;
        }

        /// <summary>
        /// Cập nhật thông tin định danh sau khi Teacher xác thực gói tin RegisterStudent.
        /// </summary>
        public void AttachStudentInfo(RegisterStudentPayload info)
        {
            StudentInfo = info ?? throw new ArgumentNullException(nameof(info));
        }

        /// <summary>
        /// Bắt đầu vòng lặp lắng nghe gói tin từ máy Student này trên luồng nền.
        /// </summary>
        private CancellationTokenSource? _linkedCts;

        public void StartReceiving(CancellationToken serverToken)
        {
            _linkedCts = CancellationTokenSource.CreateLinkedTokenSource(serverToken, _sessionCts.Token);
            CancellationToken token = _linkedCts.Token;
            _ = Task.Run(() => ReceiveLoopAsync(token));
        }

        private async Task ReceiveLoopAsync(CancellationToken cancellationToken)
        {
            string disconnectReason = "Đóng kết nối bình thường";

            try
            {
                while (!cancellationToken.IsCancellationRequested && _tcpClient.Connected)
                {
                    Packet? packet = await TcpFraming.ReceivePacketAsync(_networkStream, cancellationToken)
                        .ConfigureAwait(false);

                    if (packet == null)
                    {
                        disconnectReason = "Student đã chủ động ngắt kết nối (EOF)";
                        break;
                    }

                    LastSeenUtc = DateTime.UtcNow;

                    // Chuyển gói tin sang bộ điều phối (TeacherServer / các IPacketHandler)
                    await _dispatcher.DispatchAsync(packet, ConnectionId).ConfigureAwait(false);
                }
            }
            catch (OperationCanceledException)
            {
                disconnectReason = "Server dừng hoạt động hoặc hủy phiên";
            }
            catch (Exception ex)
            {
                disconnectReason = $"Lỗi đường truyền: {ex.Message}";
                _logger.LogWarning("ClientSession", $"Mất kết nối với {GetDisplayName()}: {ex.Message}");
            }
            finally
            {
                Disconnected?.Invoke(this, disconnectReason);
                Dispose();
            }
        }

        /// <summary>
        /// Gửi một gói tin tới máy Student này một cách an toàn (thread-safe).
        /// </summary>
        public async Task SendPacketAsync(Packet packet, CancellationToken cancellationToken = default)
        {
            if (_isDisposed || !_tcpClient.Connected)
            {
                return;
            }

            await _sendLock.WaitAsync(cancellationToken).ConfigureAwait(false);
            try
            {
                if (_isDisposed || !_tcpClient.Connected) return;

                await TcpFraming.SendPacketAsync(_networkStream, packet, cancellationToken)
                    .ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                _logger.LogError("ClientSession", $"Không thể gửi gói tin {packet.Type} tới {GetDisplayName()}", ex);
                Dispose();
            }
            finally
            {
                _sendLock.Release();
            }
        }

        public string GetDisplayName()
        {
            if (StudentInfo != null && !string.IsNullOrWhiteSpace(StudentInfo.MachineName))
            {
                return $"{StudentInfo.MachineName} ({StudentInfo.StudentId})";
            }
            return RemoteEndPoint;
        }

        public void Dispose()
        {
            if (_isDisposed) return;
            _isDisposed = true;

            try { _sessionCts.Cancel(); } catch { }
            try { _networkStream.Dispose(); } catch { }
            try { _tcpClient.Close(); } catch { }
            try { _linkedCts?.Dispose(); } catch { }
            try { _sendLock.Dispose(); } catch { }
            try { _sessionCts.Dispose(); } catch { }
        }
    }
}