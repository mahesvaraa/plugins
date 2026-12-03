#nullable enable
using System.Collections.Generic;

namespace UEssentialsOpenMod.Configuration
{
    public class TextCommandsConfiguration
    {
        public bool Enabled { get; set; } = false;
        public List<TextCommandData> Commands { get; set; } = new List<TextCommandData>();

        public TextCommandsConfiguration()
        {
            // Default values, similar to LoadDefaults in RocketMod
            Commands.Add(new TextCommandData
            {
                Name = "rules",
                Text = new string[] {
                    "Be Respectful.",
                    "Don't use cheats.",
                    "Have fun :D"
                }
            });
            Commands.Add(new TextCommandData
            {
                Name = "website",
                Text = new string[] {
                    "Our website: github.com/uEssentials"
                }
            });
        }
    }

    public class TextCommandData
    {
        public string Name { get; set; } = string.Empty;
        public string[] Text { get; set; } = System.Array.Empty<string>();
    }
}
