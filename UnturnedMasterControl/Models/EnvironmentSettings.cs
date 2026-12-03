using System;

namespace UnturnedMasterControl.Models
{
    public class EnvironmentSettings
    {
        public string _Description { get; set; } = "Environment, weather, and world parameters.";

        /// <summary>Multiplier for day cycle speed.</summary>
        public float DayCycleSpeed { get; set; } = 1.0f;

        /// <summary>Multiplier for night cycle speed.</summary>
        public float NightCycleSpeed { get; set; } = 1.0f;

        /// <summary>Duration of the day/night cycle in seconds.</summary>
        public float DayNightCycle { get; set; } = 1.0f;

        /// <summary>Frequency of weather events.</summary>
        public float WeatherFrequency { get; set; } = 1.0f;

        /// <summary>Intensity or duration of weather events.</summary>
        public float WeatherIntensity { get; set; } = 1.0f;

        /// <summary>Multiplier for radiation levels.</summary>
        public float RadiationMultiplier { get; set; } = 1.0f;

        /// <summary>Multiplier for visibility range.</summary>
        public float VisibilityMultiplier { get; set; } = 1.0f;
    }
}
