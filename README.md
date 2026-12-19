# Labyrinthe à bascule — Projet Unity 6 (C#)

Projet 3 du document « Projets Unity » (A. EL Ghayoubi, ENSAM Casablanca, 2026-2027) — Master IDMS.

**Réalisé en binôme par :** Nouhaila Garda et Nouhaila TAOUIL 
Comptes GitHub: nouhailagarda-art et nouhailatl31-jpg

On incline un plateau en bois pour faire rouler une bille métallique dans un labyrinthe, éviter les trous, franchir les checkpoints et atteindre l'arrivée. Trois niveaux de difficulté croissante, un chronomètre, un meilleur temps par niveau (sauvegardé), un menu principal, un menu Pause, un écran de victoire et un écran de fin.

| Niveau 1 — Premiers pas (facile) | Niveau 2 — Le Sentier du Merisier (intermédiaire) | Niveau 3 — Le Grand Dédale (difficile) |
|---|---|---|
| ![](Docs/Plan_Level1.png) | ![](Docs/Plan_Level2.png) | ![](Docs/Plan_Level3.png) |
| 7 × 7 cases, 3 trous, 2 checkpoints | 9 × 9 cases, 7 trous, 1 pilier, 3 checkpoints | 11 × 11 cases, 16 trous, 3 piliers, 4 checkpoints |
| Érable clair, murs en noyer | Merisier, murs en frêne | Noyer foncé, murs en érable |

*(Plans vus de dessus. S = départ, G = arrivée, ronds bleus = checkpoints, ronds noirs = trous, ronds dorés = piliers.)*

---

## Lien du projet et vidéo

