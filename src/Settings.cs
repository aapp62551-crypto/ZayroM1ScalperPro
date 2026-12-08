namespace cAlgo.Robots
{
    /// <summary>Copie immuable des paramètres cTrader, partagée par tous les modules.</summary>
    public class Settings
    {
        public bool DryRun, AllowLive, EmergencyStop, Verbose;
        public string Symbols, CorrelationGroups, Label;
        public double RiskPct, MaxTotalRiskPct, MaxDailyLossPct, MaxDrawdownPct, ReferenceEquity;
        public int MaxPositions, MaxConsecLosses, StartHourUtc, EndHourUtc, CooldownMinutes;
        public double MinScore, MinAdx, MaxSpreadAtrPct, AtrSlMult, MaxSlAtr, MinRR, MaxTpAtr, MaxCostTpPct;
        public double CommissionPerLotRT, MaxSlippagePips, BeAtRR, TrailStartRR, TrailAtrMult, MarginBuffer;
        public double WHtf, WStack, WStruct, WPull, WSweep, WMom, WAdx;
    }
}
