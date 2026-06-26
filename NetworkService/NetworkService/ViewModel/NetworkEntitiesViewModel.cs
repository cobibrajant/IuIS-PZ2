using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Windows.Data;
using NetworkService.Helpers;
using NetworkService.Model;

namespace NetworkService.ViewModel
{
    public class NetworkEntitiesViewModel : BindableBase
    {
        private readonly IDialogService _dialogService;
        private readonly IUndoManager _undoManager;

        public ObservableCollection<Entity> Entities { get; }

        public ICollectionView EntitiesView { get; }

        public List<EntityType> AvailableTypes => EntityTypeProvider.Types;

        public MyICommand AddEntityCommand { get; }
        public MyICommand<Entity> DeleteEntityCommand { get; }
        public MyICommand ResetFilterCommand { get; }

        public NetworkEntitiesViewModel(ObservableCollection<Entity> entities, IDialogService dialogService,
            IUndoManager undoManager)
        {
            Entities = entities;
            _dialogService = dialogService;
            _undoManager = undoManager;

            EntitiesView = CollectionViewSource.GetDefaultView(Entities);
            EntitiesView.Filter = FilterEntities;

            AddEntityCommand = new MyICommand(OnAddEntity);
            DeleteEntityCommand = new MyICommand<Entity>(OnDeleteEntity);
            ResetFilterCommand = new MyICommand(OnResetFilter);
        }

        #region Filter (P2)

        private EntityType _selectedFilterType;
        private bool _filterIdLess;
        private bool _filterIdGreater;
        private bool _filterIdEqual;
        private string _filterIdValue = string.Empty;

        public EntityType SelectedFilterType
        {
            get => _selectedFilterType;
            set
            {
                if (SetProperty(ref _selectedFilterType, value))
                {
                    EntitiesView.Refresh();
                }
            }
        }

        public bool FilterIdLess
        {
            get => _filterIdLess;
            set
            {
                if (SetProperty(ref _filterIdLess, value))
                {
                    EntitiesView.Refresh();
                }
            }
        }

        public bool FilterIdGreater
        {
            get => _filterIdGreater;
            set
            {
                if (SetProperty(ref _filterIdGreater, value))
                {
                    EntitiesView.Refresh();
                }
            }
        }

        public bool FilterIdEqual
        {
            get => _filterIdEqual;
            set
            {
                if (SetProperty(ref _filterIdEqual, value))
                {
                    EntitiesView.Refresh();
                }
            }
        }

        public string FilterIdValue
        {
            get => _filterIdValue;
            set
            {
                if (SetProperty(ref _filterIdValue, value))
                {
                    EntitiesView.Refresh();
                }
            }
        }

        private bool FilterEntities(object item)
        {
            if (!(item is Entity entity))
            {
                return false;
            }

            if (SelectedFilterType != null && entity.Type != SelectedFilterType)
            {
                return false;
            }

            bool operatorChosen = FilterIdLess || FilterIdGreater || FilterIdEqual;
            if (operatorChosen && int.TryParse(FilterIdValue, out int threshold))
            {
                if (FilterIdLess && !(entity.Id < threshold))
                {
                    return false;
                }
                if (FilterIdGreater && !(entity.Id > threshold))
                {
                    return false;
                }
                if (FilterIdEqual && !(entity.Id == threshold))
                {
                    return false;
                }
            }

            return true;
        }

        private void OnResetFilter()
        {
            // Postavljamo polja direktno (bez Refresh-a iz svakog setter-a) i osvezavamo jednom.
            _selectedFilterType = null;
            _filterIdLess = false;
            _filterIdGreater = false;
            _filterIdEqual = false;
            _filterIdValue = string.Empty;

            OnPropertyChanged(nameof(SelectedFilterType));
            OnPropertyChanged(nameof(FilterIdLess));
            OnPropertyChanged(nameof(FilterIdGreater));
            OnPropertyChanged(nameof(FilterIdEqual));
            OnPropertyChanged(nameof(FilterIdValue));

            EntitiesView.Refresh();
        }

        #endregion

        #region Polja forme za dodavanje

        private string _newEntityId = string.Empty;
        private string _newEntityName = string.Empty;
        private EntityType _selectedNewType;

