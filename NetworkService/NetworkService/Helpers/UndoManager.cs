using System;
using System.Collections.Generic;

namespace NetworkService.Helpers
{
    public interface IUndoableAction
    {
        void Undo();
    }

    public interface IUndoManager
    {
        void Record(IUndoableAction action);
    }

    public class RelayUndoableAction : IUndoableAction
    {
        private readonly Action _undo;

        public RelayUndoableAction(Action undo)
        {
            _undo = undo ?? throw new ArgumentNullException(nameof(undo));
        }

        public void Undo()
        {
            _undo();
        }
    }

    public class UndoHistory : IUndoManager
    {
        private readonly Stack<IUndoableAction> _actions = new Stack<IUndoableAction>();

        public event Action Changed;

        public bool CanUndo => _actions.Count > 0;

        public void Record(IUndoableAction action)
        {
            if (action == null)
            {
                return;
            }

            _actions.Push(action);
            Changed?.Invoke();
        }

        public void Undo()
        {
            if (_actions.Count == 0)
            {
                return;
            }

            IUndoableAction action = _actions.Pop();
            action.Undo();
            Changed?.Invoke();
        }
    }
}
