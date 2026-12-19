using Labyrinthe.Gameplay;
using Labyrinthe.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static Labyrinthe.EditorTools.UIKit;

namespace Labyrinthe.EditorTools
{
    /// <summary>
    /// Construit les écrans de l'interface et relie leurs références (comme on le ferait
    /// en glissant les objets dans l'Inspector).
    /// </summary>
    internal static class UIScreens
    {
        private static readonly Vector2 TopLeft = new Vector2(0f, 1f);
        private static readonly Vector2 TopRight = new Vector2(1f, 1f);
        private static readonly Vector2 TopCenter = new Vector2(0.5f, 1f);
        private static readonly Vector2 BottomCenter = new Vector2(0.5f, 0f);
        private static readonly Vector2 Center = new Vector2(0.5f, 0.5f);

        // ================================================================== Niveau

        /// <summary>Canvas « UI » d'un niveau : HUD, écran de victoire, menu Pause.</summary>
        public static void BuildLevelUI(LevelManager level, AssetLibrary lib)
        {
            Canvas canvas = MakeCanvas("UI", 10);
            Transform root = canvas.transform;

            LevelUI hud = BuildHud(root, level, out Button hudPauseButton);
            BuildVictory(root, level);
            BuildPause(root, level, lib, hudPauseButton);
        }

