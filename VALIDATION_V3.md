# Validation V3 — état constaté

| Fonction | Statut |
| --- | --- |
| Compilation | Workflow GitHub Actions ; chaque nouveau commit doit avoir son propre build vert. SDK cTrader.Automate 1.0.21 ne permet ici que .NET 6 ; CLI actuel exige un .algo .NET 8. |
| Sécurité | DryRun activé par défaut ; ordres réels interdits par OnStart, SafetyManager et ExecutionManager. |
| Drawdown | Référence fixe, maximum des soldes clôturés reconstruit de l'historique disponible et pic d'equity en mémoire. Pics flottants, historique incomplet, dépôts/retraits empêchent une persistance Cloud exacte. |
| News | Filtre UTC manuel ; aucun flux automatique vérifié sur Cloud. |
| Telegram | HTTP non envoyé depuis Cloud ; aucun token dans le dépôt. |
| Commissions | Pepperstone Razor annonce à partir de 3,50 USD/lot/côté ; montant réel du compte non confirmé. |
| Historique | Dukascopy a répondu HTTP 429 ; HistData a fourni 369 554 bougies M1 retenues sur douze mois après exclusion de huit minutes contradictoires. |
| Backtest | Aucun backtest **cTrader natif** établi. Étude OHLC indépendante réalisée : 0 trade aux capitaux 20/50/100 $, et −231,46 USD sur 10 000 $ avec coûts hypothétiques ; holdout −31,86 USD sur 7 trades. Voir le rapport dans reports/. |

## Mesures nécessaires

Le workflow backtest est désactivé : le SDK cTrader.Automate 1.0.21 refuse .NET 8 (erreur CT0004 observée en CI), tandis que le CLI actuel exige un .algo .NET 8. Une chaîne de compilation compatible vérifiée est nécessaire avant les mesures. Il faut ensuite un compte **démo cTrader** avec identifiants en secrets GitHub Actions et frais réels vérifiés. Tester séparément 20 $, 50 $, 100 $ et 10 000 $ ; réserver une fenêtre chronologique finale hors échantillon et fixer les paramètres avant de la mesurer. Rapporter les rejets d'ordres, les coûts, le résultat net, le profit factor et le drawdown. Le simulateur OHLC ne remplace pas ces mesures.

Telegram et le calendrier automatique en temps réel exigeraient un relais externe compatible et vérifié ; son hébergement gratuit fiable sans infrastructure supplémentaire n'est pas établi. Les logs Cloud et les événements UTC saisis manuellement restent utilisables.

Sources officielles : https://help.ctrader.com/ctrader-algo/documentation/cbots/cloud-requirements/ ; https://help.ctrader.com/ctrader-cli/faq/ ; https://pepperstone.com/en/trading/trading-accounts
