using System;
using System.Collections.Generic;
using OpenMod.API.Ioc;

namespace UnturnedMasterControl.Services
{
    [Service]
    public interface IUndoService
    {
        void RegisterAction(string adminId, Action undoAction);
        void UndoLastAction(string adminId);
    }

    public class UndoService : IUndoService
    {
        private readonly Dictionary<string, Stack<Action>> _actions = new();

        public void RegisterAction(string adminId, Action undoAction)
        {
            if (!_actions.ContainsKey(adminId))
            {
                _actions[adminId] = new Stack<Action>();
            }
            _actions[adminId].Push(undoAction);
        }

        public void UndoLastAction(string adminId)
        {
            if (_actions.TryGetValue(adminId, out var stack) && stack.Count > 0)
            {
                var action = stack.Pop();
                action.Invoke();
            }
        }
    }
}
