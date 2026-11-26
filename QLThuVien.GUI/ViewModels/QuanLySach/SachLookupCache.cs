using System;
using System.Collections.Generic;
using System.Data;
using System.Diagnostics;
using System.Threading.Tasks;
using QLThuVien.ET.DungChung;

namespace QLThuVien.GUI.ViewModels.QuanLySach
{
    internal static class SachLookupCache
    {
        private static readonly object Sync = new object();
        private static readonly Dictionary<string, List<LookupItem>> Cache = new Dictionary<string, List<LookupItem>>(StringComparer.OrdinalIgnoreCase);

        public static List<LookupItem> Get(string key, Func<List<LookupItem>> loader)
        {
            lock (Sync)
            {
                List<LookupItem> cached;
                if (Cache.TryGetValue(key, out cached)) return Clone(cached);
            }

            var sw = Stopwatch.StartNew();
            var loaded = loader() ?? new List<LookupItem>();
            sw.Stop();
            Trace.WriteLine("[Perf] Lookup " + key + ": " + sw.ElapsedMilliseconds + " ms (DB)");
            lock (Sync) Cache[key] = Clone(loaded);
            return Clone(loaded);
        }

        public static void Invalidate(params string[] keys)
        {
            lock (Sync)
            {
                if (keys == null) { Cache.Clear(); return; }
                foreach (var key in keys) if (!string.IsNullOrWhiteSpace(key)) Cache.Remove(key);
            }
        }

        public static void Clear() { lock (Sync) Cache.Clear(); }

        private static List<LookupItem> Clone(IEnumerable<LookupItem> source)
        {
            var result = new List<LookupItem>();
            if (source == null) return result;
            foreach (var item in source) if (item != null) result.Add(new LookupItem { Id = item.Id, Text = item.Text });
            return result;
        }
    }
}
