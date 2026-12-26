using System.Linq;
using Nullborne.Drift.Roads;
using Nullborne.Drift.World;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace Nullborne.Drift.Race
{
    /// <summary>The title screen. The pages and buttons are in Menu.uxml.</summary>
    [RequireComponent(typeof(UIDocument))]
    public class Menu : MonoBehaviour
    {
        public const string Scene = "Menu";

        [Tooltip("How fast the right stick scrolls the completed levels, in pixels per second. A level is 100 high.")]
        [SerializeField] float scrollSpeed = 1500;

        [Tooltip("For the road width slider: its default and limits.")]
        [SerializeField] RoadSettings road;

        VisualElement ui;
        TextField seed;
        SliderInt width;
        ScrollView levels;

        void Start()
        {
            Time.timeScale = 1;
            AudioListener.pause = false;
            ui = GetComponent<UIDocument>().rootVisualElement;
            seed = ui.Q<TextField>("seed");
            width = ui.Q<SliderInt>("width");
            width.RegisterValueChangedCallback(_ => ShowWidth());
            width.lowValue = Mathf.RoundToInt(road.minWidth);
            width.highValue = Mathf.RoundToInt(road.maxWidth);
            width.SetValueWithoutNotify(Mathf.RoundToInt(road.width));
            ShowWidth();
            levels = ui.Q<ScrollView>("levels");
            levels.Query().ForEach(e => e.focusable = false); // or the D-pad selects the scrollbar instead of a level
            ui.Q("times").RegisterCallback<NavigationMoveEvent>(JoinEnds, TrickleDown.TrickleDown);
            ui.Q<Button>("free-roam").clicked += () => Load("Free_Roam", 0, 0);
            ui.Q<Button>("random").clicked += () => PickLevel(Random.Range(1, 1000000).ToString());
            ui.Q<Button>("set-seed").clicked += () => { PickLevel(""); seed.Focus(); };
            ui.Q<Button>("completed").clicked += ShowTimes;
            ui.Q<Button>("quit").clicked += Application.Quit;
            ui.Query<Button>(className: "back").ForEach(b => b.clicked += () => Show("main"));
            ui.Query<Button>(className: "time-of-day").ForEach(b => b.clicked += () => Load(b.name, long.Parse(seed.value), width.value));
            seed.RegisterValueChangedCallback(typed =>
            {
                seed.SetValueWithoutNotify(string.Concat(typed.newValue.Where(c => c >= '0' && c <= '9')));
                CheckSeed();
            });
            Show("main");
        }

        void Update()
        {
            float stick = Gamepad.current?.rightStick.y.value ?? 0;
            if (stick != 0) levels.scrollOffset += Vector2.down * (stick * scrollSpeed * Time.deltaTime);
        }

        void ShowWidth() => ui.Q<Label>("width-text").text = $"ROAD WIDTH: {width.value} M";

        void Show(string page)
        {
            ui.Query(className: "page").ForEach(p => p.style.display = p.name == page ? DisplayStyle.Flex : DisplayStyle.None);
            ui.Q(page).Query<Button>().Where(b => b.enabledSelf).First()?.Focus(); // for the gamepad
        }

        void PickLevel(string number)
        {
            seed.SetValueWithoutNotify(number);
            CheckSeed();
            Show("level");
        }

        void CheckSeed()
        {
            bool valid = long.TryParse(seed.value, out long number) && number > 0;
            ui.Query<Button>(className: "time-of-day").ForEach(b => b.SetEnabled(valid));
        }

        void ShowTimes()
        {
            levels.Clear();
            var times = LevelTimes.Load(LevelTimes.DefaultFile);
            times.levels.RemoveAll(l => !Application.CanStreamedLevelBeLoaded(l.scene)); // only hidden here, for scenes not in the build
            foreach (var level in times.levels)
            {
                var row = new Button(() => Load(level.scene, level.seed, level.width));
                row.AddToClassList("level-row");
                var number = new Label(level.seed.ToString());
                number.AddToClassList("level-seed");
                row.Add(number);
                row.Add(new Label(ui.Q<Button>(level.scene)?.text ?? "SONG")); // named as on its button
                var roadWidth = new Label($"{level.width}M");
                roadWidth.AddToClassList("level-width");
                row.Add(roadWidth);
                row.Add(new Label(LevelTimes.Format(level.seconds)));
                row.RegisterCallback<FocusEvent>(_ => levels.ScrollTo(row));
                levels.Add(row);
            }
            ui.Q("no-levels").style.display = times.levels.Count == 0 ? DisplayStyle.Flex : DisplayStyle.None;
            Show("times");
        }

        /// <summary>Up from the first level goes to Back, and down from Back to the first level. Unity would pick a level in the middle.</summary>
        void JoinEnds(NavigationMoveEvent move)
        {
            var back = ui.Q("times").Q<Button>(className: "back");
            var first = levels.Children().FirstOrDefault();
            if (first == null) return;
            VisualElement next = move.target == first && move.direction == NavigationMoveEvent.Direction.Up ? back
                : move.target == back && move.direction == NavigationMoveEvent.Direction.Down ? first : null;
            if (next == null) return;
            next.Focus();
            move.StopPropagation();
            next.focusController.IgnoreEvent(move);
        }

        void Load(string scene, long seedToBuild, float roadWidth)
        {
            IslandGenerator.MenuSeed = seedToBuild;
            IslandGenerator.MenuWidth = roadWidth;
            Show("loading");
            ui.schedule.Execute(() => SceneManager.LoadScene(scene)).StartingIn(100); // building freezes the screen, so draw the message first
        }
    }
}
