using System;
using System.Linq;
using cAlgo.API;

namespace cAlgo.Robots
{
    /// <summary>Garde-fous : emergency stop, perte journalière, drawdown, pertes consécutives, mode live.</summary>
    public class SafetyManager
    {
        private readonly Robot _r; private readonly Settings _s; private readonly Log _log; private readonly RiskManager _risk;
        private DateTime _pausedDay = DateTime.MinValue;
        public bool Halted { get; private set; }

        public SafetyManager(Robot r, Settings s, Log log, RiskManager risk) { _r = r; _s = s; _log = log; _risk = risk; }

        public bool Startup()
        {
            if (_s.EmergencyStop) { if (!_s.DryRun && (!_r.Account.IsLive || _s.AllowLive)) Flatten("Emergency Stop actif"); Halt("EmergencyStop=true"); return false; }
            if (_r.Account.IsLive && !_s.AllowLive && !_s.DryRun)
            { Halt("Compte réel détecté et AllowLiveTrading=false (DryRun=false). Passez DryRun=true ou autorisez explicitement."); return false; }
            if (_s.DryRun) return true;
            // Positions orphelines (redémarrage cloud) : sans SL => fermeture
            foreach (var p in _r.Positions.Where(x => x.Label == _s.Label).ToList())
                if (!p.StopLoss.HasValue) { _log.Error("Position orpheline sans SL fermée : " + p.SymbolName); _r.ClosePosition(p); }
            return true;
        }

        public void Tick()
        {
            if (Halted) return;
            _risk.UpdatePeak();
            if (_s.EmergencyStop) { Flatten("Emergency Stop"); Halt("EmergencyStop"); return; }
            if (_risk.DrawdownRemaining() <= 0) { Flatten("Drawdown global atteint"); Halt("Drawdown max atteint"); return; }
            DateTime today = _r.Server.Time.Date;
            if (_pausedDay != today && _risk.DailyLossRemaining() <= 0)
            { Flatten("Perte journalière max atteinte"); _pausedDay = today; _log.Info("Trading suspendu jusqu'à demain (perte journalière)."); }
            if (_pausedDay != today && _risk.ConsecLossesToday() >= _s.MaxConsecLosses)
            { _pausedDay = today; _log.Info("Trading suspendu jusqu'à demain (" + _s.MaxConsecLosses + " pertes consécutives)."); }
        }

        public bool CanTrade() { return !Halted && _pausedDay != _r.Server.Time.Date; }

        private void Flatten(string why)
        {
            _log.Error("FLATTEN : " + why);
            if (_s.DryRun || (_r.Account.IsLive && !_s.AllowLive)) return;
            foreach (var p in _r.Positions.Where(x => x.Label == _s.Label).ToList()) _r.ClosePosition(p);
        }
        private void Halt(string why) { Halted = true; _log.Error("ARRÊT DU ROBOT : " + why); _r.Stop(); }
    }
}
