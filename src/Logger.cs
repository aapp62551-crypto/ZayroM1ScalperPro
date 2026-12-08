using cAlgo.API;

namespace cAlgo.Robots
{
    public class Log
    {
        private readonly Robot _r; private readonly bool _verbose;
        public Log(Robot r, bool verbose) { _r = r; _verbose = verbose; }
        public void Info(string m) { _r.Print("[ZAYRO] " + m); }
        public void Debug(string m) { if (_verbose) _r.Print("[ZAYRO:dbg] " + m); }
        public void Error(string m) { _r.Print("[ZAYRO:ERR] " + m); }
    }
}
