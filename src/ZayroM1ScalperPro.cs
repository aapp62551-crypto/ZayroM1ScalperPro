using System;
using System.Collections.Generic;
using System.Linq;
using cAlgo.API;

namespace cAlgo.Robots
{
    [Robot(TimeZone = TimeZones.UTC, AccessRights = AccessRights.None)]
    public class ZayroM1ScalperPro : Robot
    {
        // ---------------- Sécurité ----------------
        [Parameter("DryRun (signaux loggés, AUCUN ordre)", Group = "Sécurité", DefaultValue = true)]
        public bool DryRun { get; set; }
        [Parameter("AllowLiveTrading (compte réel)", Group = "Sécurité", DefaultValue = false)]
        public bool AllowLive { get; set; }
        [Parameter("Emergency Stop (ferme tout et arrête)", Group = "Sécurité", DefaultValue = false)]
        public bool EmergencyStop { get; set; }
        [Parameter("Logs détaillés", Group = "Sécurité", DefaultValue = false)]
        public bool Verbose { get; set; }
        [Parameter("Label des ordres", Group = "Sécurité", DefaultValue = "ZAYRO_V3")]
        public string Label { get; set; }

        // ---------------- Instruments ----------------
        [Parameter("Symboles (noms exacts du broker)", Group = "Instruments", DefaultValue = "EURUSD,GBPUSD,USDJPY,XAUUSD,BTCUSD,ETHUSD,US30,US500,NAS100")]
        public string Symbols_ { get; set; }
        [Parameter("Groupes corrélés (1 position max / groupe)", Group = "Instruments", DefaultValue = "EURUSD,GBPUSD;USDJPY;XAUUSD;BTCUSD,ETHUSD;US30,US500,NAS100")]
        public string CorrelationGroups { get; set; }
        [Parameter("Heure début UTC", Group = "Instruments", DefaultValue = 7, MinValue = 0, MaxValue = 24)]
        public int StartHourUtc { get; set; }
        [Parameter("Heure fin UTC", Group = "Instruments", DefaultValue = 20, MinValue = 0, MaxValue = 24)]
        public int EndHourUtc { get; set; }

        // ---------------- Risque ----------------
        [Parameter("Risque par trade (%)", Group = "Risque", DefaultValue = 0.25, MinValue = 0.01, MaxValue = 0.5, Step = 0.05)]
        public double RiskPct { get; set; }
        [Parameter("Risque total ouvert max (%)", Group = "Risque", DefaultValue = 1.0, MinValue = 0.1, MaxValue = 1.0, Step = 0.1)]
        public double MaxTotalRiskPct { get; set; }
        [Parameter("Perte journalière max (%)", Group = "Risque", DefaultValue = 2.0, MinValue = 0.1, MaxValue = 2.0, Step = 0.1)]
        public double MaxDailyLossPct { get; set; }
        [Parameter("Drawdown global max (%)", Group = "Risque", DefaultValue = 5.0, MinValue = 0.5, MaxValue = 5.0, Step = 0.5)]
        public double MaxDrawdownPct { get; set; }
        [Parameter("Equity de référence (0 = equity au démarrage)", Group = "Risque", DefaultValue = 0, MinValue = 0)]
        public double ReferenceEquity { get; set; }
        [Parameter("Positions simultanées max", Group = "Risque", DefaultValue = 2, MinValue = 1, MaxValue = 2)]
        public int MaxPositions { get; set; }
        [Parameter("Pertes consécutives avant arrêt du jour", Group = "Risque", DefaultValue = 3, MinValue = 1, MaxValue = 3)]
        public int MaxConsecLosses { get; set; }
        [Parameter("Marge libre >= x * marge requise", Group = "Risque", DefaultValue = 2.0, MinValue = 1.0)]
        public double MarginBuffer { get; set; }