        private static LevelUI BuildHud(Transform root, LevelManager level, out Button hudPauseButton)
        {
            RectTransform hudRoot = Node("HUD", root);
            Stretch(hudRoot);

            // --- Carte niveau (haut gauche) ---
            Image levelCard = Panel("LevelCard", hudRoot, Card);
            Place(levelCard.rectTransform, TopLeft, TopLeft, new Vector2(36f, -32f), new Vector2(500f, 112f));
            TextMeshProUGUI levelLabel = MakeText("LevelLabel", levelCard.transform, "NIVEAU 1", 22f, Accent, TextAlignmentOptions.TopLeft, FontStyles.Bold);
            levelLabel.characterSpacing = 6f;
            Stretch(levelLabel.rectTransform, 26f, 20f, 18f, 0f);
            TextMeshProUGUI levelTitle = MakeText("LevelTitle", levelCard.transform, "Titre", 38f, TextMain, TextAlignmentOptions.BottomLeft, FontStyles.Bold);
            Stretch(levelTitle.rectTransform, 26f, 20f, 0f, 16f);
            // Un titre long (« Le Sentier du Merisier ») reste sur UNE ligne : la taille du texte
            // diminue au besoin au lieu de passer à la ligne et de recouvrir « NIVEAU 2 ».
            levelTitle.textWrappingMode = TextWrappingModes.NoWrap;
            levelTitle.enableAutoSizing = true;
            levelTitle.fontSizeMin = 24f;
            levelTitle.fontSizeMax = 38f;

            // --- Chronomètre (haut centre) ---
            Image timerCard = Panel("TimerCard", hudRoot, Card);
            Place(timerCard.rectTransform, TopCenter, TopCenter, new Vector2(0f, -26f), new Vector2(380f, 150f));
            TextMeshProUGUI timerLabel = MakeText("TimerLabel", timerCard.transform, "TEMPS", 20f, TextMuted, TextAlignmentOptions.Top, FontStyles.Bold);
            timerLabel.characterSpacing = 8f;
            Stretch(timerLabel.rectTransform, 0f, 0f, 14f, 0f);
            TextMeshProUGUI timer = MakeText("Timer", timerCard.transform, "00:00.00", 62f, TextMain, TextAlignmentOptions.Center, FontStyles.Bold);
            Stretch(timer.rectTransform, 0f, 0f, 22f, 26f);
            TextMeshProUGUI best = MakeText("BestTime", timerCard.transform, "Record  --:--.--", 22f, Gold, TextAlignmentOptions.Bottom);
            Stretch(best.rectTransform, 0f, 0f, 0f, 14f);

            // --- Statistiques (haut droite) ---
            Image statsCard = Panel("StatsCard", hudRoot, Card);
            Place(statsCard.rectTransform, TopRight, TopRight, new Vector2(-36f, -32f), new Vector2(360f, 112f));
            HStack(statsCard.gameObject, 0f, 14);
            TextMeshProUGUI falls = StatBlock(statsCard.transform, "CHUTES", "0");
            TextMeshProUGUI checkpoints = StatBlock(statsCard.transform, "CHECKPOINTS", "0 / 0");

            // --- Bouton pause pour la souris ---
            hudPauseButton = MakeButton("PauseButton", hudRoot, "II", ButtonStyle.Ghost, out TextMeshProUGUI pauseLabel, 64f);
            Place((RectTransform)hudPauseButton.transform, TopRight, TopRight, new Vector2(-412f, -56f), new Vector2(64f, 64f));
            pauseLabel.fontSize = 26f;

            // --- Rappel des commandes (bas) ---
            Image controlsCard = Panel("ControlsCard", hudRoot, new Color(0.05f, 0.06f, 0.09f, 0.72f));
            Place(controlsCard.rectTransform, BottomCenter, BottomCenter, new Vector2(0f, 24f), new Vector2(1480f, 52f));
            TextMeshProUGUI controls = MakeText("Controls", controlsCard.transform, "", 22f, TextMuted);
            Stretch(controls.rectTransform, 20f, 20f, 0f, 0f);

            // --- Message central (compte à rebours, checkpoints) ---
            RectTransform messageRoot = Node("Message", hudRoot);
            Place(messageRoot, Center, Center, new Vector2(0f, 120f), new Vector2(1300f, 260f));
            var messageGroup = messageRoot.gameObject.AddComponent<CanvasGroup>();
            messageGroup.alpha = 0f;
            messageGroup.blocksRaycasts = false;
            messageGroup.interactable = false;
            if (SoftCircle != null)
            {
                Image glow = Panel("Glow", messageRoot, new Color(0f, 0f, 0f, 0.45f), false);
                glow.sprite = SoftCircle;
                glow.raycastTarget = false;
                Place(glow.rectTransform, Center, Center, Vector2.zero, new Vector2(1100f, 300f));
            }
            TextMeshProUGUI message = MakeText("MessageText", messageRoot, "3", 150f, TextMain, TextAlignmentOptions.Center, FontStyles.Bold);
            Stretch(message.rectTransform);

            var hud = hudRoot.gameObject.AddComponent<LevelUI>();
            Inspect.Ref(hud, "level", level);
            Inspect.Ref(hud, "levelLabelText", levelLabel);
            Inspect.Ref(hud, "levelTitleText", levelTitle);
            Inspect.Ref(hud, "timerText", timer);
            Inspect.Ref(hud, "bestTimeText", best);
            Inspect.Ref(hud, "fallsText", falls);
            Inspect.Ref(hud, "checkpointText", checkpoints);
            Inspect.Ref(hud, "controlsText", controls);
            Inspect.Ref(hud, "messageText", message);
            Inspect.Ref(hud, "messageGroup", messageGroup);
            return hud;
        }

        private static TextMeshProUGUI StatBlock(Transform parent, string label, string value)
        {
            RectTransform block = Node($"Stat_{label}", parent);
            TextMeshProUGUI l = MakeText("Label", block, label, 18f, TextMuted, TextAlignmentOptions.Top, FontStyles.Bold);
            l.characterSpacing = 5f;
            Stretch(l.rectTransform, 0f, 0f, 10f, 0f);
            TextMeshProUGUI v = MakeText("Value", block, value, 44f, TextMain, TextAlignmentOptions.Bottom, FontStyles.Bold);
            Stretch(v.rectTransform, 0f, 0f, 0f, 6f);
            return v;
        }

