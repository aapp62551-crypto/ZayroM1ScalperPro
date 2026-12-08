# Validation V3 — état constaté

| Fonction | Statut |
| --- | --- |
| Compilation | Workflow GitHub Actions produit un .algo .NET 6. Le CLI 5.9.11 a lu ses métadonnées avec succès (workflow metadata-check #1), mais aucun backtest ni démarrage n'a été vérifié. SDK cTrader.Automate 1.0.21 refuse .NET 8 (CT0004). |
| Sécurité | DryRun activé par défaut ; ordres réels interdits par OnStart, SafetyManager et ExecutionManager. |
| Drawdown | Référence fixe, maximum des soldes clôturés reconstruit de l'historique disponible et pic d'equity en mémoire. Pics flottants, historique incomplet, dépôts/retraits empêchent une persistance Cloud exacte. |
| News | Filtre UTC manuel ; aucun flux automatique vérifié sur Cloud. |
| Telegram | HTTP non envoyé depuis Cloud ; aucun token dans le dépôt. |
| Commissions | Pepperstone Razor annonce à partir de 3,50 USD/lot/côté ; montant réel du compte non confirmé. |
| Historique | Dukascopy a répondu HTTP 429 ; HistData a fourni 369 554 bougies M1 retenues sur douze mois après exclusion de huit minutes contradictoires. |
| Backtest | Aucun backtest **cTrader natif** établi. Étude OHLC indépendante réalisée : 0 trade aux capitaux 20/50/100 $, et −231,46 USD sur 10 000 $ avec coûts hypothétiques ; holdout −31,86 USD sur 7 trades. Voir le rapport dans reports/. |

## Mesures nécessaires

Le workflow backtest manuel est préparé pour les quatre capitaux. Le SDK cTrader.Automate 1.0.21 refuse .NET 8 (CT0004 observé en CI), alors que le CLI actuel documente .NET 8 ; la lecture des métadonnées du .algo .NET 6 réussit, mais son exécution reste inconnue. Il faut un compte **démo cTrader** avec identifiants en secrets GitHub Actions et frais réels vérifiés. Réserver une fenêtre chronologique finale hors échantillon et fixer les paramètres avant de la mesurer. Rapporter les rejets d'ordres, les coûts, le résultat net, le profit factor et le drawdown. Le simulateur OHLC ne remplace pas ces mesures.

Telegram et le calendrier automatique en temps réel exigeraient un relais externe compatible et vérifié ; son hébergement gratuit fiable sans infrastructure supplémentaire n'est pas établi. Les logs Cloud et les événements UTC saisis manuellement restent utilisables.

Sources officielles : https://help.ctrader.com/ctrader-algo/documentation/cbots/cloud-requirements/ ; https://help.ctrader.com/ctrader-cli/faq/ ; https://pepperstone.com/en/trading/trading-accounts
