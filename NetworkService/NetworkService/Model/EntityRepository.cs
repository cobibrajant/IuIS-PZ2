using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;

namespace NetworkService.Model
{
    public static class EntityRepository
    {
        private const char Separator = ';';

        public static List<Entity> Load(string filePath)
        {
            var result = new List<Entity>();

            if (!File.Exists(filePath))
            {
                return result;
            }

            foreach (string line in File.ReadAllLines(filePath))
            {
                if (string.IsNullOrWhiteSpace(line))
                {
                    continue;
                }

                string[] parts = line.Split(Separator);
                if (parts.Length != 4)
                {
                    continue;
                }

                if (!int.TryParse(parts[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out int id))
                {
                    continue;
                }

                string name = parts[1];

                EntityType type = EntityTypeProvider.Types.FirstOrDefault(t => t.Name == parts[2]);
                if (type == null)
                {
                    continue;
                }

                if (!double.TryParse(parts[3], NumberStyles.Float, CultureInfo.InvariantCulture, out double value))
                {
                    continue;
                }

                result.Add(new Entity { Id = id, Name = name, Type = type, Value = value });
            }

            return result;
        }

        public static void Save(string filePath, IEnumerable<Entity> entities)
        {
            var lines = entities.Select(e => string.Join(
                Separator.ToString(),
                e.Id.ToString(CultureInfo.InvariantCulture),
                e.Name,
                e.Type.Name,
                e.Value.ToString(CultureInfo.InvariantCulture)));

            File.WriteAllLines(filePath, lines);
        }
    }
}
