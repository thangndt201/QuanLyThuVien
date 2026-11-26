using System;
using System.Collections.Generic;

namespace QLThuVien.GUI.DungChung
{
    public static class ModuleCacheState
    {
        private static readonly HashSet<string> Dirty = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private static readonly object Sync = new object();

        public static void Invalidate(params string[] keys)
        {
            if (keys == null) return;
            lock (Sync)
                foreach (var key in keys)
                    if (!string.IsNullOrWhiteSpace(key)) Dirty.Add(key);
        }


        public static bool IsDirty(string key)
        {
            if (string.IsNullOrWhiteSpace(key)) return false;
            lock (Sync) return Dirty.Contains(key);
        }

        public static bool Consume(string key)
        {
            if (string.IsNullOrWhiteSpace(key)) return false;
            lock (Sync) return Dirty.Remove(key);
        }

        public static void Clear()
        {
            lock (Sync) Dirty.Clear();
        }
    }
}
