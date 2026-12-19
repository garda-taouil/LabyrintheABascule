# Points de test — Labyrinthe à bascule

Ce fichier sert de **liste des points de test remplie** demandée pour le rendu : pour chaque test, ce qui est vérifié, comment le vérifier (automatiquement et à la main) et le résultat.

## Comment lancer les tests automatiques

1. Construire le projet : **Labyrinthe → 1. Construire tout le projet**.
2. **Window → General → Test Runner**.
3. Onglet **EditMode** → *Run All* (règles C# + labyrinthes jouables, quelques secondes).
4. Onglet **PlayMode** → *Run All* (les vraies scènes sont chargées, environ 30 secondes).
5. Une coche verte par test = réussi. Faire une capture d'écran de la fenêtre Test Runner pour le rapport.

## Les 9 tests obligatoires

| N° | Test du sujet | Test automatique | Vérification manuelle |
|---|---|---|---|
| 1 | Le plateau ne dépasse jamais ±15° | PlayMode `Test1_Board_NeverExceeds15Degrees` : entrées excessives et combinées (5,5), (−3,2)… pendant 240 pas physiques, mesure de `transform.eulerAngles`. EditMode `TiltMathTests` (4 tests, dont 2 000 pas aléatoires). | En Play, sélectionner `Board`, maintenir Z + D **et** pousser le stick de la manette : Rotation X et Z restent entre −15 et 15 dans l'Inspector. |
| 2 | La bille ne traverse pas les murs à vitesse maximale | PlayMode `Test2_Ball_DoesNotPassThroughWall_AtMaxSpeed` : bille lancée à 12 m/s (vitesse max) puis à 40 m/s contre un mur de 0,16 m (épaisseur des murs du jeu). | Incliner au maximum dans une longue ligne droite (niveau 3) : la bille rebondit sur les murs. |
| 3 | Une chute replace la bille au dernier checkpoint | PlayMode `Test3_Fall_RespawnsAtLastCheckpoint` : bille posée sur le checkpoint 1 puis 2, puis lâchée dans un trou → elle réapparaît sur le checkpoint 2 et pas au départ ; la chute est comptée. EditMode `CheckpointProgressTests`. | Franchir le checkpoint 1 (il devient vert), tomber dans un trou : message « Retour au checkpoint 1 ». |
| 4 | Les trois niveaux se chargent dans le bon ordre | PlayMode `Test4_Levels_LoadInOrder_AndTest5_SingleGameManager` : MainMenu → Level1 → Level2 → Level3 → EndScreen avec `LoadNextLevel()`. | Finir chaque niveau et cliquer *Niveau suivant*. |
| 5 | Après 1, 2, 3 puis 1, un seul GameManager | Même test : après Level1 → 2 → 3 → EndScreen → Level1, compte les GameManager présents dans les scènes = 1, et c'est bien l'objet d'origine. | En Play, après le parcours, regarder la Hierarchy : un seul `GameManager` sous **DontDestroyOnLoad** (les exemplaires des scènes se détruisent). |
| 6 | La pause fige la bille et le chronomètre | PlayMode `Test6_Pause_FreezesBallAndTimer_AndTest7_ResumeContinues` : bille en mouvement, `Pause()`, attente d'1 s réelle → position et temps inchangés, `Time.timeScale = 0`. | Échap pendant que la bille roule : tout s'arrête, le temps ne bouge plus. |
| 7 | Reprendre permet de continuer normalement | Même test : `Resume()` → `Time.timeScale = 1`, le temps et la bille repartent. | *Reprendre* (ou Échap) : la partie continue au même état. |
| 8 | Le meilleur temps n'est remplacé que par un temps plus court | EditMode `BestTime_IsReplacedOnlyByShorterTime` (50 → 60 refusé → 50 refusé → 42,5 accepté). PlayMode `Test8_..._AndTest9_...` avec le vrai GameManager et PlayerPrefs (le vrai record est sauvegardé puis remis). | Finir un niveau lentement : pas de « Nouveau record ! » ; plus vite : le badge apparaît et le record du menu change. |
| 9 | Les meilleurs temps restent après fermeture et redémarrage | EditMode `PlayerPrefs_ValuesAreReadBackByANewInstance` et PlayMode `Test8/9` : valeur écrite avec `PlayerPrefs.Save()` puis relue par une nouvelle instance. | **À faire à la main** (un test automatique ne peut pas redémarrer Unity) : finir un niveau, noter le record, quitter Play, **fermer Unity** (ou l'exécutable), rouvrir : le record est toujours affiché dans le menu principal. |

### Tests supplémentaires

| Test | Ce qui est vérifié |
|---|---|
| `MazeLayoutTests.AllLayouts_ParseAndAreSolvableThroughCheckpointsInOrder` | Chaque labyrinthe a un chemin Départ → checkpoints dans l'ordre → Arrivée qui évite tous les trous et piliers. |
| `MazeLayoutTests.Difficulty_IncreasesFromLevel1ToLevel3` | Taille, nombre de trous et longueur du parcours augmentent du niveau 1 au niveau 3. |
| `TimeFormatterTests` | Affichage `mm:ss.cc` (ex. 65,43 s → `01:05.43`), valeurs invalides → `--:--.--`. |
| Cadence d'images (règle commune) | En Play : F1 (30 i/s) puis F2 (144 i/s) : l'inclinaison prend le même temps et le chronomètre avance à la même vitesse (mouvements dans `FixedUpdate`, temps avec `Time.deltaTime`). |
| Référence vide (règle « échouer bruyamment ») | Vider un champ, par exemple `Tilt Action` de `Board`, puis Play : la Console affiche `[BoardTilt] Le champ « Tilt Action » est vide sur « Board »…`. |

## Résultats

### Résultats obtenus dans Unity (04/12/2026)

Projet `C:\Users\DELL\LabyrintheABascule` · Unity **6000.6.10f1** · modèle Universal 3D (URP 17.6) · Input System 1.20.1.

| Vérification | Résultat |
|---|---|
| Compilation dans Unity (Runtime, Editor, tests) | ✅ 0 erreur, 0 avertissement |
| Construction des 5 scènes (`Labyrinthe → 1. Construire tout le projet`) | ✅ « Projet construit ! », 0 erreur dans la Console |
| Tests **EditMode** (Test Runner) | ✅ **21 / 21 réussis** |
| Tests **PlayMode** (Test Runner) | ✅ **6 / 6 réussis** (ils couvrent les tests 1 à 9) |
| Essai manuel au clavier : Play → Jouer → « 3, 2, 1, Partez ! » → touche D | ✅ le plateau s'incline à droite, la bille roule, aucune erreur |

| N° | Test du sujet | Test automatique | Résultat |
|---|---|---|---|
| 1 | Plateau ≤ ±15° | `Test1_Board_NeverExceeds15Degrees` + 4 tests `TiltMathTests` | ✅ |
| 2 | Pas de traversée des murs | `Test2_Ball_DoesNotPassThroughWall_AtMaxSpeed` | ✅ |
| 3 | Retour au dernier checkpoint | `Test3_Fall_RespawnsAtLastCheckpoint` + 3 tests `CheckpointProgressTests` | ✅ |
| 4 | Ordre des niveaux | `Test4_Levels_LoadInOrder_AndTest5_SingleGameManager` | ✅ |
| 5 | Un seul GameManager | même test | ✅ |
| 6 | Pause fige bille et chrono | `Test6_Pause_FreezesBallAndTimer_AndTest7_ResumeContinues` | ✅ |
| 7 | Reprendre | même test | ✅ |
| 8 | Record seulement si plus court | `Test8_..._AndTest9_SavedInPlayerPrefs` + `BestTime_IsReplacedOnlyByShorterTime` | ✅ |
| 9 | Records après redémarrage | partie automatique : `PlayerPrefs_ValuesAreReadBackByANewInstance` + Test8/9 | ✅ automatique · ✅ manuel (voir la feuille ci-dessous) |

### Nouvelle vérification du 19/12/2026 (PC DELL, Unity 6000.6.10f1, code final)

| Vérification | Résultat |
|---|---|
| Compilation à l'ouverture du projet | ✅ 0 erreur, 0 avertissement dans la Console |
| Tests **EditMode** (Test Runner → Run All) | ✅ **21 / 21 réussis** |
| Tests **PlayMode** (Test Runner → Run All) | ✅ **6 / 6 réussis** |

### Feuille de résultats manuels (remplie le 19/12/2026)

Essais faits en Play dans Unity (clavier, flèches) sur le PC DELL, complétés par notre vidéo de démonstration (partie complète des 3 niveaux, `Docs/Labyrinthe_a_bascule_etapes.mp4`).

| N° | Test | Manuel | Remarque |
|---|---|---|---|
| 1 | Plateau ≤ ±15° | ✅ OK | Flèches Haut + Droite maintenues 3 s : l'Inspector de `Board` affiche Rotation X = 15 et Z = −15, jamais plus. Pas de manette sur ce PC : essai fait au clavier seulement (le test automatique couvre les entrées combinées). |
| 2 | Pas de traversée des murs | ✅ OK | Inclinaisons maximales dans toutes les directions au niveau 1 : la bille s'arrête contre les murs et reste dans les couloirs. |
| 3 | Retour au dernier checkpoint | ✅ OK | Niveau 1 : « Checkpoint 1 ! » (1/2, le repère devient vert), puis chute dans le trou en bas à droite : Chutes = 1 et la bille réapparaît sur le checkpoint 1. Avant tout checkpoint : « Oups ! Retour au départ ». |
| 4 | Ordre des niveaux | ✅ OK | Vidéo de démonstration : Niveau 1 → Niveau 2 → Niveau 3 → écran « Félicitations ! » avec le bilan des 3 niveaux. |
| 5 | Un seul GameManager (Hierarchy → DontDestroyOnLoad) | ✅ OK | Menu → Niveau 1 → Pause → Menu principal → Niveau 1 : un seul `GameManager`, sous DontDestroyOnLoad ; celui de la scène MainMenu se détruit. Le parcours 1 → 2 → 3 → 1 est vérifié par le test PlayMode. |
| 6 | Pause fige bille et chrono | ✅ OK | Échap pendant que la bille roule : panneau « Pause », chronomètre bloqué à 00:19.39 pendant plus de 3 s, plateau immobile. |
| 7 | Reprendre | ✅ OK | Échap à nouveau : le chronomètre repart (00:21.17 deux secondes plus tard), le plateau et la bille répondent de nouveau aux flèches. |
| 8 | Record seulement si plus court | ✅ OK | Vidéo : niveau 3 en 02:04.88 contre un record de 10:07.25 → « NOUVEAU RECORD ! » ; niveau 2 en 01:15.80, plus lent que le record 00:23.39 → le record reste 00:23.39 dans le bilan. |
| 9 | Records après fermeture et réouverture | ✅ OK | Les records enregistrés lors de nos parties (dont 02:04.88 au niveau 3, partie filmée le 11/12) sont toujours affichés dans le menu principal le 19/12, après fermeture et réouverture de Unity. |
| — | 30 et 144 i/s (F1 / F2) | ✅ OK | Console : « Cadence limitée à 30 images/s » puis « … à 144 images/s ». Dans les deux cas le chronomètre avance au rythme de l'horloge (environ 5 s pour 5 s) et le plateau s'incline de la même façon. |

Aucun test n'a échoué.

### Corrections faites pendant la vérification dans Unity

- Les références aux actions d'entrée (Tilt, Pause, Restart) et au profil de post-traitement n'étaient pas enregistrées dans les scènes : Unity déchargeait ces objets en créant chaque nouvelle scène. L'outil les relit maintenant juste avant de les relier, et vérifie chaque référence après l'avoir enregistrée.
- Le fondu au noir masquait la vue Game dans l'éditeur : il est transparent hors du mode Play.
- Unity 6.6 marque `FindFirstObjectByType` comme obsolète : les tests utilisent `FindAnyObjectByType`.

### Corrections faites pendant les essais sur le second PC (Unity 6.3, 04/12 et 10/12/2026)

- Interface plus large que 16:9 (vue Game agrandie) : le cadre des meilleurs temps recouvrait les boutons du menu. Le `CanvasScaler` s'aligne maintenant sur la hauteur (`matchWidthOrHeight = 1`).
- HUD du niveau 2 : le titre « Le Sentier du Merisier » passait sur deux lignes et cachait « NIVEAU 2 ». Le cadre est plus large et le titre reste sur une ligne (taille réduite automatiquement si besoin).
- Panneau de victoire du niveau 3 : « Dernier niveau terminé ! » passait sur deux lignes. Même correction (une ligne, taille automatique).
- Faux avertissement `[LevelManager] Level Number = 2 mais la scène est le niveau 1` en passant au niveau suivant : `LevelManager` compare maintenant avec l'index de sa propre scène, car `GameManager.CurrentLevel` n'est mis à jour qu'après l'`Awake` des objets de la nouvelle scène.
- Partie complète rejouée après ces corrections : 3 niveaux enchaînés, écran de fin avec le total, records existants conservés (temps plus lents), 0 erreur et 0 avertissement dans la Console.
- Bascule très rapide du plateau : le bord qui monte pouvait « lancer » la bille par-dessus un mur (0,55 m). `BallController` limite maintenant la vitesse verticale vers le haut (`maxUpwardSpeed = 1,5 m/s`), soit un saut d'une dizaine de centimètres au maximum.
- Les corrections d'interface ci-dessus (CanvasScaler, titres sur une ligne) sont faites dans les scripts de construction (`UIKit`, `UIScreens`) : elles s'appliquent aux scènes quand on relance **Labyrinthe → 1. Construire tout le projet**.
