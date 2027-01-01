using System;
using System.Collections.Generic;
using Empire.Core;
using Empire.Persistence;

namespace Empire.Economy
{
    /// <summary>
    /// Feed de notícias/eventos da simulação (MVP).
    /// </summary>
    public sealed class NewsFeed
    {
        public readonly List<NewsRecord> Items = new List<NewsRecord>();
        public int MaxItems { get; set; } = 100;

        public void Add(DateTime date, string category, string headline, string body, string sourceCompanyId = "")
        {
            Items.Add(new NewsRecord
            {
                Date = date,
                Category = category ?? "geral",
                Headline = headline ?? "",
                Body = body ?? "",
                SourceCompanyId = sourceCompanyId ?? ""
            });
            if (Items.Count > MaxItems)
            {
                int remove = Items.Count - MaxItems;
                Items.RemoveRange(0, remove);
            }
        }

        public IReadOnlyList<NewsRecord> Latest(int count)
        {
            if (count <= 0 || Items.Count == 0) return Array.Empty<NewsRecord>();
            int take = Math.Min(count, Items.Count);
            var list = new List<NewsRecord>(take);
            for (int i = Items.Count - take; i < Items.Count; i++) list.Add(Items[i]);
            return list;
        }

        public void Clear() => Items.Clear();
    }
}
