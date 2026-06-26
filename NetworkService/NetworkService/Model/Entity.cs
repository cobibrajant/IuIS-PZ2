using NetworkService.Helpers;

namespace NetworkService.Model
{
    public class Entity : BindableBase
    {
        public const double MinValidValue = 5.0;

        public const double MaxValidValue = 16.0;

        private int _id;
        private string _name;
        private EntityType _type;
        private double _value;

        public int Id
        {
            get => _id;
            set => SetProperty(ref _id, value);
        }

        public string Name
        {
            get => _name;
            set => SetProperty(ref _name, value);
        }

        public EntityType Type
        {
            get => _type;
            set => SetProperty(ref _type, value);
        }

        public double Value
        {
            get => _value;
            set
            {
                if (SetProperty(ref _value, value))
                {
                    // Promena vrednosti utice i na validnost, pa obavestavamo i to svojstvo.
                    OnPropertyChanged(nameof(IsValid));
                }
            }
        }

        public bool IsValid => _value >= MinValidValue && _value <= MaxValidValue;
    }
}