        private static void BuildVictory(Transform root, LevelManager level)
        {
            UIPanel panel = Modal("VictoryPanel", root, new Vector2(640f, 660f), out RectTransform card);
            VStack(card.gameObject, 16f, 40, TextAnchor.UpperCenter);

            TextMeshProUGUI title = MakeText("Title", card, "Niveau terminé !", 46f, TextMain, TextAlignmentOptions.Center, FontStyles.Bold);
            Size(title, -1f, 64f);
            // « Dernier niveau terminé ! » est plus long : il reste sur une ligne en réduisant un peu la taille.
            title.textWrappingMode = TextWrappingModes.NoWrap;
            title.enableAutoSizing = true;
            title.fontSizeMin = 30f;
            title.fontSizeMax = 46f;

            Image badge = Panel("RecordBadge", card, Gold);
            Size(badge, -1f, 46f);
            TextMeshProUGUI badgeText = MakeText("Text", badge.transform, "NOUVEAU RECORD !", 24f, AccentText, TextAlignmentOptions.Center, FontStyles.Bold);
            badgeText.characterSpacing = 6f;
            Stretch(badgeText.rectTransform);

            TextMeshProUGUI time = StatRow(card, "Temps", "00:00.00", TextMain, 58f);
            TextMeshProUGUI bestTime = StatRow(card, "Meilleur temps", "00:00.00", Gold, 58f);
            TextMeshProUGUI falls = StatRow(card, "Chutes", "0", TextMain, 58f);

            RectTransform spacer = Node("Spacer", card);
            Size(spacer, -1f, 6f);

            Button continueButton = MakeButton("ContinueButton", card, "Niveau suivant", ButtonStyle.Primary, out TextMeshProUGUI continueLabel, 70f);
            RectTransform row = Node("SecondaryButtons", card);
            Size(row, -1f, 60f);
            HStack(row.gameObject, 14f, 0);
            Button replay = MakeButton("ReplayButton", row, "Rejouer", ButtonStyle.Secondary, out _, 60f);
            Button menu = MakeButton("MainMenuButton", row, "Menu", ButtonStyle.Secondary, out _, 60f);

            TextMeshProUGUI auto = MakeText("AutoContinue", card, "", 20f, TextMuted);
            Size(auto, -1f, 30f);

            var victory = panel.gameObject.AddComponent<VictoryPanel>();
            Inspect.Ref(victory, "level", level);
            Inspect.Ref(victory, "panel", panel);
            Inspect.Ref(victory, "titleText", title);
            Inspect.Ref(victory, "timeText", time);
            Inspect.Ref(victory, "bestTimeText", bestTime);
            Inspect.Ref(victory, "fallsText", falls);
            Inspect.Ref(victory, "recordBadge", badge.gameObject);
            Inspect.Ref(victory, "autoContinueText", auto);
            Inspect.Ref(victory, "continueButton", continueButton);
            Inspect.Ref(victory, "continueButtonLabel", continueLabel);
            Inspect.Ref(victory, "replayButton", replay);
            Inspect.Ref(victory, "mainMenuButton", menu);
            Inspect.Float(victory, "autoContinueSeconds", 8f);
        }

        private static void BuildPause(Transform root, LevelManager level, AssetLibrary lib, Button hudPauseButton)
        {
            UIPanel panel = Modal("PauseMenu", root, new Vector2(520f, 600f), out RectTransform card);
            VStack(card.gameObject, 16f, 44, TextAnchor.UpperCenter);

            TextMeshProUGUI title = MakeText("Title", card, "Pause", 56f, TextMain, TextAlignmentOptions.Center, FontStyles.Bold);
            Size(title, -1f, 70f);
            TextMeshProUGUI subtitle = MakeText("Subtitle", card, "La bille et le chronomètre sont figés", 22f, TextMuted);
            Size(subtitle, -1f, 34f);
            RectTransform spacer = Node("Spacer", card);
            Size(spacer, -1f, 10f);

            Button resume = MakeButton("ResumeButton", card, "Reprendre", ButtonStyle.Primary, out _, 68f);
            Button restart = MakeButton("RestartButton", card, "Recommencer", ButtonStyle.Secondary, out _, 62f);
            Button menu = MakeButton("MainMenuButton", card, "Menu principal", ButtonStyle.Secondary, out _, 62f);
            Button quit = MakeButton("QuitButton", card, "Quitter le jeu", ButtonStyle.Danger, out _, 62f);

            var pause = panel.gameObject.AddComponent<PauseMenu>();
            Inspect.Ref(pause, "level", level);
            Inspect.Ref(pause, "panel", panel);
            Inspect.Ref(pause, "pauseAction", lib.Pause);
            Inspect.Ref(pause, "resumeButton", resume);
            Inspect.Ref(pause, "restartButton", restart);
            Inspect.Ref(pause, "mainMenuButton", menu);
            Inspect.Ref(pause, "quitButton", quit);
            Inspect.Ref(pause, "hudPauseButton", hudPauseButton);
        }

