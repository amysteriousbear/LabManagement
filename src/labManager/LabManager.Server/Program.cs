using LabManager.Server;
using LabManager.Shared.Interfaces;
using LabManager.Teacher.Core;
using System.Diagnostics;
// Giữ nguyên các dòng using và namespace gốc của bạn ở đây

internal static class Program
{
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();

        // --- THÊM 3 DÒNG NÀY ĐỂ TEST SERVER ---
        var logger = new DebugLogger();
        var server = new TeacherServer(logger);
        server.Start(9000);
        // --------------------------------------

        Application.Run(new Form1());
    }
}

// Bắt buộc đặt class phụ ở DƯỚI CÙNG, ngoài class Program
public class DebugLogger : IEventLogger
{
    public void LogInfo(string source, string message)
        => Debug.WriteLine($"[INFO][{source}] {message}");

    public void LogWarning(string source, string message)
        => Debug.WriteLine($"[WARN][{source}] {message}");

    public void LogError(string source, string message, Exception? ex = null)
        => Debug.WriteLine($"[ERROR][{source}] {message} {ex?.Message}");
}