using System.Collections.Generic;
using System.IO;
using Sirenix.OdinInspector;
using Sirenix.OdinInspector.Editor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace YarnSortCraze.EditorTools
{
    public class GameConfigWindow : OdinEditorWindow
    {
        private class LevelItem
        {
            public int number;
            public string info;
            public Texture2D preview;
        }

        private const string GAME_SCENE_PATH = "Assets/00_Game/Scenes/GamePlayScene.unity";
        private const string LEVEL_DIR = "Assets/01_YarnSortCraze/Resources/Levels";
        private const string SECTION_TEST = "Chơi thử";
        private const string SECTION_LEVEL = "Danh sách level";
        private const string SECTION_PLAY = "Thông số chơi";
        private const string SECTION_COLOR = "Màu len";
        private const string SECTION_THEME = "Màu nền";
        private const string SECTION_BOOSTER = "Booster";
        private const string SECTION_TUTORIAL = "Hướng dẫn";
        private const string SECTION_OBSTACLE = "Chướng ngại";
        private const float BUTTON_HEIGHT = 28f;
        private const float THUMB = 92f;

        private readonly List<LevelItem> levels = new();
        private SerializedObject game;
        private GUIStyle infoStyle;

        [FoldoutGroup(SECTION_PLAY), PropertyOrder(2)]
        [ShowInInspector, HideLabel, InlineEditor(InlineEditorObjectFieldModes.CompletelyHidden)]
        private GamePlayConfigSO playConfig;

        [FoldoutGroup(SECTION_COLOR), PropertyOrder(3)]
        [ShowInInspector, HideLabel, InlineEditor(InlineEditorObjectFieldModes.CompletelyHidden)]
        private YarnColorCatalogSO colors;

        [FoldoutGroup(SECTION_THEME), PropertyOrder(4)]
        [ShowInInspector, HideLabel, InlineEditor(InlineEditorObjectFieldModes.CompletelyHidden)]
        private ThemeCatalogSO themes;

        [FoldoutGroup(SECTION_BOOSTER), PropertyOrder(5)]
        [ShowInInspector, HideLabel, InlineEditor(InlineEditorObjectFieldModes.CompletelyHidden)]
        private BoosterCatalogSO boosters;

        [FoldoutGroup(SECTION_TUTORIAL), PropertyOrder(6)]
        [ShowInInspector, HideLabel, InlineEditor(InlineEditorObjectFieldModes.CompletelyHidden)]
        private TutorialCatalogSO tutorials;

        [FoldoutGroup(SECTION_OBSTACLE), PropertyOrder(7)]
        [ShowInInspector, HideLabel, InlineEditor(InlineEditorObjectFieldModes.CompletelyHidden)]
        private ObstacleCatalogSO obstacles;

        [MenuItem("Tools/Yarn Sort Craze/Game Config")]
        private static void Open()
        {
            var window = GetWindow<GameConfigWindow>();
            window.titleContent = new GUIContent("Game Config");
            window.minSize = new Vector2(440f, 520f);
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            playConfig = FindAsset<GamePlayConfigSO>();
            colors = FindAsset<YarnColorCatalogSO>();
            themes = FindAsset<ThemeCatalogSO>();
            boosters = FindAsset<BoosterCatalogSO>();
            tutorials = FindAsset<TutorialCatalogSO>();
            obstacles = FindAsset<ObstacleCatalogSO>();
            LoadLevels();
        }

        protected override void OnDisable()
        {
            ClearLevels();
            base.OnDisable();
        }

        private void OnInspectorUpdate()
        {
            if (Application.isPlaying) Repaint();
        }

        [FoldoutGroup(SECTION_TEST, true), PropertyOrder(0), OnInspectorGUI]
        private void DrawTest()
        {
            LoadGameConfig();

            SerializedProperty testing = game.FindProperty("testing");
            SerializedProperty levelTest = game.FindProperty("levelTest");

            EditorGUILayout.Space(4f);
            EditorGUILayout.PropertyField(testing, new GUIContent("Chơi level test", "Tắt: chơi theo tiến trình đã lưu. Bản build luôn chơi theo tiến trình."));
            DrawLevelTest(testing, levelTest);
            SaveGameConfig();
            DrawProgress();
            DrawStreak();
            DrawCoin();
            DrawBoosters();
            EditorGUILayout.PropertyField(game.FindProperty("targetFrameRate"), new GUIContent("Target FPS"));
            SaveGameConfig();

            DrawStatus();
            DrawActions();
        }

        private static void DrawLevelTest(SerializedProperty testing, SerializedProperty levelTest)
        {
            int before = levelTest.intValue;

            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.PrefixLabel("Level test");
                if (GUILayout.Button("-", GUILayout.Width(28f))) levelTest.intValue--;
                levelTest.intValue = EditorGUILayout.IntField(levelTest.intValue);
                if (GUILayout.Button("+", GUILayout.Width(28f))) levelTest.intValue++;
            }

            levelTest.intValue = Mathf.Max(1, levelTest.intValue);
            if (levelTest.intValue != before) testing.boolValue = true;
        }

        private void DrawProgress()
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                int saved = UseProfile.Level;
                int edited = Mathf.Max(1, EditorGUILayout.DelayedIntField(new GUIContent("Level đã lưu", "Tiến trình thật của người chơi trên máy này."), saved));
                if (GUILayout.Button("Về 1", GUILayout.Width(60f))) edited = 1;
                if (edited == saved) return;

                UseProfile.Level = edited;
                UseProfile.ObstacleIntroLevel = edited - 1;
                foreach (BoosterEntry booster in boosters.Boosters) UseProfile.SetBoosterOpened(booster.id, booster.unlockLevel < edited);
            }
        }

        private static void DrawCoin()
        {
            int saved = UseProfile.Coin;
            int edited = Mathf.Max(0, EditorGUILayout.DelayedIntField(new GUIContent("Số xu", "Xu đang có trên máy này."), saved));
            if (edited == saved) return;

            UseProfile.Coin = edited;
            PostChange(EventID.CHANGE_COIN);
        }

        private void DrawBoosters()
        {
            if (boosters == null) return;

            foreach (BoosterEntry booster in boosters.Boosters)
            {
                int saved = UseProfile.GetBoosterCount(booster.id);
                int edited = Mathf.Max(0, EditorGUILayout.DelayedIntField(new GUIContent($"Số {LocalizationManager.Get(booster.titleKey)}", "Đặt 0 rồi bấm booster trong game thì hiện popup mua."), saved));
                if (edited == saved) continue;

                UseProfile.SetBoosterCount(booster.id, edited);
                PostChange(EventID.CHANGE_BOOSTER);
            }
        }

        private static void PostChange(EventID id)
        {
            if (Application.isPlaying) EventDispatcher.EventDispatcher.Instance.PostEvent(id);
        }

        private void DrawStreak()
        {
            if (playConfig == null) return;

            int saved = UseProfile.WinStreak;
            int edited = EditorGUILayout.IntSlider(new GUIContent("Bậc thưởng thắng", "Bậc hiện tại trên thanh ở màn thắng. Mỗi lần thắng tăng 1 bậc, đầy thanh thì lần sau chạy lại từ bậc 1."), saved, 0, playConfig.StreakLength);
            if (edited != saved) UseProfile.WinStreak = edited;
        }

        private void DrawStatus()
        {
            int current = GameConfigSO.Instance.CurrentLevel;
            string source = GameConfigSO.Instance.Testing ? "level test" : "tiến trình đã lưu";
            bool exists = levels.Exists(item => item.number == current);

            EditorGUILayout.Space(4f);
            if (exists) EditorGUILayout.HelpBox($"Bấm Play sẽ vào level {current} ({source}).", MessageType.Info);
            else EditorGUILayout.HelpBox($"Level {current} ({source}) chưa có file, game sẽ quay vòng về các level đầu.", MessageType.Warning);
        }

        private static void DrawActions()
        {
            bool playing = Application.isPlaying;
            GamePlayController controller = playing ? FindFirstObjectByType<GamePlayController>() : null;

            using (new EditorGUILayout.HorizontalScope())
            {
                using (new EditorGUI.DisabledScope(EditorApplication.isCompiling || playing && controller == null))
                    if (GUILayout.Button(playing ? "Chơi lại" : "Play", GUILayout.Height(BUTTON_HEIGHT)))
                        PlayCurrent();

                using (new EditorGUI.DisabledScope(controller == null))
                {
                    if (GUILayout.Button(new GUIContent("Thắng ngay", "Chỉ dùng được lúc Play."), GUILayout.Height(BUTTON_HEIGHT)))
                        controller.Win();

                    if (GUILayout.Button(new GUIContent("Thua ngay", "Chỉ dùng được lúc Play. Có ống trong khay thì hiện popup hồi sinh, không có thì hiện popup thua."), GUILayout.Height(BUTTON_HEIGHT)))
                        controller.Lose();
                }
            }
        }

        [FoldoutGroup(SECTION_LEVEL, true), PropertyOrder(1), OnInspectorGUI]
        private void DrawLevels()
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.LabelField($"Có {levels.Count} level, bấm vào hình để chơi");
                if (GUILayout.Button("Đọc lại", GUILayout.Width(70f))) LoadLevels();
            }

            int columns = Mathf.Max(1, Mathf.FloorToInt((position.width - 56f) / (THUMB + 14f)));
            int picked = 0;

            for (int i = 0; i < levels.Count; i += columns)
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    for (int k = i; k < Mathf.Min(i + columns, levels.Count); k++)
                        if (DrawLevel(levels[k])) picked = levels[k].number;
                    GUILayout.FlexibleSpace();
                }
            }

            if (picked > 0) PlayLevel(picked);
        }

        private bool DrawLevel(LevelItem item)
        {
            infoStyle ??= new GUIStyle(EditorStyles.miniLabel) { alignment = TextAnchor.UpperCenter, wordWrap = true };

            Rect rect = GUILayoutUtility.GetRect(THUMB + 10f, THUMB + 50f, GUILayout.Width(THUMB + 10f));
            Color old = GUI.backgroundColor;
            if (item.number == GameConfigSO.Instance.CurrentLevel) GUI.backgroundColor = new Color(0.45f, 0.8f, 1f);
            bool clicked = GUI.Button(rect, GUIContent.none);
            GUI.backgroundColor = old;

            GUI.DrawTexture(new Rect(rect.x + 5f, rect.y + 5f, THUMB, THUMB), item.preview, ScaleMode.ScaleToFit);
            GUI.Label(new Rect(rect.x, rect.y + THUMB + 6f, rect.width, 44f), item.info, infoStyle);
            return clicked;
        }

        private void PlayLevel(int number)
        {
            LoadGameConfig();
            game.FindProperty("testing").boolValue = true;
            game.FindProperty("levelTest").intValue = number;
            SaveGameConfig();
            PlayCurrent();
        }

        private static void PlayCurrent()
        {
            if (Application.isPlaying)
            {
                SceneTransitionManager.Instance.ReloadScene();
                return;
            }

            if (SceneManager.GetActiveScene().path != GAME_SCENE_PATH)
            {
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
                EditorSceneManager.OpenScene(GAME_SCENE_PATH);
            }

            EditorApplication.isPlaying = true;
        }

        private void LoadGameConfig()
        {
            if (game == null || game.targetObject == null) game = new SerializedObject(GameConfigSO.Instance);
            game.Update();
        }

        private void SaveGameConfig()
        {
            if (game.ApplyModifiedProperties()) AssetDatabase.SaveAssetIfDirty(game.targetObject);
        }

        private void LoadLevels()
        {
            ClearLevels();
            if (colors == null || !Directory.Exists(LEVEL_DIR)) return;

            foreach (string path in Directory.GetFiles(LEVEL_DIR, "level_*.json"))
            {
                if (!int.TryParse(Path.GetFileNameWithoutExtension(path).Substring(6), out int number)) continue;

                var level = JsonUtility.FromJson<LevelData>(File.ReadAllText(path));
                Texture2D preview = YarnPreview.CreateTexture(level, colors);
                preview.hideFlags = HideFlags.HideAndDontSave;
                levels.Add(new LevelItem { number = number, info = Describe(number, level), preview = preview });
            }

            levels.Sort((a, b) => a.number.CompareTo(b.number));
        }

        private static string Describe(int number, LevelData level)
        {
            int spools = 0;
            int huge = 0;
            int locked = 0;
            int mystery = 0;
            int frozen = 0;
            int boxed = 0;

            foreach (SpoolColumnData column in level.columns)
            {
                foreach (SpoolData spool in column.spools)
                {
                    if (spool.hugeTail) continue;
                    if (spool.padlock)
                    {
                        locked++;
                        continue;
                    }

                    spools++;
                    if (spool.huge) huge++;
                    if (spool.mystery) mystery++;
                    if (spool.ice > 0) frozen++;
                    if (spool.box > 0) boxed++;
                }
            }

            string hugeText = huge > 0 ? $", {huge} to" : "";
            var specials = new List<string>();
            if (locked > 0) specials.Add($"{locked} khoá");
            if (mystery > 0) specials.Add($"{mystery} bí ẩn");
            if (frozen > 0) specials.Add($"{frozen} đóng băng");
            if (boxed > 0) specials.Add($"{boxed} trong hộp");
            string specialText = specials.Count > 0 ? "\n" + string.Join(", ", specials) : "";
            return $"Level {number}\n{level.palette.Count} màu, {spools} ống{hugeText}{specialText}";
        }

        private void ClearLevels()
        {
            foreach (LevelItem item in levels)
                if (item.preview != null) DestroyImmediate(item.preview);
            levels.Clear();
        }

        private static T FindAsset<T>() where T : ScriptableObject
        {
            string[] guids = AssetDatabase.FindAssets($"t:{typeof(T).Name}");
            return guids.Length > 0 ? AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guids[0])) : null;
        }
    }
}