- **Dépôt GitHub (public) :** https://github.com/garda-taouil/LabyrintheABascule
- **Vidéo de démonstration (3 min 52 s, partie complète des 3 niveaux) :** [`Docs/Labyrinthe_a_bascule_etapes.mp4`](Docs/Labyrinthe_a_bascule_etapes.mp4). Sur GitHub, ouvrir le fichier puis cliquer sur **View raw** (ou l'icône de téléchargement) pour la regarder.

---

## 1. Lancer le projet 

**Depuis ce dépôt GitHub  :**

1. Bouton vert **Code → Download ZIP**, puis extraire l'archive (ou `git clone https://github.com/garda-taouil/LabyrintheABascule.git`).
2. **Unity Hub → Add → Add project from disk** → choisir le dossier extrait → l'ouvrir avec Unity 6 (6000.x). Le premier chargement recrée le dossier `Library` (quelques minutes).
3. Ouvrir la scène `Assets/LabyrintheABascule/Scenes/MainMenu` et appuyer sur **Play**.

> `Labyrinthe → 1. Construire tout le projet` régénère les scènes à partir des scripts si besoin.

**Dans un nouveau projet vide  :**


**Prérequis :** Unity 6 (6000.x) installé avec Unity Hub. Vérifié avec **Unity 6000.6.10f1** (modèle Universal 3D) : 0 erreur, 21 tests EditMode et 6 tests PlayMode réussis. Le projet a été écrit pour le modèle **Universal 3D (URP)**, qui contient déjà l'Input System, TextMeshPro (dans le paquet Unity UI) et le Test Framework. Il fonctionne aussi avec le pipeline intégré (Built-in).

1. **Unity Hub → New project → Universal 3D** → nom : `LabyrintheABascule` → *Create project*.
2. Fermer l'éventuelle scène d'exemple. Dans l'explorateur de fichiers, **copier le dossier `Assets/LabyrintheABascule`** de cette archive dans le dossier `Assets` du nouveau projet. Unity importe les fichiers (barre de progression).
3. Si Unity demande d'activer le nouvel Input System et de redémarrer : **Yes**.
4. Dans la barre de menus de Unity : **Labyrinthe → 1. Construire tout le projet**.
   - Si Unity n'a pas encore les ressources TextMeshPro, l'outil les importe et affiche un message : attendre la fin de l'import puis **relancer** `Labyrinthe → 1. Construire tout le projet`.
   - L'outil crée les matériaux, PhysicsMaterials, maillages, prefabs, les 5 scènes et la liste des scènes des Build Profiles.
5. La scène `MainMenu` s'ouvre : **appuyer sur Play**.

> L'outil peut être relancé à tout moment : il reconstruit proprement les scènes générées (`Assets/LabyrintheABascule/Scenes`).

**Créer un exécutable :** *File → Build Profiles* → vérifier l'ordre des scènes (0 MainMenu, 1 Level1, 2 Level2, 3 Level3, 4 EndScreen) → *Build*.

## 2. Commandes

| Action | Clavier | Manette |
|---|---|---|
| Incliner le plateau | **ZQSD** (AZERTY) / **WASD** (QWERTY) ou **flèches** | Stick gauche ou croix directionnelle |
| Pause / reprendre | **Échap** ou **P** | Start |
| Recommencer le niveau | **R** | Select |
| Naviguer dans les menus | Souris, flèches + Entrée | Stick + bouton A |
| Test de cadence (outil) | F1 = 30 i/s · F2 = 144 i/s · F3 = sans limite | — |

Les liaisons clavier de l'Input System désignent l'emplacement physique des touches : sur un clavier AZERTY, ZQSD correspond à WASD.

## 3. Comment jouer

- Le niveau démarre après le compte à rebours « 3, 2, 1, Partez ! » ; le chronomètre part à ce moment-là.
- Inclinez le plateau (±15° maximum sur chaque axe) pour guider la bille.
- Un trou fait tomber la bille : elle revient au **dernier checkpoint franchi** (le compteur de chutes augmente).
- À l'arrivée : temps, meilleur temps, nombre de chutes et éventuellement « Nouveau record ! ». Le niveau suivant se lance avec *Niveau suivant* (ou automatiquement après 8 s).
- Après le niveau 3 : écran de fin avec les temps de la partie et les records des trois niveaux.
- Le menu principal permet de lancer un niveau précis, de voir les records et de les effacer (double clic de confirmation).

## 4. Organisation du projet

```
Assets/LabyrintheABascule/
├── Scripts/                      (assembly Labyrinthe.Runtime)
│   ├── Core/        TiltMath, BestTimeBook (+ stockages PlayerPrefs / mémoire),
│   │                CheckpointProgress, TimeFormatter, LevelResult   ← règles en C# simple, testables sans Play
│   ├── Gameplay/    BoardTilt, BallController, BallRespawn, HoleTrigger, Checkpoint,
│   │                GoalTrigger, GameTimer, LevelManager, CameraIntro, SfxPlayer
│   ├── Managers/    GameManager (singleton persistant), ScreenFader, FrameRateTester
│   └── UI/          LevelUI (HUD), PauseMenu, VictoryPanel, MainMenu, EndScreen,
│                    UIPanel, ButtonFeedback, MenuBackdrop
├── Editor/                       (assembly Labyrinthe.Editor — outil de construction)
│   ├── LabyrintheMenu.cs         menu « Labyrinthe »
│   ├── MazeLayouts.cs            les 3 labyrinthes dessinés en caractères
│   ├── MazeData.cs               lecture du dessin + recherche de chemin (vérifie que c'est jouable)
│   ├── BoardBuilder.cs, MeshFactory.cs, SceneFactory.cs, UIScreens.cs, UIKit.cs,
│   └── AssetLibrary.cs, PostProcessSetup.cs, EditorKit.cs
├── Input/LabyrintheControls.inputactions   actions Tilt (2D), Pause, Restart
├── Textures/   bois, feutre, sprites d'interface (générés pour ce projet)
├── Audio/      sons courts (générés pour ce projet)
├── Tests/
│   ├── EditMode/   règles C# + labyrinthes jouables
│   └── PlayMode/   tests 1 à 9 du sujet, dans les vraies scènes
├── Generated/  (créé par l'outil) Materials, PhysicsMaterials, Meshes, Prefabs, Rendering
└── Scenes/     (créé par l'outil) MainMenu, Level1, Level2, Level3, EndScreen
```

### Architecture et communication

```
Action Tilt ──► BoardTilt (±15°, MoveRotation, FixedUpdate) ──incline──► Ball (Rigidbody)
                                                                          │
HoleTrigger ──Respawn()──► BallRespawn ──évt Respawned──► LevelManager ──► LevelUI / SfxPlayer
Checkpoint ──ReachCheckpoint()──► BallRespawn ──évt CheckpointReached──► LevelUI / SfxPlayer
GoalTrigger ──évt GoalReached──► LevelManager ──CompleteLevel()──► GameManager ──► BestTimeBook (PlayerPrefs)
                                     └──évt LevelCompleted──► VictoryPanel ──LoadNextLevel()──► GameManager ──► SceneManager
PauseMenu ──Time.timeScale = 0 / 1   ·   GameManager : DontDestroyOnLoad, un seul exemplaire
```

Chaque script a un seul rôle ; les références se règlent dans l'Inspector (`[SerializeField]`) et sont vérifiées dans `Awake()` avec un message d'erreur qui nomme l'objet et le champ. Aucune recherche dans la scène pendant le jeu (pas de `Find()`).

## 5. Tests

- **EditMode** (sans Play) : *Window → General → Test Runner → EditMode → Run All*.
- **PlayMode** (vraies scènes, physique réelle) : *Test Runner → PlayMode → Run All* (après avoir construit le projet).
- Le détail des 9 tests obligatoires, la façon de les vérifier et la feuille de résultats sont dans **[TESTS.md](TESTS.md)**.

## 6. Documentation

- **[GUIDE_ETAPE_PAR_ETAPE.md](GUIDE_ETAPE_PAR_ETAPE.md)** : la réalisation étape par étape (GameObjects, noms dans la Hierarchy, composants, valeurs de l'Inspector, scripts et références), avec l'explication des notions du cours.

## 7. Limites et bogues connus

- Les scènes sont générées par l'outil : une modification manuelle d'une scène est perdue si l'on relance « Construire tout le projet ». Pour retoucher un niveau, modifier plutôt `MazeLayouts.cs`, puis reconstruire.
- Post-traitement (bloom, tonemapping, vignette) : seulement avec URP ; avec le pipeline intégré, l'outil ignore cette étape.
- Les meilleurs temps sont stockés dans les PlayerPrefs de la machine (registre sous Windows) : ils ne suivent pas le projet sur une autre machine.
- Le rendu du sujet demande aussi **une courte vidéo de démonstration** (à enregistrer, par exemple avec OBS ou le paquet Unity Recorder).

## 8. Crédits

Projet réalisé en binôme par **Nouhaila Garda** et **Nouhaila Taouil** (Master IDMS, ENSAM Casablanca).

Code, labyrinthes, textures de bois et de feutre, sprites d'interface et sons : créés pour ce projet. Police : LiberationSans (ressources TextMeshPro de Unity).
