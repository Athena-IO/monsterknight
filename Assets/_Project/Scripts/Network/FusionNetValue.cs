using System;
using System.Collections.Generic;
using Fusion;

namespace MonsterKnight.Network
{
    /// <summary>
    /// Lightweight NGO-compatible observable wrapper around Fusion 2 [Networked] properties,
    /// preserving `.Value` reads and `OnValueChanged(previous, next)` listeners across UI and Match scripts.
    /// </summary>
    public sealed class FusionNetValue<T>
    {
        private readonly Func<T> _getter;
        private T _lastObserved;
        private bool _hasObserved;

        public event Action<T, T> OnValueChanged;

        public FusionNetValue(Func<T> getter, T initialValue = default)
        {
            _getter = getter;
            _lastObserved = initialValue;
            _hasObserved = true;
        }

        public T Value => _getter != null ? _getter() : default;

        internal void NotifyIfChanged()
        {
            T current = Value;
            if (_hasObserved && EqualityComparer<T>.Default.Equals(_lastObserved, current))
            {
                return;
            }

            T previous = _lastObserved;
            _lastObserved = current;
            _hasObserved = true;
            OnValueChanged?.Invoke(previous, current);
        }

        internal void NotifyExplicit(T previous, T next)
        {
            _lastObserved = next;
            _hasObserved = true;
            OnValueChanged?.Invoke(previous, next);
        }

        internal void SyncBaseline()
        {
            _lastObserved = Value;
            _hasObserved = true;
        }
    }
}
