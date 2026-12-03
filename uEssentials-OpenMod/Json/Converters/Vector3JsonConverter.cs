#nullable enable
using Newtonsoft.Json;
using System;
using System.Numerics;

namespace UEssentialsOpenMod.Json.Converters
{
    public class Vector3JsonConverter : JsonConverter
    {
        private readonly string[] _propNames = { "X", "Y", "Z" };

        public override void WriteJson(JsonWriter writer, object? value, JsonSerializer serializer)
        {
            if (value == null)
            {
                writer.WriteNull();
                return;
            }

            var vec = (Vector3)value;

            writer.WriteStartObject();
            writer.WritePropertyName("X");
            writer.WriteValue(vec.X);
            writer.WritePropertyName("Y");
            writer.WriteValue(vec.Y);
            writer.WritePropertyName("Z");
            writer.WriteValue(vec.Z);
            writer.WriteEndObject();
        }

        public override object? ReadJson(JsonReader reader, Type objectType, object? existingValue, JsonSerializer serializer)
        {
            if (reader.TokenType == JsonToken.Null)
            {
                return null;
            }

            var ret = new Vector3();
            // Note: Simple parsing, might need better logic for robust JSON
            while (reader.Read() && reader.TokenType != JsonToken.EndObject)
            {
                if (reader.TokenType == JsonToken.PropertyName)
                {
                    string propName = reader.Value?.ToString() ?? "";
                    reader.Read();
                    float val = Convert.ToSingle(reader.Value);
                    
                    if (propName.Equals("X", StringComparison.OrdinalIgnoreCase)) ret.X = val;
                    else if (propName.Equals("Y", StringComparison.OrdinalIgnoreCase)) ret.Y = val;
                    else if (propName.Equals("Z", StringComparison.OrdinalIgnoreCase)) ret.Z = val;
                }
            }
            return ret;
        }

        private Vector3 SetVector3Component(Vector3 vector, int index, float value)
        {
            switch (index)
            {
                case 0: return new Vector3(value, vector.Y, vector.Z);
                case 1: return new Vector3(vector.X, value, vector.Z);
                case 2: return new Vector3(vector.X, vector.Y, value);
                default: throw new IndexOutOfRangeException();
            }
        }

        public override bool CanConvert(Type objectType)
        {
            return objectType == typeof(Vector3);
        }
    }
}