        // ================================================================== Menu principal

        public static void BuildMainMenuUI(AssetLibrary lib)
        {
            Canvas canvas = MakeCanvas("UI", 10);
            Transform root = canvas.transform;

            // Dégradé sombre à gauche pour la lisibilité.
            Image shade = Panel("LeftShade", root, new Color(0.02f, 0.03f, 0.05f, 0.55f), false);
            shade.rectTransform.anchorMin = Vector2.zero;
            shade.rectTransform.anchorMax = new Vector2(0.48f, 1f);
            shade.rectTransform.offsetMin = Vector2.zero;
            shade.rectTransform.offsetMax = Vector2.zero;

            // --- Titre ---
            TextMeshProUGUI kicker = MakeText("Kicker", root, "PROJET UNITY · MASTER IDMS", 22f, Accent, TextAlignmentOptions.Left, FontStyles.Bold);
            kicker.characterSpacing = 8f;
            Place(kicker.rectTransform, TopLeft, TopLeft, new Vector2(110f, -80f), new Vector2(800f, 34f));
            TextMeshProUGUI title = MakeText("Title", root, "Labyrinthe\nà bascule", 96f, TextMain, TextAlignmentOptions.TopLeft, FontStyles.Bold);
            title.lineSpacing = -18f;
            Place(title.rectTransform, TopLeft, TopLeft, new Vector2(104f, -115f), new Vector2(820f, 225f));
            TextMeshProUGUI tagline = MakeText("Tagline", root, "Inclinez le plateau, évitez les trous et guidez la bille jusqu'à l'arrivée.", 26f, TextMuted, TextAlignmentOptions.TopLeft);
            Place(tagline.rectTransform, TopLeft, TopLeft, new Vector2(110f, -345f), new Vector2(720f, 72f));

            // --- Boutons principaux ---
            RectTransform buttons = Node("Buttons", root);
            Place(buttons, TopLeft, TopLeft, new Vector2(110f, -445f), new Vector2(420f, 212f));
            VStack(buttons.gameObject, 14f, 0, TextAnchor.UpperLeft);
            Button play = MakeButton("PlayButton", buttons, "Jouer", ButtonStyle.Primary, out _, 72f);
            Button reset = MakeButton("ResetRecordsButton", buttons, "Effacer les records", ButtonStyle.Ghost, out TextMeshProUGUI resetLabel, 56f);
            Button quit = MakeButton("QuitButton", buttons, "Quitter", ButtonStyle.Secondary, out _, 56f);

            // --- Carte « Niveaux » ---
            Image levels = Panel("LevelsCard", root, Card);
            Place(levels.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(110f, 40f), new Vector2(720f, 340f));
            VStack(levels.gameObject, 10f, 26, TextAnchor.UpperCenter);
            TextMeshProUGUI levelsTitle = MakeText("Title", levels.transform, "NIVEAUX · MEILLEURS TEMPS", 20f, TextMuted, TextAlignmentOptions.Left, FontStyles.Bold);
            levelsTitle.characterSpacing = 6f;
            Size(levelsTitle, -1f, 30f);

            var levelButtons = new Button[3];
            var bestTexts = new TextMeshProUGUI[3];
            LevelDefinition[] defs = MazeLayouts.All;
            for (int i = 0; i < defs.Length; i++)
            {
                levelButtons[i] = MakeButton($"Level{i + 1}Button", levels.transform, "", ButtonStyle.Ghost, out TextMeshProUGUI label, 58f);
                label.text = $"<color=#FDBA45>{i + 1}</color>   {defs[i].Title}  <size=20><color=#A8B8CC>{defs[i].Difficulty}</color></size>";
                label.alignment = TextAlignmentOptions.Left;
                label.fontStyle = FontStyles.Normal;
                label.fontSize = 27f;
                bestTexts[i] = MakeText("Best", levelButtons[i].transform, "--:--.--", 28f, Gold, TextAlignmentOptions.Right, FontStyles.Bold);
                Stretch(bestTexts[i].rectTransform, 20f, 22f, 0f, 0f);
            }

            RectTransform totalRow = Node("TotalRow", levels.transform);
            Size(totalRow, -1f, 40f);
            TextMeshProUGUI totalLabel = MakeText("Label", totalRow, "Total des records", 22f, TextMuted, TextAlignmentOptions.Left);
            Stretch(totalLabel.rectTransform, 18f, 22f, 0f, 0f);
            TextMeshProUGUI total = MakeText("Value", totalRow, "--:--.--", 26f, TextMain, TextAlignmentOptions.Right, FontStyles.Bold);
            Stretch(total.rectTransform, 18f, 22f, 0f, 0f);

            // --- Commandes (bas droite) ---
            Image help = Panel("ControlsCard", root, new Color(0.05f, 0.06f, 0.09f, 0.78f));
            Place(help.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-60f, 70f), new Vector2(560f, 214f));
            TextMeshProUGUI helpText = MakeText("Text", help.transform,
                "<b><color=#FDBA45>COMMANDES</color></b>\n" +
                "<b>ZQSD</b> (AZERTY) / <b>WASD</b> / <b>Flèches</b> : incliner\n" +
                "<b>Stick gauche</b> ou croix : incliner (manette)\n" +
                "<b>Échap</b> / <b>P</b> / <b>Start</b> : pause\n" +
                "<b>R</b> / <b>Select</b> : recommencer le niveau",
                23f, TextMain, TextAlignmentOptions.TopLeft);
            helpText.lineSpacing = 12f;
            Stretch(helpText.rectTransform, 28f, 24f, 24f, 18f);

