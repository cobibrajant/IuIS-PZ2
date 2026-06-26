using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Linq;
using NetworkService.Helpers;
using NetworkService.Model;

namespace NetworkService.ViewModel
{
    public class NetworkDisplayViewModel : BindableBase
    {
        public const int SlotCount = 12;

        private readonly ObservableCollection<Entity> _entities;
        private readonly IUndoManager _undoManager;

        public Entity[] Slots { get; } = new Entity[SlotCount];

        public ObservableCollection<TypeGroup> TreeGroups { get; } = new ObservableCollection<TypeGroup>();

        public ObservableCollection<Connection> Connections { get; } = new ObservableCollection<Connection>();

        public event Action StateChanged;

        public NetworkDisplayViewModel(ObservableCollection<Entity> entities, IUndoManager undoManager)
        {
            _entities = entities;
            _undoManager = undoManager;

            foreach (EntityType type in EntityTypeProvider.Types)
            {
                TreeGroups.Add(new TypeGroup(type.Name));
            }

            foreach (Entity entity in _entities)
            {
                AddToTree(entity);
            }

            _entities.CollectionChanged += OnEntitiesCollectionChanged;
        }

        #region Pomocne metode nad stanjem

        public int IndexOf(Entity entity)
        {
            return Array.IndexOf(Slots, entity);
        }

        private TypeGroup GroupFor(Entity entity)
        {
            return TreeGroups.FirstOrDefault(g => g.Name == entity.Type.Name);
        }

        private void AddToTree(Entity entity)
        {
            TypeGroup group = GroupFor(entity);
            if (group != null && !group.Members.Contains(entity))
            {
                group.Members.Add(entity);
            }
        }

        private void RemoveFromTree(Entity entity)
        {
            TypeGroup group = GroupFor(entity);
            group?.Members.Remove(entity);
        }

        private void RemoveConnectionsFor(Entity entity)
        {
            for (int i = Connections.Count - 1; i >= 0; i--)
            {
                if (Connections[i].Involves(entity))
                {
                    Connections.RemoveAt(i);
                }
            }
        }

        #endregion

        #region Akcije sa mreze (poziva ih View; svaka belezi nacin za Undo)

        public void PlaceOrMove(Entity entity, int targetIndex)
        {
            if (entity == null || targetIndex < 0 || targetIndex >= SlotCount)
            {
                return;
            }

            int from = IndexOf(entity);
            if (from == targetIndex)
            {
                return;
            }

            DoPlaceOrMove(entity, targetIndex);

            // Undo: ako je dosao iz liste - vrati ga u listu; ako je premesten - vrati na staro polje.
            _undoManager.Record(new RelayUndoableAction(() =>
            {
                if (from < 0)
                {
                    DoReturnToTree(entity);
                }
                else
                {
                    DoPlaceOrMove(entity, from);
                }
            }));
        }

        public void ReturnToTree(Entity entity)
        {
            int from = IndexOf(entity);
            if (from < 0)
            {
                return; // entitet nije na mrezi (vec je u TreeView-u)
            }

            List<Connection> removed = DoReturnToTree(entity);

            // Undo: vrati entitet na isto polje i obnovi sve veze koje su tom prilikom uklonjene.
            _undoManager.Record(new RelayUndoableAction(() =>
            {
                DoPlaceOrMove(entity, from);
                foreach (Connection c in removed)
                {
                    DoAddConnection(c.First, c.Second);
                }
            }));
        }

        public bool AddConnection(Entity a, Entity b)
        {
            if (a == null || b == null || a == b)
            {
                return false;
            }

            if (Connections.Any(c => c.Matches(a, b)))
            {
                return false;
            }

            DoAddConnection(a, b);
            _undoManager.Record(new RelayUndoableAction(() => DoRemoveConnection(a, b)));
            return true;
        }

        public bool AreConnected(Entity a, Entity b)
        {
            return a != null && b != null && Connections.Any(c => c.Matches(a, b));
        }

        public bool RemoveConnection(Entity a, Entity b)
        {
            if (a == null || b == null || !Connections.Any(c => c.Matches(a, b)))
            {
                return false;
            }

            DoRemoveConnection(a, b);
            _undoManager.Record(new RelayUndoableAction(() => DoAddConnection(a, b)));
            return true;
        }

        #endregion

        #region Mutacije bez belezenja (koriste ih i javne akcije i Undo)

        private void DoPlaceOrMove(Entity entity, int targetIndex)
        {
            int current = IndexOf(entity);
            if (current >= 0)
            {
                Slots[current] = null;
            }
            else
            {
                RemoveFromTree(entity);
            }

            Slots[targetIndex] = entity;
            StateChanged?.Invoke();
        }

        private List<Connection> DoReturnToTree(Entity entity)
        {
            int current = IndexOf(entity);
            if (current < 0)
            {
                return new List<Connection>();
            }

            List<Connection> removed = Connections.Where(c => c.Involves(entity)).ToList();

            Slots[current] = null;
            RemoveConnectionsFor(entity);
            AddToTree(entity);
            StateChanged?.Invoke();

            return removed;
        }

        private void DoAddConnection(Entity a, Entity b)
        {
            if (a == null || b == null || a == b || Connections.Any(c => c.Matches(a, b)))
            {
                return;
            }

            Connections.Add(new Connection(a, b));
            StateChanged?.Invoke();
        }

        private void DoRemoveConnection(Entity a, Entity b)
        {
            Connection match = Connections.FirstOrDefault(c => c.Matches(a, b));
            if (match != null)
            {
                Connections.Remove(match);
                StateChanged?.Invoke();
            }
        }

        #endregion

        private void OnEntitiesCollectionChanged(object sender, NotifyCollectionChangedEventArgs e)
        {
            if (e.NewItems != null)
            {
                foreach (Entity entity in e.NewItems)
                {
                    AddToTree(entity);
                }
            }

            if (e.OldItems != null)
            {
                foreach (Entity entity in e.OldItems)
                {
                    int current = IndexOf(entity);
                    if (current >= 0)
                    {
                        Slots[current] = null;
                    }
                    else
                    {
                        RemoveFromTree(entity);
                    }

                    RemoveConnectionsFor(entity);
                }
            }

            StateChanged?.Invoke();
        }
    }
}
