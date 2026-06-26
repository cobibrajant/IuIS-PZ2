namespace NetworkService.Model
{
    public class EntityType
    {
        public string Name { get; set; }

        public string ImagePath { get; set; }

        public EntityType(string name, string imagePath)
        {
            Name = name;
            ImagePath = imagePath;
        }

        public override string ToString()
        {
            return Name;
        }
    }
}
