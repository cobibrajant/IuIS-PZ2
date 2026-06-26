namespace NetworkService.Model
{
    public class Connection
    {
        public Entity First { get; }
        public Entity Second { get; }

        public Connection(Entity first, Entity second)
        {
            First = first;
            Second = second;
        }

        public bool Involves(Entity entity)
        {
            return First == entity || Second == entity;
        }

        public bool Matches(Entity a, Entity b)
        {
            return (First == a && Second == b) || (First == b && Second == a);
        }
    }
}
