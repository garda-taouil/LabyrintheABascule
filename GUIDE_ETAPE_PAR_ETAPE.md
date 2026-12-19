# Guide de réalisation étape par étape — Labyrinthe à bascule

Ce guide explique **comment le projet est construit** : pour chaque étape, les GameObjects (avec leur nom exact dans la Hierarchy), les composants, les valeurs de l'Inspector, le script utilisé et les références à relier. Il explique aussi **la théorie du cours** derrière chaque choix.

L'outil `Labyrinthe → 1. Construire tout le projet` réalise exactement ces étapes automatiquement (fichiers du dossier `Editor/`). Vous pouvez donc :
- lancer l'outil, puis ouvrir les scènes et retrouver chaque objet décrit ici dans la Hierarchy et l'Inspector ;
- ou refaire une partie à la main pour vous entraîner (par exemple le plateau du niveau 1).

---

## Étape 0 — Analyse du sujet et architecture

### Ce que demande le sujet

| Exigence | Où elle est réalisée |
|---|---|
| Plateau incliné par une action 2D « Tilt », limité à ±15°, `Quaternion` + `MoveRotation()` dans `FixedUpdate()` | `BoardTilt.cs` + `TiltMath.cs` |
| Plateau = Rigidbody **cinématique** ; bille = Rigidbody **Continuous Dynamic** + PhysicsMaterial | Objets `Board` et `Ball`, assets `WoodPhysics` / `BallPhysics` |
| Trous, retour au **dernier** checkpoint, tableau de `Transform` | `HoleTrigger.cs`, `BallRespawn.cs`, `Checkpoint.cs`, `CheckpointProgress.cs` |
| 3 scènes de difficulté croissante, arrivée → record → niveau suivant → écran final | `GoalTrigger.cs`, `LevelManager.cs`, `GameManager.cs`, scènes `Level1..3`, `EndScreen` |
| GameManager unique, `DontDestroyOnLoad`, records `PlayerPrefs` | `GameManager.cs`, `BestTimeBook.cs`, `PlayerPrefsBestTimeStorage` |
| Pause avec `Time.timeScale` | `PauseMenu.cs` |
| Interface TextMeshPro (niveau, temps, record, chutes, commandes), menus | `LevelUI.cs`, `PauseMenu.cs`, `VictoryPanel.cs`, `MainMenu.cs`, `EndScreen.cs` |
| Build Profiles | Liste : 0 `MainMenu`, 1 `Level1`, 2 `Level2`, 3 `Level3`, 4 `EndScreen` |

### Les règles communes du cours appliquées

