using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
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
    /// Lõi máy chủ của Giảng viên (Teacher Server).
    /// Đảm nhiệm: Lắng nghe kết nối TCP, quản lý danh sách máy Student, định tuyến gói tin tới các phân hệ.
    /// </summary>
    public class TeacherServer : IMessageDispatcher, IDisposable
    {
        private readonly IEventLogger _logger;
        private readonly List<IPacketHandler> _handlers = new List<IPacketHandler>();
        private readonly ConcurrentDictionary<string, ClientSession> _sessionsByConnectionId = new ConcurrentDictionary<string, ClientSession>();
        private readonly ConcurrentDictionary<string, ClientSession> _sessionsByStudentId = new ConcurrentDictionary<string, ClientSession>();

        private TcpListener? _listener;
        private CancellationTokenSource? _serverCts;
        private bool _isRunning;

        /// <summary>Mã định danh mặc định của Server khi gửi gói tin.</summary>
        public const string ServerSenderId = "TEACHER-SERVER";

        /// <summary>Cổng TCP đang lắng nghe.</summary>
        public int Port { get; private set; }

        /// <summary>Trạng thái hoạt động của Server.</summary>
        public bool IsRunning => _isRunning;

        // Các sự kiện thông báo cho tầng UI (Thùy Linh) cập nhật danh sách máy trên giao diện
        public event Action<ClientSession>? StudentConnected;
        public event Action<ClientSession, string>? StudentDisconnected;
        public event Action<string, HeartbeatPayload>? HeartbeatReceived;

        public TeacherServer(IEventLogger logger)
        {
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        /// <summary>
        /// Đăng ký một phân hệ nghiệp vụ (Messaging, Monitoring, Administration, Remote...) vào bộ định tuyến.
        /// </summary>
        public void RegisterHandler(IPacketHandler handler)
        {
            if (handler == null) throw new ArgumentNullException(nameof(handler));
            if (!_handlers.Contains(handler))
            {
                _handlers.Add(handler);
                _logger.LogInfo("TeacherServer", $"Đã đăng ký bộ xử lý: {handler.GetType().Name}");
            }
        }

        /// <summary>
        /// Khởi động máy chủ TCP tại cổng chỉ định.
        /// </summary>
        public void Start(int port = 9000)
        {
            if (_isRunning)
            {
                _logger.LogWarning("TeacherServer", "Server đang chạy rồi, bỏ qua lệnh khởi động lại.");
                return;
            }

            Port = port;
            _serverCts = new CancellationTokenSource();
            _listener = new TcpListener(IPAddress.Any, port);
            _listener.Start();
            _isRunning = true;

            _logger.LogInfo("TeacherServer", $"Server đã khởi động và đang lắng nghe tại cổng {port}...");
            _ = Task.Run(() => AcceptClientsLoopAsync(_serverCts.Token));
        }

        /// <summary>
        /// Dừng máy chủ và đóng toàn bộ kết nối của các máy Student.
        /// </summary>
        public void Stop()
        {
            if (!_isRunning) return;

            _isRunning = false;
            try { _serverCts?.Cancel(); } catch { }
            try { _listener?.Stop(); } catch { }

            foreach (var session in _sessionsByConnectionId.Values)
            {
                session.Dispose();
            }

            _sessionsByConnectionId.Clear();
            _sessionsByStudentId.Clear();

            _logger.LogInfo("TeacherServer", "Server đã dừng hoạt động.");
        }

        private async Task AcceptClientsLoopAsync(CancellationToken cancellationToken)
        {
            while (!cancellationToken.IsCancellationRequested && _listener != null)
            {
                try
                {
                    TcpClient tcpClient = await _listener.AcceptTcpClientAsync(cancellationToken)
                        .ConfigureAwait(false);

                    // Tối ưu độ trễ cho gói tin nhỏ (chuột/phím Remote Desktop)
                    tcpClient.NoDelay = true;

                    var session = new ClientSession(tcpClient, this, _logger);
                    session.Disconnected += OnSessionDisconnected;

                    if (_sessionsByConnectionId.TryAdd(session.ConnectionId, session))
                    {
                        _logger.LogInfo("TeacherServer", $"Kết nối TCP mới từ {session.RemoteEndPoint} (ConnId: {session.ConnectionId})");
                        session.StartReceiving(cancellationToken);
                    }
                    else
                    {
                        session.Dispose();
                    }
                }
                catch (OperationCanceledException)
                {
                    break;
                }
                catch (ObjectDisposedException)
                {
                    break;
                }
                catch (Exception ex)
                {
                    _logger.LogError("TeacherServer", "Lỗi khi tiếp nhận kết nối TCP mới", ex);
                }
            }
        }

        /// <summary>
        /// Bộ định tuyến trung tâm: nhận gói tin từ ClientSession và phân luồng xử lý.
        /// </summary>
        public async Task DispatchAsync(Packet packet, string connectionId)
        {
            if (!_sessionsByConnectionId.TryGetValue(connectionId, out ClientSession? session))
            {
                return;
            }

            // 1. Xử lý các gói tin thuộc tầng lõi (Core) trước
            switch (packet.Type)
            {
                case PacketType.RegisterStudent:
                    await HandleRegisterStudentAsync(session, packet).ConfigureAwait(false);
                    return;

                case PacketType.Heartbeat:
                    await HandleHeartbeatAsync(session, packet).ConfigureAwait(false);
                    return;

                case PacketType.Disconnect:
                    _logger.LogInfo("TeacherServer", $"Nhận yêu cầu ngắt kết nối từ {session.GetDisplayName()}");
                    session.Dispose();
                    return;
            }

            // 2. Kiểm tra bảo mật cơ bản: từ chối các gói nghiệp vụ nếu máy chưa đăng ký danh tính
            if (!session.IsRegistered)
            {
                _logger.LogWarning("TeacherServer", $"Từ chối gói tin {packet.Type} từ {session.RemoteEndPoint} vì chưa đăng ký.");
                return;
            }

            // 3. Chuyển tiếp gói tin sang các phân hệ đã đăng ký (Messaging, Monitoring, Administration, Remote)
            string effectiveId = session.StudentInfo!.StudentId;
            bool handled = false;

            foreach (var handler in _handlers)
            {
                if (handler.CanHandle(packet.Type))
                {
                    handled = true;
                    try
                    {
                        await handler.HandlePacketAsync(packet, effectiveId).ConfigureAwait(false);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError("TeacherServer", $"Lỗi tại {handler.GetType().Name} khi xử lý {packet.Type}", ex);
                    }
                }
            }

            if (!handled)
            {
                _logger.LogWarning("TeacherServer", $"Không tìm thấy bộ xử lý nào cho gói tin {packet.Type}");
            }
        }

        private async Task HandleRegisterStudentAsync(ClientSession session, Packet packet)
        {
            var payload = packet.GetPayload<RegisterStudentPayload>();
            if (payload == null || string.IsNullOrWhiteSpace(payload.StudentId))
            {
                var rejectAck = new RegisterAckPayload
                {
                    IsAccepted = false,
                    Message = "Thông tin đăng ký không hợp lệ (thiếu StudentId)."
                };
                await session.SendPacketAsync(Packet.Create(PacketType.RegisterAck, rejectAck, ServerSenderId)).ConfigureAwait(false);
                session.Dispose();
                return;
            }

            // Nếu StudentId này đã tồn tại từ một kết nối cũ bị treo, đóng phiên cũ để tránh trùng lặp
            if (_sessionsByStudentId.TryRemove(payload.StudentId, out ClientSession? oldSession))
            {
                _logger.LogWarning("TeacherServer", $"Phát hiện trùng lặp StudentId '{payload.StudentId}'. Đang đóng phiên cũ...");
                oldSession.Dispose();
            }

            session.AttachStudentInfo(payload);
            _sessionsByStudentId[payload.StudentId] = session;

            _logger.LogInfo("TeacherServer", $"Student đăng ký thành công: {payload.MachineName} - {payload.StudentName} (ID: {payload.StudentId})");

            var ackPayload = new RegisterAckPayload
            {
                IsAccepted = true,
                Message = "Đăng ký máy trạm thành công.",
                HeartbeatIntervalSeconds = 5,
                ThumbnailIntervalSeconds = 10
            };

            Packet ackPacket = Packet.Create(PacketType.RegisterAck, ackPayload, ServerSenderId, payload.StudentId);
            await session.SendPacketAsync(ackPacket).ConfigureAwait(false);

            StudentConnected?.Invoke(session);
        }

        private async Task HandleHeartbeatAsync(ClientSession session, Packet packet)
        {
            var payload = packet.GetPayload<HeartbeatPayload>();
            if (payload != null && session.IsRegistered)
            {
                HeartbeatReceived?.Invoke(session.StudentInfo!.StudentId, payload);
            }

            Packet ackPacket = Packet.CreateEmpty(PacketType.HeartbeatAck, ServerSenderId, session.StudentInfo?.StudentId ?? "");
            await session.SendPacketAsync(ackPacket).ConfigureAwait(false);
        }

        private void OnSessionDisconnected(ClientSession session, string reason)
        {
            _sessionsByConnectionId.TryRemove(session.ConnectionId, out _);

            if (session.IsRegistered && session.StudentInfo != null)
            {
                // Chỉ xóa khỏi bảng StudentId nếu đúng là phiên hiện tại (tránh xóa nhầm phiên mới vừa reconnect)
                if (_sessionsByStudentId.TryGetValue(session.StudentInfo.StudentId, out ClientSession? current) &&
                    current.ConnectionId == session.ConnectionId)
                {
                    _sessionsByStudentId.TryRemove(session.StudentInfo.StudentId, out _);
                }

                _logger.LogInfo("TeacherServer", $"Student ngắt kết nối: {session.GetDisplayName()} - Lý do: {reason}");
                StudentDisconnected?.Invoke(session, reason);
            }
        }

        // =====================================================================
        // CÁC HÀM TIỆN ÍCH CHO CÁC PHÂN HỆ GỬI GÓI TIN XUỐNG STUDENT
        // =====================================================================

        /// <summary>
        /// Gửi gói tin tới một máy Student cụ thể dựa theo StudentId.
        /// </summary>
        public async Task<bool> SendToStudentAsync(string studentId, Packet packet, CancellationToken cancellationToken = default)
        {
            if (_sessionsByStudentId.TryGetValue(studentId, out ClientSession? session))
            {
                await session.SendPacketAsync(packet, cancellationToken).ConfigureAwait(false);
                return true;
            }

            _logger.LogWarning("TeacherServer", $"Không tìm thấy máy Student trực tuyến có ID: {studentId}");
            return false;
        }

        /// <summary>
        /// Gửi gói tin đồng loạt tới tất cả các máy Student đã đăng ký thành công.
        /// </summary>
        public async Task BroadcastAsync(Packet packet, CancellationToken cancellationToken = default)
        {
            var registeredSessions = _sessionsByStudentId.Values.ToList();
            if (registeredSessions.Count == 0) return;

            var sendTasks = registeredSessions.Select(s => s.SendPacketAsync(packet, cancellationToken));
            await Task.WhenAll(sendTasks).ConfigureAwait(false);
        }

        /// <summary>
        /// Lấy danh sách tất cả các máy Student đang trực tuyến.
        /// </summary>
        public IReadOnlyList<ClientSession> GetConnectedStudents()
        {
            return _sessionsByStudentId.Values.ToList();
        }

        public void Dispose()
        {
            Stop();
            _serverCts?.Dispose();
        }
    }
}