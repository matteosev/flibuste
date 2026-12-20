# Flibuste

Jeu de pirates aux dés, pour 2 à 6 joueurs, sur un seul appareil (chacun son tour).
Application web installable (PWA) qui fonctionne hors ligne.

Le jeu s'inspire de la mécanique d'un jeu de société de 2005. Les visuels, le nom, la carte et le texte
des règles sont refaits : aucun élément graphique ni texte de la boîte d'origine n'est repris.

## Structure

| Projet | Rôle |
| --- | --- |
| `src/Flibuste.Rules` | Toutes les règles, en C# pur, sans dépendance au web. Seule source de vérité. |
| `tests/Flibuste.Rules.Tests` | Tests xUnit des règles, avec des dés pipés. |
| `src/Flibuste.Web` | Interface Blazor WebAssembly : plateau SVG, panneaux des joueurs, PWA. |

L'interface n'applique aucune règle elle-même : elle appelle `Game` et affiche son état.
Le futur serveur en ligne (ASP.NET Core + SignalR) réutilisera la même bibliothèque.

## Lancer

```bash
dotnet test                              # règles
dotnet run --project src/Flibuste.Web    # interface, puis ouvrir l'URL affichée
```

Le mode hors ligne (service worker) n'est actif que dans la version publiée :

```bash
dotnet publish src/Flibuste.Web -c Release -o publish
# servir publish/wwwroot avec n'importe quel serveur statique, par exemple :
npx http-server publish/wwwroot -p 8080 --brotli
```

## Déployer sur GitHub Pages

Le workflow `.github/workflows/deploy-pages.yml` se lance à la main : onglet **Actions**, « Déployer sur GitHub Pages », **Run workflow**. Il lance les tests, publie `Flibuste.Web` avec la base `/flibuste/` et la met en ligne sur `https://matteosev.github.io/flibuste/`.

Prérequis, une seule fois : dans **Settings > Pages**, choisir **GitHub Actions** comme source.

`404.html` renvoie les liens profonds vers `index.html`, qui restaure le chemin demandé. Le service worker déduit son sous-chemin de sa propre URL, il marche donc en local comme sur Pages.

## Règles implémentées

- Préparation : chaque joueur répartit canons et pirates sur ses 6 emplacements (5 de chaque au plus).
- Tour : 2 actions, dans l'ordre. 1re : se déplacer ou attaquer. 2e : attaquer ou réparer. Chaque action peut être passée.
- Déplacement : autant de cases Mer que de pirates (1 sans pirate). Le port n'a qu'un passage. On ne traverse pas les repaires.
- Attaque : un repaire adjacent ou un bateau sur la même case, avec au moins un pirate et un canon, jamais au port.
  Le repaire est révélé à la première attaque. Un dé par canon, chaque face détruit la figurine de l'emplacement correspondant.
  Les canons sans numéro des repaires sont indestructibles. Riposte si la cible a encore un pirate et un canon.
- Vol : si un seul camp peut encore combattre, il prend les coffres de l'autre. Un repaire vidé quitte le plateau.
- Coffres à bord : ils occupent l'emplacement 6 (insensible aux tirs), 6 trésors au plus à bord.
- Retour au port : les coffres sont mis à l'abri devant le joueur.
- Réparer : tout changer au port, 2 emplacements en mer.
- Fin : un joueur atteint le seuil de trésors à l'abri (16, 13, 11, 10 ou 9 selon le nombre de joueurs),
  ou tous les repaires sont pillés (le plus riche, à bord compris, gagne).

## Simplifications provisoires

- Quand des coffres arrivent à bord, la figurine de l'emplacement 6 va sur le premier emplacement libre,
  sinon dans la réserve (dans le jeu, le joueur choisit).
- Le vainqueur prend automatiquement la meilleure combinaison de coffres sous la limite de 6.
  « Faire la monnaie » avec la réserve n'est pas encore géré.
- Le déchargement au port est automatique.
- Les 10 tuiles repaire (`LairTile.Standard`) reprennent la force et les trésors des tuiles du jeu ; leurs noms sont inventés.
- La carte est une création originale (1 port, 26 cases Mer, 10 repaires).
