using System;

namespace LabManager.Shared.Interfaces
{
    public enum LogSeverity
    {
        Info,
        Warning,
        Violation, // Vi phạm mở ứng dụng cấm
        Error
    }

    public interface IEventLogger
    {
        /// <summary>Ghi nhận một sự kiện vào hệ thống log (SQLite/JSON) và đẩy lên UI</summary>
        void LogEvent(string machineId, LogSeverity severity, string category, string message);

        /// <summary>Sự kiện bắn ra mỗi khi có log mới để UI (AlertLogControl) cập nhật tức thì</summary>
        event Action<DateTime, string, LogSeverity, string, string>? OnNewLogAdded;
    }
}