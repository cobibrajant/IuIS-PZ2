using System.Collections.ObjectModel;

namespace NetworkService.Model
{
    public class TypeGroup
    {
        public string Name { get; }

        public ObservableCollection<Entity> Members { get; }

        public TypeGroup(string name)
        {
            Name = name;
            Members = new ObservableCollection<Entity>();
        }
    }
}
