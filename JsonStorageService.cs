using System;
using System.IO;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace Lab5_Students
{
    public class JsonStorageService
    {
        private readonly JsonSerializerOptions _options = new JsonSerializerOptions
        {
            WriteIndented = true,
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        };

        public void Save(string filePath, StudentGroup group)
        {
            string json = JsonSerializer.Serialize(group, _options);
            File.WriteAllText(filePath, json);
        }

        public StudentGroup Load(string filePath)
        {
            if (!File.Exists(filePath))
                throw new FileNotFoundException($"Файл '{filePath}' не знайдено.");

            string json = File.ReadAllText(filePath);
            if (string.IsNullOrWhiteSpace(json))
                throw new InvalidDataException($"Файл '{filePath}' порожній.");

            StudentGroup? group = JsonSerializer.Deserialize<StudentGroup>(json, _options);
            if (group == null || group.Students == null)
                throw new InvalidDataException("Файл має некоректну структуру даних.");

            return group;
        }
    }
}
