using Nullborne.Drift.Roads;
using Nullborne.Drift.World;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace Nullborne.Drift.Race
{
    /// <summary>The run clock, the finish and the pause menu. The buttons are in Race.uxml.</summary>
    [RequireComponent(typeof(UIDocument))]
    public class RaceScreen : MonoBehaviour
    {
        [Tooltip("Empty in free roam: only the pause menu then.")]
        [SerializeField] IslandGenerator island;
        [SerializeField] MonoBehaviour car;
        [Tooltip("For the gate over the finish line.")]
        [SerializeField] Material gateMaterial;
        [Tooltip("For the line painted across the road.")]
        [SerializeField] Material lineMaterial;
        [SerializeField, Min(1)] float gateHeight = 6;

        const float Checker = 1.5f; // metres covered by the checker picture: two squares

        VisualElement panel;
        Label clock, title, result, best, lights;
        Button resume, restart;
        Rigidbody body;
        CarLights carLights;
        GameObject gate;
        Vector3 finish; // middle of the last turning circle
        float seconds;
        bool running, finished;

        void Start()
        {
            var ui = GetComponent<UIDocument>().rootVisualElement;
            panel = ui.Q("panel");
            clock = ui.Q<Label>("clock");
            title = ui.Q<Label>("title");
            result = ui.Q<Label>("result");
            best = ui.Q<Label>("best");
            lights = ui.Q<Label>("lights");
            carLights = car.GetComponent<CarLights>();
            lights.style.display = carLights.HasSwitch ? DisplayStyle.Flex : DisplayStyle.None;
            resume = ui.Q<Button>("resume");
            restart = ui.Q<Button>("restart");
            resume.clicked += () => Pause(false);
            restart.clicked += Restart;
            ui.Q<Button>("menu").clicked += () => SceneManager.LoadScene(Menu.Scene);
            body = car.GetComponent<Rigidbody>();
            panel.style.display = DisplayStyle.None;
            if (!island) { clock.style.display = DisplayStyle.None; return; }
            island.Restarted += Begin;
            Begin();
        }

        void OnDestroy()
        {
            Time.timeScale = 1;
            AudioListener.pause = false;
        }

        void Begin()
        {
            seconds = 0;
            running = finished = false;
            new AnyCar(car).TakeInput(true);
            Pause(false);
            var route = island.Route;
            float radius = island.Road.Settings.turnaroundRadius, length = route[^1].distance;
            finish = route.FindLast(s => s.distance <= length - radius).position;
            BuildGate(route.FindLastIndex(s => s.distance <= length - 2 * radius), radius);
        }

        void BuildGate(int at, float radius)
        {
            if (gate) Destroy(gate);
            gate = new GameObject("Finish gate");
            var road = island.Route[at];
            Vector3 left = RoadEdge.Point(island.Route, at, -1, 1, island.RoadWidth / 2, radius), right = RoadEdge.Point(island.Route, at, 1, 1, island.RoadWidth / 2, radius);
            var level = Quaternion.LookRotation(Vector3.Cross(road.Right, Vector3.up));
            void Block(Vector3 middle, Quaternion turn, Vector3 size, Material material, float pictureHeight)
            {
                var block = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(block.GetComponent<Collider>());
                block.transform.SetParent(gate.transform);
                block.transform.SetPositionAndRotation(middle, turn);
                block.transform.localScale = size;
                var look = block.GetComponent<Renderer>();
                look.sharedMaterial = material;
                var tiling = new MaterialPropertyBlock();
                tiling.SetVector("_BaseMap_ST", new Vector4(size.x, pictureHeight, 0, 0) / Checker); // same squares on every part
                look.SetPropertyBlock(tiling);
            }
            float across = Vector3.Distance(left, right);
            var post = new Vector3(0.75f, gateHeight, 0.75f);
            Block(left + Vector3.up * gateHeight / 2, level, post, gateMaterial, post.y);
            Block(right + Vector3.up * gateHeight / 2, level, post, gateMaterial, post.y);
            Block((left + right) / 2 + Vector3.up * (gateHeight + 0.75f), level, new Vector3(across + 0.75f, 1.5f, 0.75f), gateMaterial, 1.5f);
            Block(road.position, Quaternion.LookRotation(road.forward), new Vector3(across - 2, 0.08f, 3), lineMaterial, 3); // the posts stand 1 m outside the road
        }

        void FixedUpdate()
        {
            if (!island || finished) return;
            var speed = body.linearVelocity;
            speed.y = 0; // the car drops onto its wheels at the start
            running |= speed.magnitude > 1;
            if (!running) return;
            seconds += Time.fixedDeltaTime;
            if (Vector3.Distance(body.position, finish) < island.Road.Settings.turnaroundRadius) Finish();
        }

        void Update()
        {
            clock.text = LevelTimes.Format(seconds);
            bool pressed = Keyboard.current?.escapeKey.wasPressedThisFrame == true || Gamepad.current?.startButton.wasPressedThisFrame == true;
            if (pressed && !finished) Pause(Time.timeScale > 0);
            if (!carLights.HasSwitch) return;
            lights.text = Gamepad.current != null ? "D-PAD UP: LIGHTS" : "L: LIGHTS";
            if (Time.timeScale > 0 && (Keyboard.current?.lKey.wasPressedThisFrame == true || Gamepad.current?.dpad.up.wasPressedThisFrame == true)) carLights.Switch();
        }

        void Pause(bool pause)
        {
            Time.timeScale = pause ? 0 : 1;
            AudioListener.pause = pause;
            Show(pause, "PAUSED");
            if (pause) resume.Focus();
        }

        void Show(bool show, string heading)
        {
            panel.style.display = show ? DisplayStyle.Flex : DisplayStyle.None;
            title.text = heading;
            resume.style.display = finished ? DisplayStyle.None : DisplayStyle.Flex;
            result.style.display = best.style.display = finished ? DisplayStyle.Flex : DisplayStyle.None;
        }

        void Restart()
        {
            if (island) island.Restart();
            else SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }

        void Finish()
        {
            finished = true;
            new AnyCar(car).TakeInput(false);
            result.text = LevelTimes.Format(seconds);
            if (island.StandardRoad)
            {
                string scene = SceneManager.GetActiveScene().name;
                var times = LevelTimes.Load(LevelTimes.DefaultFile);
                bool fastest = times.Add(island.Seed, scene, island.RoadWidth, seconds);
                times.Save(LevelTimes.DefaultFile);
                best.text = fastest ? "NEW BEST TIME!" : "BEST " + LevelTimes.Format(times.Find(island.Seed, scene, island.RoadWidth).seconds);
            }
            else best.text = "NOT SAVED: ROAD WAS CHANGED";
            Show(true, "FINISH");
            restart.schedule.Execute(() => { if (finished) restart.Focus(); }).StartingIn(800); // the handbrake key also presses buttons
        }
    }
}