            var menu = canvas.gameObject.AddComponent<MainMenu>();
            Inspect.Ref(menu, "playButton", play);
            Inspect.Refs(menu, "levelButtons", levelButtons);
            Inspect.Ref(menu, "resetRecordsButton", reset);
            Inspect.Ref(menu, "resetRecordsLabel", resetLabel);
            Inspect.Ref(menu, "quitButton", quit);
            Inspect.Refs(menu, "levelBestTexts", bestTexts);
            Inspect.Ref(menu, "totalBestText", total);
        }

        // ================================================================== Écran de fin

        public static void BuildEndScreenUI(AssetLibrary lib)
        {
            Canvas canvas = MakeCanvas("UI", 10);
            Transform root = canvas.transform;

            Image dim = Panel("Dim", root, new Color(0.02f, 0.03f, 0.05f, 0.45f), false);
            Stretch(dim.rectTransform);

            Image card = Panel("Card", root, Card);
            Place(card.rectTransform, Center, Center, Vector2.zero, new Vector2(860f, 820f));
            VStack(card.gameObject, 14f, 46, TextAnchor.UpperCenter);

            TextMeshProUGUI kicker = MakeText("Kicker", card.transform, "LES TROIS LABYRINTHES SONT TERMINÉS", 20f, Accent, TextAlignmentOptions.Center, FontStyles.Bold);
            kicker.characterSpacing = 6f;
            Size(kicker, -1f, 30f);
            TextMeshProUGUI title = MakeText("Title", card.transform, "Félicitations !", 72f, TextMain, TextAlignmentOptions.Center, FontStyles.Bold);
            Size(title, -1f, 90f);
            TextMeshProUGUI summary = MakeText("Summary", card.transform, "", 24f, TextMuted);
            Size(summary, -1f, 64f);

            // En-tête du tableau
            RectTransform header = TableRow(card.transform, "Header", "NIVEAU", "CETTE PARTIE", "RECORD", TextMuted, 20f, out _, out _);
            Size(header, -1f, 36f);

            var runTexts = new TextMeshProUGUI[3];
            var bestTexts = new TextMeshProUGUI[3];
            LevelDefinition[] defs = MazeLayouts.All;
            for (int i = 0; i < defs.Length; i++)
            {
                Image rowBg = Panel($"Row_Level{i + 1}", card.transform, new Color(1f, 1f, 1f, 0.05f));
                Size(rowBg, -1f, 60f);
                FillRow(rowBg.transform, $"{i + 1}. {defs[i].Title}", "--:--.--", "--:--.--", TextMain, 26f, out runTexts[i], out bestTexts[i]);
            }
            Image totalBg = Panel("Row_Total", card.transform, new Color(0.99f, 0.73f, 0.27f, 0.14f));
            Size(totalBg, -1f, 64f);
            FillRow(totalBg.transform, "Total", "--:--.--", "--:--.--", Gold, 28f, out TextMeshProUGUI totalRun, out TextMeshProUGUI totalBest);

            RectTransform spacer = Node("Spacer", card.transform);
            Size(spacer, -1f, 8f);
            Button replay = MakeButton("ReplayButton", card.transform, "Rejouer depuis le niveau 1", ButtonStyle.Primary, out _, 70f);
            RectTransform row = Node("SecondaryButtons", card.transform);
            Size(row, -1f, 60f);
            HStack(row.gameObject, 14f, 0);
            Button menu = MakeButton("MainMenuButton", row, "Menu principal", ButtonStyle.Secondary, out _, 60f);
            Button quit = MakeButton("QuitButton", row, "Quitter", ButtonStyle.Danger, out _, 60f);

            var end = canvas.gameObject.AddComponent<EndScreen>();
            Inspect.Refs(end, "runTimeTexts", runTexts);
            Inspect.Refs(end, "bestTimeTexts", bestTexts);
            Inspect.Ref(end, "totalRunText", totalRun);
            Inspect.Ref(end, "totalBestText", totalBest);
            Inspect.Ref(end, "summaryText", summary);
            Inspect.Ref(end, "replayButton", replay);
            Inspect.Ref(end, "mainMenuButton", menu);
            Inspect.Ref(end, "quitButton", quit);
        }

