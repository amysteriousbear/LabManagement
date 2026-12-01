namespace LabManager.Shared.Models
{
    public enum MachineStatus { Offline, Online, Locked, Alert }
    public enum AdminCommandType { LockScreen, UnlockScreen, Shutdown, Restart, LogOff }
    public enum RemoteInputType { MouseMove, MouseLeftDown, MouseLeftUp, MouseRightDown, MouseRightUp, KeyDown, KeyUp }

    public class MachineInfo
    {
        public string MachineId { get; set; } = "";
        public string MachineName { get; set; } = "";
        public string IpAddress { get; set; } = "";
        public string RowName { get; set; } = "Dãy A";
        public MachineStatus Status { get; set; }
    }

    public class ChatDto
    {
        public string SenderName { get; set; } = "";
        public string TargetMachineId { get; set; } = "";
        public string Content { get; set; } = "";
        public bool IsBroadcast { get; set; }
    }

    public class AlertDto
    {
        public string MachineId { get; set; } = "";
        public string ProcessName { get; set; } = "";
        public string WindowTitle { get; set; } = "";
    }

    public class BlacklistItem
    {
        public string ProcessName { get; set; } = "";
        public string DisplayName { get; set; } = "";
    }

    public class AdminCommandDto
    {
        public AdminCommandType Command { get; set; }
    }

    public class RemoteFrameDto
    {
        public string ImageBase64 { get; set; } = "";
        public bool IsThumbnail { get; set; }
    }

    public class RemoteInputDto
    {
        public RemoteInputType InputType { get; set; }
        public double NormalizedX { get; set; }
        public double NormalizedY { get; set; }
        public int KeyCode { get; set; }
    }
}