        // ---------------- Signal ----------------
        [Parameter("Score minimum (/100)", Group = "Signal", DefaultValue = 60, MinValue = 0, MaxValue = 100)]
        public double MinScore { get; set; }
        [Parameter("ADX minimum (filtre range)", Group = "Signal", DefaultValue = 15, MinValue = 0)]
        public double MinAdx { get; set; }
        [Parameter("Poids tendance HTF (x3)", Group = "Signal", DefaultValue = 10)]
        public double WHtf { get; set; }
        [Parameter("Poids alignement EMA", Group = "Signal", DefaultValue = 15)]
        public double WStack { get; set; }
        [Parameter("Poids structure (HH/HL/BOS)", Group = "Signal", DefaultValue = 15)]
        public double WStruct { get; set; }
        [Parameter("Poids pullback", Group = "Signal", DefaultValue = 15)]
        public double WPull { get; set; }
        [Parameter("Poids faux breakout", Group = "Signal", DefaultValue = 5)]
        public double WSweep { get; set; }
        [Parameter("Poids momentum RSI/MACD", Group = "Signal", DefaultValue = 10)]
        public double WMom { get; set; }
        [Parameter("Poids ADX", Group = "Signal", DefaultValue = 10)]
        public double WAdx { get; set; }

        // ---------------- Exécution ----------------
        [Parameter("Spread max (% de l'ATR M1)", Group = "Exécution", DefaultValue = 15, MinValue = 1)]
        public double MaxSpreadAtrPct { get; set; }
        [Parameter("SL = x * ATR (minimum)", Group = "Exécution", DefaultValue = 1.2, MinValue = 0.3)]
        public double AtrSlMult { get; set; }
        [Parameter("SL max (x ATR)", Group = "Exécution", DefaultValue = 2.5, MinValue = 0.5)]
        public double MaxSlAtr { get; set; }
        [Parameter("RR net minimum", Group = "Exécution", DefaultValue = 2.0, MinValue = 2.0)]
        public double MinRR { get; set; }
        [Parameter("TP max (x ATR)", Group = "Exécution", DefaultValue = 6, MinValue = 1)]
        public double MaxTpAtr { get; set; }
        [Parameter("Coûts max (% du TP)", Group = "Exécution", DefaultValue = 20, MinValue = 1)]
        public double MaxCostTpPct { get; set; }
        [Parameter("Commission aller-retour par lot (devise compte)", Group = "Exécution", DefaultValue = 0, MinValue = 0)]
        public double CommissionPerLotRT { get; set; }
        [Parameter("Slippage max (pips)", Group = "Exécution", DefaultValue = 1.5, MinValue = 0)]
        public double MaxSlippagePips { get; set; }
        [Parameter("Délai min entre 2 tentatives/symbole (min)", Group = "Exécution", DefaultValue = 1, MinValue = 1)]
        public int CooldownMinutes { get; set; }

        // ---------------- Gestion position ----------------
        [Parameter("Break-even à (x R)", Group = "Position", DefaultValue = 1.0, MinValue = 0.2)]
        public double BeAtRR { get; set; }
        [Parameter("Début trailing à (x R)", Group = "Position", DefaultValue = 1.5, MinValue = 0.5)]
        public double TrailStartRR { get; set; }
        [Parameter("Trailing (x ATR)", Group = "Position", DefaultValue = 1.0, MinValue = 0.3)]
        public double TrailAtrMult { get; set; }

        [Parameter("Turbo (démo uniquement)", Group = "Turbo", DefaultValue = true)]
        public bool Turbo { get; set; }
        [Parameter("Quick Profit net (devise compte, 0 = off)", Group = "Turbo", DefaultValue = 0, MinValue = 0)]
        public double QuickProfit { get; set; }
        [Parameter("Durée max position (min, 0 = off)", Group = "Turbo", DefaultValue = 3, MinValue = 0)]
        public int MaxTradeMinutes { get; set; }

        private void ManageTurbo()
        {
            if (!Turbo || DryRun || Account.IsLive) return;
            foreach (var p in Positions.Where(x => x.Label == Label && _scanner.Find(x.SymbolName) != null).ToList())
            {
                bool profit = QuickProfit > 0 && p.NetProfit >= QuickProfit;
                profit |= QuickProfitPct > 0 && p.NetProfit >= ReferenceEquity * QuickProfitPct / 100.0;
                var ctx = _scanner.Find(p.SymbolName);
                bool reversed = ExitOnReversal && ctx.Ready && (p.TradeType == TradeType.Buy
                    ? ctx.E9.Result.Last(1) < ctx.E21.Result.Last(1)
                    : ctx.E9.Result.Last(1) > ctx.E21.Result.Last(1));
                bool expired = MaxTradeMinutes > 0 && (Server.Time - p.EntryTime).TotalMinutes >= MaxTradeMinutes;
                if (!profit && !expired && !reversed) continue;
                var result = ClosePosition(p);
                if (result.IsSuccessful) _log.Info("Turbo sortie " + p.SymbolName + (profit ? " QuickProfit" : reversed ? " ReversalExit" : " TimeExit"));
                else _log.Error("Turbo fermeture refusée " + p.SymbolName + " : " + result.Error);
            }
        }