- **Un rôle par script** : `HoleTrigger` détecte la chute, `BallRespawn` replace la bille, `LevelManager` compte les chutes, `LevelUI` les affiche.
- **Les règles en C# simple** : `TiltMath`, `BestTimeBook`, `CheckpointProgress`, `TimeFormatter` ne sont pas des `MonoBehaviour` ; on les teste sans appuyer sur Play (tests EditMode).
- **Communiquer par événements** : `GoalTrigger.GoalReached`, `BallRespawn.Respawned`, `LevelManager.LevelCompleted`… L'interface *écoute* le jeu, le jeu ne connaît pas l'interface.
- **Échouer bruyamment** : chaque script vérifie ses références dans `Awake()` et écrit une erreur qui nomme l'objet et le champ.
- **Indépendant de la cadence** : physique dans `FixedUpdate`, temps avec `Time.deltaTime` (ou `Time.unscaledDeltaTime` pour l'interface pendant la pause). Touches F1/F2 pour tester à 30 et 144 images/s.
- **Noms Unity 6** : `Rigidbody.linearVelocity`, `PhysicsMaterial`, `FindAnyObjectByType` (Unity 6.6 a rendu `FindFirstObjectByType` obsolète), Build Profiles.

### Hiérarchie d'une scène de niveau (Level1)

```
GameManager          (prefab — conservé entre les scènes)
 └─ Fader            (Canvas du fondu au noir)
Directional Light
Environment
 ├─ Table            (tapis de feutre)
 ├─ Pedestal         (pied du plateau)
 └─ Reflection Probe
Main Camera
Global Volume        (post-traitement, URP)
Board                (Rigidbody cinématique + BoardTilt)
 ├─ Floor            (fond percé + MeshCollider)
 ├─ Frame            (Frame_North / South / East / West)
 ├─ Walls            (Wall_01, Wall_02…)
 ├─ Pillars          (niveaux 2 et 3)
 ├─ Holes            (Hole_01… : HoleTrigger)
 ├─ Checkpoints      (Start, Checkpoint_1, Checkpoint_2…)
 └─ Goal             (GoalTrigger)
Ball                 (prefab : Rigidbody + BallController + BallRespawn)
FallZone             (HoleTrigger géant sous la table)
GameTimer
LevelManager
Audio                (AudioSource + SfxPlayer)
EventSystem
UI                   (Canvas)
 ├─ HUD              (LevelUI)
 ├─ VictoryPanel     (UIPanel + VictoryPanel)
 └─ PauseMenu        (UIPanel + PauseMenu)
```

---

## Étape 1 — Créer le projet et vérifier les paquets

1. Unity Hub → **New project** → **Universal 3D** → `LabyrintheABascule`.
2. **Window → Package Manager** : vérifier que **Input System**, **Unity UI** (qui contient TextMeshPro en Unity 6) et **Test Framework** sont installés (c'est le cas avec ce modèle).
3. **Edit → Project Settings → Player → Active Input Handling** : *Input System Package (New)* (ou *Both*).
4. Copier `Assets/LabyrintheABascule` dans le projet.

> **Théorie — assemblies (`.asmdef`).** Les scripts sont regroupés en assemblies : `Labyrinthe.Runtime` (le jeu), `Labyrinthe.Editor` (l'outil, exclu du build), `Labyrinthe.Tests.EditMode` et `Labyrinthe.Tests.PlayMode`. Les tests ne peuvent référencer que du code placé dans une assembly ; c'est aussi ce qui garantit que l'outil d'éditeur n'est jamais inclus dans le jeu final.

---

## Étape 2 — Les actions d'entrée (Input System)

**Fichier :** `Assets/LabyrintheABascule/Input/LabyrintheControls.inputactions` (double-clic pour l'ouvrir).

| Action Map | Action | Type | Liaisons |
|---|---|---|---|
| Gameplay | **Tilt** | Value / Vector2 | Composite *2D Vector* « Lettres_ZQSD_WASD » : up `W`, down `S`, left `A`, right `D` (mode **Digital**) ; composite *2D Vector* « Fleches » ; `<Gamepad>/leftStick` ; `<Gamepad>/dpad` |
| Gameplay | **Pause** | Button | `Escape`, `P`, `<Gamepad>/start` |
| Gameplay | **Restart** | Button | `R`, `<Gamepad>/select` |

> **Théorie.** Une *action* sépare l'intention (« incliner ») des touches. Plusieurs liaisons (clavier, flèches, manette) alimentent la même action : le code ne lit qu'une valeur, `tiltAction.action.ReadValue<Vector2>()`. Le mode **Digital** du composite donne (1, 1) en diagonale, pour atteindre 15° sur les deux axes en même temps. Les touches désignent un **emplacement physique** : sur AZERTY, ZQSD occupe la place de WASD.
>
> Dans l'Inspector, on glisse une action grâce au type **`InputActionReference`** (petit sous-asset « Gameplay/Tilt » qui apparaît en dépliant le fichier `.inputactions`).

---

## Étape 3 — Les PhysicsMaterials

**Dossier :** `Generated/PhysicsMaterials/` (créés par l'outil ; à la main : *Create → Physics Material*).

| Asset | Dynamic Friction | Static Friction | Bounciness | Friction Combine | Bounce Combine |
|---|---|---|---|---|---|
| `BallPhysics` | 0,18 | 0,22 | 0,35 | Average | Average |
| `WoodPhysics` | 0,30 | 0,35 | 0,25 | Average | Average |

> **Théorie.** Quand deux colliders se touchent, Unity combine leurs matériaux (ici la moyenne) : bille/bois → frottement ≈ 0,24, rebond ≈ 0,30. Un peu de frottement est **nécessaire** pour que la bille *roule* au lieu de glisser. Le rebond ne s'applique qu'au-dessus de `Physics.bounceThreshold` (2 m/s par défaut) : la bille ne sautille pas au repos.

---

## Étape 4 — Le plateau `Board` et le script `BoardTilt`

### GameObject `Board` (racine, position 0, 0, 0)

| Composant | Réglages dans l'Inspector |
|---|---|
| **Rigidbody** | Mass 1 · **Use Gravity ☐** · **Is Kinematic ☑** · Interpolate **Interpolate** · Collision Detection **Continuous Speculative** |
| **BoardTilt** (`Scripts/Gameplay/BoardTilt.cs`) | **Tilt Action** = `LabyrintheControls › Gameplay/Tilt` · Max Tilt Angle **15** · Tilt Speed **45** (°/s) · Return Speed **35** (°/s) |

### Enfants du plateau

| GameObject | Composants et valeurs |
|---|---|
| `Floor` | MeshFilter (maillage `Floor` : une case = 1,5 m, un trou rond de rayon 0,42 m dans les cases piégées) · MeshRenderer (matériau `Wood_Maple_Board` au niveau 1 ; Cast Shadows **Two Sided**) · **MeshCollider** (même maillage, Material `WoodPhysics`) |
| `Frame/Frame_North`, `Frame_South`, `Frame_East`, `Frame_West` | Cadre : épaisseur 0,7 m, de y = −0,45 à y = 0,7 · MeshRenderer `Wood_Wenge_Frame` · **BoxCollider** (Material `WoodPhysics`) |
| `Walls/Wall_01`, `Wall_02`… | Murs : épaisseur **0,16 m**, hauteur 0,55 m, longueur = nombre de cases × 1,5 m · **BoxCollider** (`WoodPhysics`) |
| `Pillars/Pillar_01`… (niv. 2 et 3) | Cylindre (échelle 0,55 × 0,32 × 0,55) · CapsuleCollider · matériau `Pillar_Brass` |

Les murs alignés sont **fusionnés** en un seul segment : moins d'objets et pas de petits à-coups quand la bille longe un mur.

### Le script `BoardTilt` (extrait commenté)

```csharp
private void FixedUpdate()
{
    Vector2 input = tiltAction.action.ReadValue<Vector2>() + simulatedInput;
    Vector2 target = TiltMath.InputToTargetAngles(input, maxTiltAngle);   // chaque axe borné à [-1 ; 1] puis × 15°
    float speed = target.sqrMagnitude < 0.0001f ? returnSpeed : tiltSpeed;
    currentAngles = TiltMath.StepTowards(currentAngles, target, speed * Time.deltaTime);
    currentAngles = TiltMath.ClampAngles(currentAngles, maxTiltAngle);      // sécurité : jamais plus de ±15°
    Quaternion tilt = Quaternion.Euler(currentAngles.x, 0f, currentAngles.y);
    body.MoveRotation(baseRotation * tilt);
}
```

> **Théorie.**
> - **Pourquoi un Rigidbody cinématique ?** Il n'est pas soumis à la gravité ni poussé par la bille, mais la physique connaît sa vitesse de rotation : quand il tourne, il **pousse** correctement la bille. Tourner seulement le `Transform` « téléporterait » le plateau à chaque image et la bille pourrait passer à travers.
> - **`MoveRotation` dans `FixedUpdate`** : la rotation est appliquée au rythme de la physique (50 fois par seconde), donc identique à 30 ou 144 images/s. Dans `FixedUpdate`, `Time.deltaTime` vaut `Time.fixedDeltaTime` (0,02 s).
> - **Angles d'Euler et Quaternion** : on *stocke* deux angles simples (x = avant/arrière, y = gauche/droite) faciles à limiter, puis on les *convertit* en `Quaternion` avec `Quaternion.Euler` pour la rotation. Un `Quaternion` évite les problèmes de blocage d'axes et se combine par multiplication (`baseRotation * tilt`).
> - **Sens** : avant (y > 0) → rotation positive autour de X (le bord éloigné descend) ; droite (x > 0) → rotation négative autour de Z (le bord droit descend).
> - **Plusieurs commandes en même temps** : l'entrée est bornée axe par axe avec `Mathf.Clamp` avant d'être multipliée par 15°, puis les angles sont bornés une seconde fois. Clavier + manette + entrée de test ne peuvent jamais dépasser 15°.

---

## Étape 5 — La bille `Ball` (prefab `Generated/Prefabs/Ball.prefab`)

| Composant | Réglages |
|---|---|
| Transform | Scale **0,6 / 0,6 / 0,6** (rayon 0,3 m) ; posée sur la case de départ |
| MeshRenderer | Matériau `Ball_Chrome` (Metallic 1, Smoothness 0,93) |
| **SphereCollider** | Radius 0,5 (× 0,6 = 0,3 m) · **Material `BallPhysics`** |
| **Rigidbody** | Mass 1 · Linear Damping 0,05 · Angular Damping 0,3 · **Use Gravity ☑** · Is Kinematic ☐ · Interpolate **Interpolate** · Collision Detection **Continuous Dynamic** |
| **BallController** | Max Speed **12** · Max Angular Speed **60** · Max Depenetration Speed **3** |
| **BallRespawn** | **Checkpoints** (tableau, voir étape 7) · **Board** = `Board` · Spawn Height 0,4 · Respawn Cooldown 0,3 |

> **Théorie.**
> - **Continuous Dynamic** : à chaque pas, la physique vérifie le trajet entier de la bille (balayage) et pas seulement sa position finale. Sans cela, une bille rapide pourrait se retrouver de l'autre côté d'un mur fin entre deux pas (« tunneling »).
> - `maxAngularVelocity` vaut 7 rad/s par défaut dans Unity : une petite bille ne pourrait pas rouler vite (elle glisserait). `BallController.Awake()` le monte à 60. `maxLinearVelocity` (12 m/s) est un garde-fou supplémentaire contre la traversée des murs. Ces valeurs n'apparaissent pas dans l'Inspector du Rigidbody, c'est pourquoi elles sont réglées par code.
> - **Interpolate** : le rendu lisse la position entre deux pas physiques (pas de saccades à 144 images/s).

---

## Étape 6 — Les trous et la zone de chute

### `Holes/Hole_01`, `Hole_02`… (enfants du plateau, au centre de la case)

| Composant | Réglages |
|---|---|
| **BoxCollider** | **Is Trigger ☑** · Center (0 ; −0,95 ; 0) · Size (1 ; 0,4 ; 1) → **sous** le trou |
| **HoleTrigger** | (aucun champ) |
| Enfant `Pit` | Puits noir (cylindre ouvert, profondeur 1,1 m, matériau `Hole_Pit`), sans collider |
| Enfant `Rim` | Anneau sombre autour du trou (`Hole_Rim`) pour bien le repérer |

### `FallZone` (racine, sous la table)

BoxCollider **Is Trigger** de 120 × 2 × 120 + **HoleTrigger** : si la bille saute par-dessus le cadre, elle est quand même replacée.

```csharp
private void OnTriggerEnter(Collider other)
{
    Rigidbody body = other.attachedRigidbody;
    if (body != null && body.TryGetComponent(out BallRespawn respawn))
        respawn.Respawn();
}
```

> **Théorie — triggers.** `OnTriggerEnter` est appelé quand un collider entre dans un collider *Is Trigger*, à condition qu'au moins l'un des deux ait un Rigidbody (ici la bille). Le trigger ne bloque rien : la bille tombe dans le puits, traverse la zone, et c'est à ce moment qu'elle est replacée. On reconnaît la bille par son composant (`TryGetComponent`), sans tag ni recherche dans la scène.

---

## Étape 7 — Les checkpoints et `BallRespawn`

### `Checkpoints/Start` et `Checkpoints/Checkpoint_1`, `Checkpoint_2`…

| GameObject | Composants |
|---|---|
| `Start` | Transform seul (point de départ) + enfants `Marker` (anneau blanc) et `Label` (texte 3D « DÉPART ») |
| `Checkpoint_N` | **BoxCollider Is Trigger** (Center 0 ; 0,4 ; 0 · Size 1,125 ; 0,8 ; 1,125) · **Checkpoint** : Index **N**, Indicator = `Marker` (MeshRenderer), Active Material = `Checkpoint_Active`, Pulse Duration 0,5 · enfants `Marker` (disque bleu) et `Label` (numéro) |

### Le tableau de `BallRespawn` (objet `Ball`)

| Élément | Transform |
|---|---|
| Checkpoints[0] | `Board/Checkpoints/Start` |
| Checkpoints[1] | `Board/Checkpoints/Checkpoint_1` |
| Checkpoints[2] | `Board/Checkpoints/Checkpoint_2` |
| … | … |

**Relier à la main :** sélectionner `Ball` → dans *Ball Respawn*, régler *Checkpoints* à la bonne taille → glisser chaque Transform depuis la Hierarchy dans sa case → glisser `Board` dans le champ *Board*.

```csharp
public void Respawn()
{
    board.ResetTilt();                                   // plateau remis à plat
    int index = progress.LastReachedIndex;               // DERNIER checkpoint franchi
    ball.TeleportTo(checkpoints[index].position + board.transform.up * spawnHeight);
    Respawned?.Invoke(index);                            // événement : LevelManager compte la chute, LevelUI affiche
}
```

> **Théorie.** La règle « quel est le dernier checkpoint ? » est dans la classe C# simple `CheckpointProgress` : `Reach(index)` ne fait avancer la progression que si l'index est plus grand. Repasser sur le checkpoint 1 après le 2 ne fait donc pas reculer. Les checkpoints sont des **enfants du plateau** : leur position suit l'inclinaison. On remet le plateau à plat **avant** de lire la position, pour que la bille ne retombe pas aussitôt dans le même trou.

---

## Étape 8 — L'arrivée `Goal`

| Composant | Réglages |
|---|---|
| **BoxCollider** | Is Trigger ☑ · Center (0 ; 0,4 ; 0) · Size (0,9 ; 0,8 ; 0,9) |
| **GoalTrigger** | Celebration = enfant `Confetti` (Particle System) |
| Enfants | `Marker` (disque doré lumineux), `Label` (« ARRIVÉE »), `Glow` (Point Light dorée, Range 3), `Confetti` (Particle System : Play On Awake ☐, Looping ☐, rafale de 150 particules) |

`GoalTrigger` déclenche l'événement `GoalReached` **une seule fois** ; c'est `LevelManager` qui décide de la suite.

---

## Étape 9 — Chronomètre et chef d'orchestre du niveau

### `GameTimer`

Composant **GameTimer** seul. `Elapsed += Time.deltaTime` dans `Update()` quand il tourne.

> **Théorie.** Pendant la pause, `Time.timeScale = 0` donc `Time.deltaTime = 0` : le chronomètre s'arrête tout seul, sans code spécial.

### `LevelManager`

| Champ | Valeur (niveau 1) |
|---|---|
| Level Number | 1 |
| Level Title | Premiers pas |
| Board | `Board` (BoardTilt) |
| Ball | `Ball` (BallController) |
| Respawn | `Ball` (BallRespawn) |
| Timer | `GameTimer` |
| Goal | `Board/Goal` (GoalTrigger) |
| Restart Action | `LabyrintheControls › Gameplay/Restart` |
| Countdown Seconds | 3 |

Déroulement (coroutine `CountdownRoutine`) : plateau bloqué et bille gelée → « 3, 2, 1 » → « Partez ! » → plateau débloqué, bille relâchée, chronomètre lancé. À l'arrivée : chronomètre arrêté, bille gelée, puis `GameManager.CompleteLevel(niveau, temps, chutes)` et événement `LevelCompleted`.

### `Audio`

AudioSource (Play On Awake ☐, Spatial Blend 0) + **SfxPlayer** : Level, Respawn (Ball), Goal + les sons `Sfx_Beep`, `Sfx_Go`, `Sfx_Checkpoint`, `Sfx_Fall`, `Sfx_Goal`. Il s'abonne aux événements : aucun autre script ne l'appelle.

---

## Étape 10 — Le `GameManager` persistant (prefab `Generated/Prefabs/GameManager.prefab`)

| GameObject | Composants et valeurs |
|---|---|
| `GameManager` | **GameManager** : Main Menu Build Index 0 · First Level Build Index 1 · Level Count 3 · End Screen Build Index 4 · Fader = `Fader` · Fade Duration 0,4 — **FrameRateTester** |
| `GameManager/Fader` | Canvas (Screen Space – Overlay, Sort Order **1000**) · Canvas Scaler · Graphic Raycaster · **CanvasGroup** · **ScreenFader** |
| `GameManager/Fader/Black` | Image noire étirée sur tout l'écran |

Le prefab est posé **dans chaque scène** (on peut ainsi lancer n'importe quelle scène directement).

```csharp
private void Awake()
{
    if (Instance != null && Instance != this) { Destroy(gameObject); return; }  // un seul GameManager
    Instance = this;
    DontDestroyOnLoad(gameObject);                                               // survit aux changements de scène
    bestTimes = new BestTimeBook(new PlayerPrefsBestTimeStorage());
    SceneManager.sceneLoaded += OnSceneLoaded;
}
```

> **Théorie.**
> - **Singleton** : `Instance` est `static`, donc partagée par tous. Le premier GameManager s'enregistre ; ceux des scènes suivantes voient qu'il en existe déjà un et se détruisent. Après les niveaux 1, 2, 3 puis 1, il n'y en a toujours qu'un (test 5).
> - **`DontDestroyOnLoad`** déplace l'objet dans une scène spéciale qui n'est jamais déchargée : les records et les temps de la partie sont conservés.
> - **`[DefaultExecutionOrder(-1000)]`** fait passer son `Awake` avant celui des autres scripts.
> - **`SceneManager`** : `LoadNextLevel()` charge `buildIndex + 1`, c'est-à-dire **la scène suivante de la liste des Build Profiles** ; après Level3, c'est l'écran de fin.
> - **`PlayerPrefs`** : une clé par niveau (`Labyrinthe.BestTime.Level1`, `…Level2`, `…Level3`). `PlayerPrefs.Save()` écrit tout de suite sur le disque (registre sous Windows) : le record survit à la fermeture du jeu (test 9).
> - **Règle du record** (`BestTimeBook.Submit`) : enregistré seulement s'il n'y a pas de record ou si le nouveau temps est **strictement** plus court (test 8).
> - Le fondu (`ScreenFader`) utilise `Time.unscaledDeltaTime` : il fonctionne même si le jeu est en pause.

### Build Profiles

*File → Build Profiles → Scene List* (rempli par l'outil) :

| Index | Scène |
|---|---|
| 0 | `Scenes/MainMenu` |
| 1 | `Scenes/Level1` |
| 2 | `Scenes/Level2` |
| 3 | `Scenes/Level3` |
| 4 | `Scenes/EndScreen` |

---

## Étape 11 — L'interface du niveau (TextMeshPro)

### `EventSystem`

EventSystem + **Input System UI Input Module** (ses actions par défaut sont attribuées automatiquement au démarrage). Ne pas utiliser l'ancien *Standalone Input Module*.

### `UI` (Canvas)

Canvas : Screen Space – Overlay, Sort Order 10 · **Canvas Scaler** : *Scale With Screen Size*, 1920 × 1080, Match 0,5 · Graphic Raycaster.

### `UI/HUD` — script **LevelUI**

| Élément (Hierarchy) | Contenu | Champ de LevelUI |
|---|---|---|
| `LevelCard/LevelLabel` | « NIVEAU 1 » | Level Label Text |
| `LevelCard/LevelTitle` | « Premiers pas » | Level Title Text |
| `TimerCard/Timer` | « 00:12.34 » (chiffres à chasse fixe `<mspace>`) | Timer Text |
| `TimerCard/BestTime` | « Record 00:45.10 » | Best Time Text |
| `StatsCard/Stat_CHUTES/Value` | nombre de chutes | Falls Text |
| `StatsCard/Stat_CHECKPOINTS/Value` | « 1 / 2 » | Checkpoint Text |
| `ControlsCard/Controls` | rappel des commandes | Controls Text |
| `Message/MessageText` + CanvasGroup de `Message` | « 3 », « Partez ! », « Checkpoint 1 ! » | Message Text, Message Group |
| `PauseButton` | bouton « II » pour la souris | (champ *Hud Pause Button* de PauseMenu) |

Champ **Level** = `LevelManager`. LevelUI s'abonne aux événements `CountdownTick`, `FallsChanged`, `LevelCompleted`, `CheckpointReached`, `Respawned` dans `OnEnable` et se désabonne dans `OnDisable`.

### `UI/PauseMenu` — **CanvasGroup + UIPanel + PauseMenu**

Enfants : `Dim` (fond assombri), `Card` avec `Title` « Pause », `ResumeButton`, `RestartButton`, `MainMenuButton`, `QuitButton`.

| Champ de PauseMenu | Référence |
|---|---|
| Level | `LevelManager` |
| Panel | `UI/PauseMenu` (UIPanel) |
| Pause Action | `LabyrintheControls › Gameplay/Pause` |
| Resume / Restart / Main Menu / Quit Button | les 4 boutons de la carte |
| Hud Pause Button | `UI/HUD/PauseButton` |

```csharp
public void Pause()  { IsPaused = true;  Time.timeScale = 0f; panel.Show(); }
public void Resume() { IsPaused = false; Time.timeScale = 1f; panel.Hide(); }
```

> **Théorie — `Time.timeScale = 0`.** `FixedUpdate` n'est plus appelé (la physique et la bille sont figées), `Time.deltaTime` vaut 0 (le chronomètre et `WaitForSeconds` s'arrêtent). L'interface continue de s'animer car elle utilise `Time.unscaledDeltaTime` et `WaitForSecondsRealtime`. Le GameManager remet `timeScale` à 1 à chaque chargement de scène, pour ne jamais rester bloqué.
>
> Les boutons sont reliés **par code** (`button.onClick.AddListener(Resume)`) : on lit dans le script ce que fait chaque bouton.

### `UI/VictoryPanel` — **CanvasGroup + UIPanel + VictoryPanel**

Titre, badge `RecordBadge` « NOUVEAU RECORD ! », lignes *Temps*, *Meilleur temps*, *Chutes*, boutons `ContinueButton` (« Niveau suivant » / « Voir le bilan »), `ReplayButton`, `MainMenuButton`, texte de suite automatique (8 s). Champ **Level** = `LevelManager` : le panneau s'affiche sur l'événement `LevelCompleted`.

---

## Étape 12 — Menu principal et écran de fin

### Scène `MainMenu`

- Décor : plateau du niveau 1 (sans gameplay) qui oscille doucement (**MenuBackdrop**), table, lumière, caméra décalée.
- `GameManager` (prefab), `EventSystem`.
- `UI` (Canvas) + script **MainMenu** : Play Button (`Jouer` → `StartNewRun()` = niveau 1), Level Buttons [3] (une ligne par niveau, avec son record), Reset Records Button + Label (double clic de confirmation), Quit Button, Level Best Texts [3], Total Best Text. Carte des commandes en bas à droite.

### Scène `EndScreen`

Décor du niveau 3 + carte « Félicitations ! » + script **EndScreen** : tableau *Cette partie / Record* pour chaque niveau, total, nombre de chutes, boutons *Rejouer depuis le niveau 1*, *Menu principal*, *Quitter*.

---

## Étape 13 — Rendu visuel

| Élément | Réglages |
|---|---|
| Bois | Textures `Wood_*_Albedo` + `Wood_*_Normal` (Texture Type **Normal map**), UV à l'échelle du monde (pas d'étirement) ; un bois différent par niveau |
| `Main Camera` | Field of View 40 · rotation X **55°** (vue de dessus légèrement inclinée) · Clear Flags Solid Color · cadrage calculé sur la taille du plateau · **CameraIntro** (arrivée en douceur, 1,6 s) |
| `Directional Light` | Rotation (52 ; −32 ; 0) · Shadow Type **Soft Shadows** · Strength 0,85 |
| Lumière ambiante | *Window → Rendering → Lighting → Environment* : Source **Gradient** (ciel / horizon / sol) |
| `Reflection Probe` | Type **Realtime** · Refresh Mode **On Awake** · Time Slicing **No time slicing** · Resolution 256 → la bille chromée reflète le plateau |
| `Global Volume` (URP) | Bloom 0,55 (seuil 1) · Tonemapping ACES · Vignette 0,28 · Color Adjustments (contraste +12) ; caméra : *Post Processing* ☑, anti-aliasing SMAA |
| Animations | fondu entre scènes, panneaux qui apparaissent en zoomant, boutons qui grossissent au survol, compte à rebours, checkpoints qui pulsent, confettis à l'arrivée |

---

## Étape 14 — Les trois labyrinthes

Les parcours sont dessinés en caractères dans `Editor/MazeLayouts.cs` :

```
+--+--+--+--+--+--+--+
|  |               G |      S départ, G arrivée, O trou,
+  +  +--+--+--+--+  +      P pilier, 1..9 checkpoints,
|  |2 |           |  |      « -- » et « | » : murs
...
|S                 O |
+--+--+--+--+--+--+--+
```

- **Niveau 1 (facile)** : un long serpentin ; les trous sont placés *dans le prolongement des virages* : si la bille va trop vite et ne tourne pas, elle tombe.
- **Niveau 2 (intermédiaire)** : départ en bas à droite, une salle ouverte avec un pilier et des trous à contourner, davantage d'impasses.
- **Niveau 3 (difficile)** : trois salles piégées, 16 trous, piliers, parcours de 40 cases.

`MazeData.SolutionLength()` cherche le plus court chemin (parcours en largeur) Départ → checkpoint 1 → … → Arrivée en évitant trous et piliers. Le test `MazeLayoutTests` et le menu `Labyrinthe → 3. Vérifier les labyrinthes` garantissent que chaque niveau est jouable et que la difficulté augmente. Pour modifier un niveau : éditer le dessin, vérifier, puis reconstruire.

---

## Étape 15 — Tester

Voir **TESTS.md** : 9 tests obligatoires (automatiques EditMode / PlayMode + procédure manuelle) et feuille de résultats à remplir.

---

## Récapitulatif des scripts

| Script | Rôle unique |
|---|---|
| `TiltMath` | Calcul et limite des angles (C# simple) |
| `BestTimeBook` + stockages | Règle et sauvegarde des records (C# simple + PlayerPrefs) |
| `CheckpointProgress` | Dernier checkpoint franchi (C# simple) |
| `TimeFormatter` | Affichage `mm:ss.cc` |
| `BoardTilt` | Lire Tilt et incliner le plateau (±15°) |
| `BallController` | Réglages physiques de la bille, geler / relâcher / téléporter |
| `BallRespawn` | Replacer la bille au dernier checkpoint |
| `HoleTrigger` | Détecter la chute |
| `Checkpoint` | Signaler le passage + apparence |
| `GoalTrigger` | Signaler l'arrivée |
| `GameTimer` | Chronomètre |
| `LevelManager` | Déroulement d'un niveau (compte à rebours, chutes, fin) |
| `GameManager` | Singleton persistant : progression, records, scènes |
| `ScreenFader` | Fondu entre les scènes |
| `FrameRateTester` | Outil : 30 / 144 images/s |
| `CameraIntro` | Animation d'arrivée de la caméra |
| `SfxPlayer` | Sons, à l'écoute des événements |
| `LevelUI` | HUD |
| `PauseMenu` | Pause (`Time.timeScale`) |
| `VictoryPanel` | Écran de victoire |
| `MainMenu` | Menu principal |
| `EndScreen` | Écran de fin |
| `UIPanel`, `ButtonFeedback`, `MenuBackdrop` | Animations d'interface et décor |