        private static RectTransform TableRow(Transform parent, string name, string a, string b, string c, Color color, float size,
            out TextMeshProUGUI colB, out TextMeshProUGUI colC)
        {
            RectTransform row = Node(name, parent);
            FillRow(row, a, b, c, color, size, out colB, out colC);
            return row;
        }

        private static void FillRow(Transform row, string a, string b, string c, Color color, float size,
            out TextMeshProUGUI colB, out TextMeshProUGUI colC)
        {
            TextMeshProUGUI ta = MakeText("Name", row, a, size, color, TextAlignmentOptions.Left, FontStyles.Bold);
            ColumnRect(ta.rectTransform, 0f, 0.5f);
            colB = MakeText("Run", row, b, size, color, TextAlignmentOptions.Center, FontStyles.Bold);
            ColumnRect(colB.rectTransform, 0.5f, 0.75f);
            colC = MakeText("Best", row, c, size, Gold, TextAlignmentOptions.Center, FontStyles.Bold);
            ColumnRect(colC.rectTransform, 0.75f, 1f);
        }

        private static void ColumnRect(RectTransform rt, float from, float to)
        {
            rt.anchorMin = new Vector2(from, 0f);
            rt.anchorMax = new Vector2(to, 1f);
            rt.offsetMin = new Vector2(22f, 0f);
            rt.offsetMax = new Vector2(-12f, 0f);
        }
    }
}
