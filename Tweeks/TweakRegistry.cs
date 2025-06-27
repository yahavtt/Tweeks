using System;
using System.Collections.Generic;

namespace Tweeks
{
    internal static class TweakRegistry
    {
        private static readonly HashSet<string> Applied = new HashSet<string>();
        private static readonly object LockObj = new object();

        public static bool Register(string key)
        {
            lock (LockObj)
            {
                if (Applied.Contains(key))
                    return false;
                Applied.Add(key);
                return true;
            }
        }
    }
}