        public string NewEntityId
        {
            get => _newEntityId;
            set
            {
                if (SetProperty(ref _newEntityId, value))
                {
                    ValidateId();
                }
            }
        }

        public string NewEntityName
        {
            get => _newEntityName;
            set
            {
                if (SetProperty(ref _newEntityName, value))
                {
                    ValidateName();
                }
            }
        }

        public EntityType SelectedNewType
        {
            get => _selectedNewType;
            set
            {
                if (SetProperty(ref _selectedNewType, value))
                {
                    ValidateType();
                }
            }
        }

        #endregion

        #region Validacione poruke (prikazuju se ispod konkretnog polja)

        private string _newEntityIdError;
        private string _newEntityNameError;
        private string _newTypeError;

        public string NewEntityIdError
        {
            get => _newEntityIdError;
            set => SetProperty(ref _newEntityIdError, value);
        }

        public string NewEntityNameError
        {
            get => _newEntityNameError;
            set => SetProperty(ref _newEntityNameError, value);
        }

        public string NewTypeError
        {
            get => _newTypeError;
            set => SetProperty(ref _newTypeError, value);
        }

        private bool ValidateId()
        {
            if (string.IsNullOrWhiteSpace(NewEntityId))
            {
                NewEntityIdError = "ID is required.";
                return false;
            }

            if (!int.TryParse(NewEntityId, out int id))
            {
                NewEntityIdError = "ID must be a whole number.";
                return false;
            }

            if (id <= 0)
            {
                NewEntityIdError = "ID must be a positive number.";
                return false;
            }

            if (Entities.Any(e => e.Id == id))
            {
                NewEntityIdError = "An entity with this ID already exists.";
                return false;
            }

            NewEntityIdError = string.Empty;
            return true;
        }

        private bool ValidateName()
        {
            if (string.IsNullOrWhiteSpace(NewEntityName))
            {
                NewEntityNameError = "Name is required.";
                return false;
            }

            NewEntityNameError = string.Empty;
            return true;
        }

        private bool ValidateType()
        {
            if (SelectedNewType == null)
            {
                NewTypeError = "Select an entity type.";
                return false;
            }

            NewTypeError = string.Empty;
            return true;
        }

        #endregion

        #region Akcije

        private void OnAddEntity()
        {
            // Validiramo sva polja (& bez kratkog spoja, da se prikazu sve greske odjednom).
            bool isValid = ValidateId() & ValidateName() & ValidateType();
            if (!isValid)
            {
                return;
            }

            int id = int.Parse(NewEntityId);
            var entity = new Entity
            {
                Id = id,
                Name = NewEntityName.Trim(),
                Type = SelectedNewType,
                Value = 0 // Pocetna vrednost dok ne stigne prvo merenje od simulatora.
            };

            Entities.Add(entity);
            _dialogService.ShowToast("Entity Added", $"Entity \"{entity.Name}\" (ID {entity.Id}) added.", ToastType.Success);
            _undoManager.Record(new RelayUndoableAction(() => Entities.Remove(entity)));

            ResetForm();
        }

        private void OnDeleteEntity(Entity entity)
        {
            if (entity == null)
            {
                return;
            }

            _dialogService.RequestConfirmation(
                $"Are you sure you want to delete entity \"{entity.Name}\" (ID {entity.Id})?",
                () =>
                {
                    // Pamtimo poziciju da bismo pri Undo-u vratili entitet na isto mesto.
                    int index = Entities.IndexOf(entity);
                    Entities.Remove(entity);
                    _dialogService.ShowToast("Entity Deleted", $"Entity \"{entity.Name}\" (ID {entity.Id}) deleted.", ToastType.Warning);
                    _undoManager.Record(new RelayUndoableAction(() => Entities.Insert(index, entity)));
                });
        }

        private void ResetForm()
        {
            NewEntityId = string.Empty;
            NewEntityName = string.Empty;
            SelectedNewType = null;

            // Posle reseta polja su prazna pa brisemo i eventualne poruke o gresci.
            NewEntityIdError = string.Empty;
            NewEntityNameError = string.Empty;
            NewTypeError = string.Empty;
        }

        #endregion
    }
}
