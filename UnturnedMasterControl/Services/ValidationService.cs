using System;

namespace UnturnedMasterControl.Services
{
    public interface IValidationService
    {
        bool Validate(string category, string parameter, float value, out string message);
        bool Validate(string category, string parameter, int value, out string message);
    }

    public class ValidationService : IValidationService
    {
        public bool Validate(string category, string parameter, float value, out string message)
        {
            message = string.Empty;

            switch (category.ToLower())
            {
                case "zombie":
                    return ValidateZombie(parameter, value, out message);
                case "player":
                    return ValidatePlayer(parameter, value, out message);
                case "vehicle":
                    return ValidateVehicle(parameter, value, out message);
                case "item":
                    return ValidateItem(parameter, value, out message);
                case "building":
                    return ValidateBuilding(parameter, value, out message);
                case "animal":
                    return ValidateAnimal(parameter, value, out message);
                case "resource":
                    return ValidateResource(parameter, value, out message);
                case "environment":
                    return ValidateEnvironment(parameter, value, out message);
            }

            return true;
        }

        public bool Validate(string category, string parameter, int value, out string message)
        {
            return Validate(category, parameter, (float)value, out message);
        }

        private bool ValidateZombie(string parameter, float value, out string message)
        {
            message = string.Empty;
            switch (parameter.ToLower())
            {
                case "health":
                case "damage":
                case "speed":
                    if (value < 0.1f || value > 100f)
                    {
                        message = "Value must be between 0.1 and 100.0";
                        return false;
                    }
                    break;
                case "respawn_day":
                case "respawn_night":
                    if (value < 1f || value > 3600f)
                    {
                        message = "Respawn time must be between 1 and 3600 seconds";
                        return false;
                    }
                    break;
            }
            return true;
        }

        private bool ValidatePlayer(string parameter, float value, out string message)
        {
            message = string.Empty;
            switch (parameter.ToLower())
            {
                case "health":
                case "food":
                case "water":
                case "stamina":
                    if (value < 1f || value > 1000f)
                    {
                        message = "Value must be between 1 and 1000";
                        return false;
                    }
                    break;
                case "xp":
                    if (value < 0f || value > 100f)
                    {
                        message = "Multiplier must be between 0 and 100";
                        return false;
                    }
                    break;
            }
            return true;
        }

        private bool ValidateVehicle(string parameter, float value, out string message)
        {
            message = string.Empty;
            switch (parameter.ToLower())
            {
                case "fuel":
                case "speed":
                case "health":
                    if (value < 0.1f || value > 50f)
                    {
                        message = "Multiplier must be between 0.1 and 50.0";
                        return false;
                    }
                    break;
            }
            return true;
        }

        private bool ValidateItem(string parameter, float value, out string message)
        {
            message = string.Empty;
            switch (parameter.ToLower())
            {
                case "damage":
                case "range":
                case "durability":
                    if (value < 0.1f || value > 100f)
                    {
                        message = "Multiplier must be between 0.1 and 100.0";
                        return false;
                    }
                    break;
            }
            return true;
        }

        private bool ValidateBuilding(string parameter, float value, out string message)
        {
            message = string.Empty;
            switch (parameter.ToLower())
            {
                case "structure_health":
                case "barricade_health":
                    if (value < 0.1f || value > 100f)
                    {
                        message = "Multiplier must be between 0.1 and 100.0";
                        return false;
                    }
                    break;
            }
            return true;
        }

        private bool ValidateAnimal(string parameter, float value, out string message)
        {
            message = string.Empty;
            switch (parameter.ToLower())
            {
                case "health":
                case "damage":
                case "speed":
                    if (value < 0.1f || value > 100f)
                    {
                        message = "Multiplier must be between 0.1 and 100.0";
                        return false;
                    }
                    break;
            }
            return true;
        }

        private bool ValidateResource(string parameter, float value, out string message)
        {
            message = string.Empty;
            switch (parameter.ToLower())
            {
                case "drop_multiplier":
                case "harvest_speed":
                    if (value < 0.1f || value > 100f)
                    {
                        message = "Multiplier must be between 0.1 and 100.0";
                        return false;
                    }
                    break;
            }
            return true;
        }

        private bool ValidateEnvironment(string parameter, float value, out string message)
        {
            message = string.Empty;
            switch (parameter.ToLower())
            {
                case "day_length":
                case "night_length":
                    if (value < 10f || value > 7200f)
                    {
                        message = "Length must be between 10 and 7200 seconds";
                        return false;
                    }
                    break;
            }
            return true;
        }
    }
}
