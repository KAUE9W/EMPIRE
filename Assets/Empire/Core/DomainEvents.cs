using System;
using System.Collections.Generic;

namespace Empire.Core
{
    public interface IDomainEvent
    {
        DateTimeOffset OccurredAt { get; }
    }

    public sealed class DomainEventBus
    {
        private readonly Dictionary<Type, List<Delegate>> _handlers = new Dictionary<Type, List<Delegate>>();

        public void Subscribe<T>(Action<T> handler) where T : IDomainEvent
        {
            Type type = typeof(T);
            if (!_handlers.TryGetValue(type, out List<Delegate> list))
            {
                list = new List<Delegate>(4);
                _handlers[type] = list;
            }
            if (!list.Contains(handler))
            {
                list.Add(handler);
            }
        }

        public void Unsubscribe<T>(Action<T> handler) where T : IDomainEvent
        {
            Type type = typeof(T);
            if (_handlers.TryGetValue(type, out List<Delegate> list))
            {
                list.Remove(handler);
            }
        }

        public void Publish<T>(T evt) where T : IDomainEvent
        {
            Type type = typeof(T);
            if (!_handlers.TryGetValue(type, out List<Delegate> list))
            {
                return;
            }

            // Copy to avoid mutation during iteration.
            Delegate[] snapshot = list.ToArray();
            for (int i = 0; i < snapshot.Length; i++)
            {
                if (snapshot[i] is Action<T> typed)
                {
                    typed.Invoke(evt);
                }
            }
        }

        public void Clear() => _handlers.Clear();
    }

    public sealed class MoneyTransactionEvent : IDomainEvent
    {
        public DateTimeOffset OccurredAt { get; set; }
        public CompanyId CompanyId { get; set; }
        public string Description { get; set; }
        public Money Amount { get; set; }
        public string Category { get; set; }
    }

    public sealed class ProjectCompletedEvent : IDomainEvent
    {
        public DateTimeOffset OccurredAt { get; set; }
        public CompanyId CompanyId { get; set; }
        public ProjectId ProjectId { get; set; }
        public string ProjectName { get; set; }
        public bool Success { get; set; }
    }

    public sealed class CompanyBankruptEvent : IDomainEvent
    {
        public DateTimeOffset OccurredAt { get; set; }
        public CompanyId CompanyId { get; set; }
        public string CompanyName { get; set; }
        public string Reason { get; set; }
    }

    public sealed class NewsPublishedEvent : IDomainEvent
    {
        public DateTimeOffset OccurredAt { get; set; }
        public string Headline { get; set; }
        public string Body { get; set; }
        public string Category { get; set; }
    }

    public sealed class ProductLaunchedEvent : IDomainEvent
    {
        public DateTimeOffset OccurredAt { get; set; }
        public CompanyId CompanyId { get; set; }
        public ProductId ProductId { get; set; }
        public string ProductName { get; set; }
        public string SectorId { get; set; }
    }
}
