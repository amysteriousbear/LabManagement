using System.Threading.Tasks;

namespace LabManager.Shared.Interfaces
{
    public interface IClientModule
    {
        /// <summary>Tên module (VD: "BlacklistAlertMonitor", "ThumbnailMonitor")</summary>
        string ModuleName { get; }

        /// <summary>Khởi tạo và đăng ký các PacketHandler cần thiết với bộ điều phối mạng</summary>
        void Initialize(IMessageDispatcher dispatcher, string machineId);

        /// <summary>Bắt đầu chạy dịch vụ ngầm</summary>
        Task StartAsync();

        /// <summary>Dừng dịch vụ ngầm và giải phóng tài nguyên (Camera, GDI+, Timer...)</summary>
        Task StopAsync();
    }
}