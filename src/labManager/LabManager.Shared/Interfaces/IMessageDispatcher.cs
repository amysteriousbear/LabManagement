using System;
using System.Threading.Tasks;
using LabManager.Shared.Protocol;

namespace LabManager.Shared.Interfaces
{
    public interface IMessageDispatcher
    {
        /// <summary>Gửi gói tin tới một máy cụ thể (Dùng trên Server)</summary>
        Task SendToMachineAsync(string machineId, Packet packet);

        /// <summary>Gửi gói tin tới toàn bộ các máy đang online (Dùng cho Broadcast / Sync Blacklist)</summary>
        Task BroadcastAsync(Packet packet);

        /// <summary>Gửi gói tin về Server (Dùng trên Client)</summary>
        Task SendToServerAsync(Packet packet);

        /// <summary>Đăng ký hàm xử lý khi nhận được một loại PacketType cụ thể</summary>
        void RegisterHandler(PacketType type, Func<Packet, Task> handler);
    }
}