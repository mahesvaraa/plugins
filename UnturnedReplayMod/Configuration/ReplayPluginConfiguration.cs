namespace UnturnedReplay.Configuration
{
    public class ReplayPluginConfiguration
    {
        public float RingBufferDurationSeconds { get; set; } = 20.0f;
        public float KillcamClipDurationSeconds { get; set; } = 8.0f;
        public float KillcamPostDeathSeconds { get; set; } = 3.5f;
        public float PlaybackEndHoldSeconds { get; set; } = 1.5f;
        public float KillcamMaxDistance { get; set; } = 150.0f;
        public bool AutoKillcamEnabled { get; set; } = true;
    }
}
