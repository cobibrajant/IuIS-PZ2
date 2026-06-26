using System.Collections.Generic;

namespace NetworkService.Model
{
    public static class EntityTypeProvider
    {
        public static List<EntityType> Types { get; } = new List<EntityType>
        {
            new EntityType("Cable Sensor", "/Img/cable_sensor.jpg"),
            new EntityType("Digital Manometer", "/Img/digital_manometer.png")
        };
    }
}