        [Parameter("Frais broker vérifiés", Group = "V3", DefaultValue = false)]
        public bool CostsVerified { get; set; }
        [Parameter("Blocages news UTC (ISO, séparés par ;)", Group = "V3", DefaultValue = "")]
        public string NewsUtc { get; set; }
        [Parameter("Marge news avant/après (min)", Group = "V3", DefaultValue = 30, MinValue = 0)]
        public int NewsBuffer { get; set; }
        private readonly List<DateTime> _news = new List<DateTime>();
        private bool ParseNews()
        {
            foreach (var item in (NewsUtc ?? "").Split(new[] {';'}, StringSplitOptions.RemoveEmptyEntries))
            {
                DateTime t;
                if (!DateTime.TryParseExact(item.Trim(), "yyyy-MM-ddTHH:mm:ssZ", System.Globalization.CultureInfo.InvariantCulture,
                    System.Globalization.DateTimeStyles.AssumeUniversal | System.Globalization.DateTimeStyles.AdjustToUniversal, out t)) return false;
                _news.Add(t);
            }
            return true;
        }

        private Settings _cfg; private Log _log; private MarketScanner _scanner; private SignalEngine _engine;
        private RiskManager _risk; private ExecutionManager _exec; private PositionManager _pm; private SafetyManager _safety;

        protected override void OnStart()
        {
            if (!ParseNews()) { Print("Calendrier UTC invalide."); Stop(); return; }
            if (!DryRun && ReferenceEquity <= 0) { Print("Renseigner equity de référence avant les ordres démo."); Stop(); return; }
            if (!DryRun && !CostsVerified) { Print("Confirmer les frais broker avant les ordres."); Stop(); return; }
            if (Account.IsLive && !DryRun) { Print("V3: ordres réels bloqués pendant validation."); Stop(); return; }
            if (Turbo && Account.IsLive) { Print("Turbo réservé au compte démo."); Stop(); return; }
            _cfg = new Settings
            {
                DryRun = DryRun, AllowLive = AllowLive, EmergencyStop = EmergencyStop, Verbose = Verbose, Label = Label,
                Symbols = Symbols_, CorrelationGroups = CorrelationGroups, StartHourUtc = StartHourUtc, EndHourUtc = EndHourUtc,
                RiskPct = RiskPct, MaxTotalRiskPct = MaxTotalRiskPct, MaxDailyLossPct = MaxDailyLossPct, MaxDrawdownPct = MaxDrawdownPct,
                ReferenceEquity = ReferenceEquity, MaxPositions = MaxPositions, MaxConsecLosses = MaxConsecLosses, MarginBuffer = MarginBuffer,
                MinScore = MinScore, MinAdx = MinAdx, WHtf = WHtf, WStack = WStack, WStruct = WStruct, WPull = WPull, WSweep = WSweep, WMom = WMom, WAdx = WAdx,
                MaxSpreadAtrPct = MaxSpreadAtrPct, AtrSlMult = AtrSlMult, MaxSlAtr = MaxSlAtr, MinRR = MinRR, MaxTpAtr = MaxTpAtr,
                MaxCostTpPct = MaxCostTpPct, CommissionPerLotRT = CommissionPerLotRT, MaxSlippagePips = MaxSlippagePips, CooldownMinutes = CooldownMinutes,
                BeAtRR = BeAtRR, TrailStartRR = TrailStartRR, TrailAtrMult = TrailAtrMult
            };
            _log = new Log(this, Verbose);
            _log.Info("Démarrage Zayro M1 Scalper Pro | DryRun=" + DryRun + " | Live=" + Account.IsLive);
            _scanner = new MarketScanner(this, _cfg, _log);
            if (_scanner.Contexts.Count == 0) { _log.Error("Aucun symbole valide."); Stop(); return; }
            _engine = new SignalEngine(_cfg, _log);
            _risk = new RiskManager(this, _cfg, _log);
            _exec = new ExecutionManager(this, _cfg, _log);
            _pm = new PositionManager(this, _cfg, _log, _scanner);
            _safety = new SafetyManager(this, _cfg, _log, _risk);
            if (!_safety.Startup()) return;
            Timer.Start(TimeSpan.FromSeconds(1));
        }

