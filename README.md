# Zayro M1 Scalper Pro (cBot cTrader)

STATUT HONNÊTE : code écrit et relu, mais NON compilé ni testé ici (pas de SDK .NET, réseau désactivé).
Le .algo est produit par GitHub Actions (compilateur officiel cTrader.Automate). Si la compilation
signale une erreur, copiez le message : il se corrige en 1 ligne. Aucun résultat de backtest n'existe.

## Obtenir le .algo depuis l'iPhone (sans PC)
1. Sur github.com (Safari) : créez un compte gratuit, puis un dépôt PRIVÉ "zayro".
2. Dézippez ZayroM1ScalperPro_projet.zip dans l'app Fichiers, puis dans le dépôt :
   Add file > Upload files, envoyez TOUT le contenu (dossier src, .csproj, dossier .github).
   (Si .github n'apparaît pas dans le sélecteur, créez le fichier via Add file > Create new file
   avec le nom ".github/workflows/build.yml" et collez son contenu.)
3. Onglet Actions > "Build ZayroM1ScalperPro.algo" > Run workflow. Attendez le coche vert (~2 min).
4. Ouvrez l'exécution > Artifacts > ZayroM1ScalperPro-algo (zip) > téléchargez > Fichiers : dézippez.
5. cTrader Mobile > Algo > cBots > Upload > choisissez ZayroM1ScalperPro.algo.

## Lancement sur cTrader Cloud
- Algo > cBots > Zayro > ajoutez une instance (symbole : n'importe lequel, timeframe M1).
- Laissez DryRun = true au début : le robot logge ses signaux sans passer d'ordre.
- Vérifiez dans la doc cTrader / chez votre broker que le Cloud est disponible pour votre type de compte
  (démo ou réel : la règle peut varier selon le broker).
- Cloud : les requêtes HTTP ne sont pas envoyées => PAS de Telegram (volontairement absent).

## Paramètres recommandés (premiers tests)
DryRun=true, AllowLiveTrading=false, Risque 0,5 %, Perte jour 2 %, Drawdown 5 %, 2 positions,
Score min 75, ADX min 20, RR 2, sessions 7h-20h UTC. Renseignez "Commission aller-retour par lot"
selon votre broker, et "Equity de référence" = capital initial (le drawdown global en dépend, car
le Cloud efface la mémoire à chaque redémarrage).
Noms de symboles : adaptez-les à ceux de votre broker (ex. US30 / NAS100 / US500 varient).

## Limites connues
- Un solde faible peut rendre le volume minimum du broker supérieur au risque 0,5 % : le robot refuse alors
  le trade (règle demandée). Sur un compte de ~20 $, la plupart des trades seront refusés.
- Le robot ne gère que ses propres positions (label ZAYRO) : dédiez-lui un compte.
- Le score /100 est un indice de qualité de configuration, pas une probabilité.
- Aucune rentabilité n'est garantie ; le scalping M1 est très sensible aux coûts.
