namespace UnturnedReplay.Models
{
    /// <summary>
    /// Represents a discrete 20 Hz recording snapshot with actor samples.
    /// </summary>
    public sealed class ReplayTick
    {
        public float Timestamp { get; set; }
        public ActorFrameSample[] Samples { get; set; }

        public ReplayTick(float timestamp, ActorFrameSample[] samples)
        {
            Timestamp = timestamp;
            Samples = samples;
        }
    }
}
