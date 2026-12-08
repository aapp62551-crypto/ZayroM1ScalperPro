using System;
using System.Collections.Generic;
using cAlgo.API;

namespace cAlgo.Robots
{
    public class Log
    {
        private readonly Robot _r; private readonly bool _verbose;
        public Log(Robot r, bool verbose) { _r = r; _verbose = verbose; }
        public void Info(string m) { _r.Print("[ZAYRO] " + m); }
        private readonly Dictionary<string, DateTime> _last = new Dictionary<string, DateTime>();
        public void Debug(string m) {
            if (!_verbose) return;
            var now = _r.Server.Time;
            if (_last.TryGetValue(m, out var last) && (now-last).TotalSeconds < 60) return;
            if (_last.Count >= 2048) _last.Clear();
            _last[m] = now;
            _r.Print("[ZAYRO:dbg] " + m);
        }
        public void Error(string m) { _r.Print("[ZAYRO:ERR] " + m); }
    }
}