        private bool InSession()
        {
            int h = Server.Time.Hour;
            if (StartHourUtc <= EndHourUtc) return h >= StartHourUtc && h < EndHourUtc;
            return h >= StartHourUtc || h < EndHourUtc;
        }

        [Parameter("Perte hebdomadaire max (%)", Group = "V3", DefaultValue = 4.0, MinValue = 0.1, MaxValue = 5.0)]
        public double WeeklyLossPct { get; set; }
        [Parameter("Trades clôturés max/jour", Group = "V3", DefaultValue = 20, MinValue = 1)]
        public int MaxDailyTrades { get; set; }
        private bool ExtraRiskOk()
        {
            var day = Server.Time.Date;
            var week = day.AddDays(-((7 + (int)day.DayOfWeek - (int)DayOfWeek.Monday) % 7));
            var closed = History.Where(t => t.ClosingTime >= week).Sum(t => t.NetProfit);
            var start = Account.Balance - closed;
            var floating = Positions.Sum(p => p.NetProfit);
            if (!double.IsFinite(start) || start <= 0 || !double.IsFinite(closed + floating) ||
                closed + floating <= -start * WeeklyLossPct / 100.0) return false;
            return History.Count(t => t.Label == Label && t.ClosingTime >= day) + Positions.Count(p => p.Label == Label) < MaxDailyTrades;
        }
        [Parameter("Quick Profit (% equity, 0 = off)", Group = "Turbo", DefaultValue = 0, MinValue = 0)]
        public double QuickProfitPct { get; set; }
        [Parameter("Sortie inversion EMA (expérimental)", Group = "Turbo", DefaultValue = false)]
        public bool ExitOnReversal { get; set; }
        private DateTime _lastScan = DateTime.MinValue;
        protected override void OnTick() { if (Turbo) OnTimer(); }
        protected override void OnTimer()
        {
            try
            {
                if (_safety == null || _safety.Halted) return;
                if ((Server.Time - _lastScan).TotalMilliseconds < 250) return;
                _lastScan = Server.Time;
                _safety.Tick();
                if (_safety.Halted) return;
                ManageTurbo();
                _pm.Manage();
                if (!_safety.CanTrade() || !ExtraRiskOk() || !InSession() || _news.Any(t => Math.Abs((Server.Time - t).TotalMinutes) <= NewsBuffer)) return;

                var signals = new List<Signal>();
                foreach (var c in _scanner.Contexts)
                {
                    if (!c.Ready || (!Turbo && !_scanner.IsNewBar(c))) continue;
                    if (_exec.HasPosition(c.Name) || (Server.Time - c.LastTradeAttempt).TotalMinutes < CooldownMinutes) continue;
                    var sg = _engine.Evaluate(c);
                    if (sg != null) signals.Add(sg);
                }
                foreach (var sg in signals.OrderByDescending(x => x.Score))
                {
                    if (_exec.OwnPositionCount() >= MaxPositions || !ExtraRiskOk()) break;
                    var c = sg.Ctx;
                    if (_exec.HasPosition(c.Name)) continue;
                    if (History.Any(t => t.Label == Label && t.SymbolName == c.Name && t.ClosingTime >= c.M1.OpenTimes.LastValue)) continue;
                    if ((Server.Time - c.LastTradeAttempt).TotalMinutes < CooldownMinutes) continue;
                    if (!_risk.CorrelationOk(c.Name)) { _log.Debug(c.Name + " bloqué: corrélation"); continue; }
                    double riskMoney;
                    string reason;
                    double vol = _risk.ComputeVolume(sg, out riskMoney, out reason);
                    if (vol <= 0) { _log.Info(c.Name + " signal ignoré : " + reason); continue; }
                    _exec.Open(sg, vol, riskMoney);
                }
            }
            catch (Exception ex) { _log.Error("OnTimer: " + ex.Message); }
        }

        protected override void OnStop() { if (_log != null) _log.Info("Robot arrêté."); }
    }
}
