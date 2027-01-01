using System.Collections.Generic;
using UnityEngine;

namespace Empire.World
{
    /// <summary>
    /// Constrói o escritório 3D executivo e a rua viva vista pela janela em runtime:
    /// avenida, calçadas, postes, árvores, prédios urbanos variados, carros e NPCs andando.
    /// </summary>
    public sealed class OfficeSceneBuilder : MonoBehaviour
    {
        private sealed class MovingCar
        {
            public Transform Root;
            public float Speed;
            public float Dir;
            public float Limit;
        }

        private sealed class MovingNpc
        {
            public Transform Root;
            public Transform LeftLeg;
            public Transform RightLeg;
            public float Speed;
            public float Dir;
            public float Limit;
            public float Phase;
            public float BaseY;
        }

        private static readonly Color Ink = new Color(.095f, .13f, .17f);
        private static readonly Color Oak = new Color(.46f, .29f, .18f);
        private static readonly Color DarkWood = new Color(.22f, .15f, .11f);
        private static readonly Color White = new Color(.92f, .92f, .88f);
        private static readonly Color Brass = new Color(.95f, .66f, .31f);
        private static readonly Color Asphalt = new Color(.14f, .15f, .17f);
        private static readonly Color Sidewalk = new Color(.56f, .57f, .58f);
        private static readonly Color LeafGreen = new Color(.18f, .44f, .22f);
        private static readonly Color TrunkBrown = new Color(.32f, .22f, .14f);

        private Transform _hand;
        private Transform _today;
        private int _lastHour = -1, _lastDay = -1;
        private readonly List<MovingCar> _cars = new();
        private readonly List<MovingNpc> _npcs = new();
        private readonly Dictionary<(Color, bool), Material> _materials = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoCreate()
        {
            if (FindAnyObjectByType<OfficeSceneBuilder>() != null) return;
            var go = new GameObject("EmpireOfficeSceneBuilder");
            DontDestroyOnLoad(go);
            go.AddComponent<OfficeSceneBuilder>();
        }

        private void Awake()
        {
            BuildOffice();
            BuildCityOutside();
            SpawnPlayer();
        }

        private void Start()
        {
            var os = FindAnyObjectByType<Empire.UI.EmpireOSController>();
            if (os != null)
            {
                Transform canvas = os.transform.Find("EmpireOSCanvas");
                if (canvas != null) canvas.gameObject.SetActive(false);
            }
        }

        private void Update()
        {
            var game = GameBootstrap.Instance;
            if (game != null && game.Clock != null)
            {
                int hour = game.Clock.HourOfDay;
                int day = game.Clock.DayOfMonth;
                if (_hand != null && _lastHour != hour)
                {
                    _hand.localRotation = Quaternion.Euler(0, 0, -30f * hour);
                    _lastHour = hour;
                }
                if (_today != null && _lastDay != day)
                {
                    _today.position = CalendarCell(day - 1) - Vector3.forward * .014f;
                    _lastDay = day;
                }
            }

            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            for (int i = 0; i < _cars.Count; i++)
            {
                var car = _cars[i];
                if (car.Root == null) continue;
                Vector3 p = car.Root.position;
                p.x += car.Dir * car.Speed * dt;
                if (car.Dir > 0 && p.x > car.Limit) p.x = -car.Limit;
                else if (car.Dir < 0 && p.x < -car.Limit) p.x = car.Limit;
                car.Root.position = p;
            }

            float t = Time.time;
            for (int i = 0; i < _npcs.Count; i++)
            {
                var npc = _npcs[i];
                if (npc.Root == null) continue;
                Vector3 p = npc.Root.position;
                p.x += npc.Dir * npc.Speed * dt;
                if (npc.Dir > 0 && p.x > npc.Limit) p.x = -npc.Limit;
                else if (npc.Dir < 0 && p.x < -npc.Limit) p.x = npc.Limit;
                float swing = Mathf.Sin(t * (npc.Speed * 4.2f) + npc.Phase);
                p.y = npc.BaseY + Mathf.Abs(swing) * 0.035f;
                npc.Root.position = p;
                if (npc.LeftLeg != null) npc.LeftLeg.localRotation = Quaternion.Euler(swing * 26f, 0, 0);
                if (npc.RightLeg != null) npc.RightLeg.localRotation = Quaternion.Euler(-swing * 26f, 0, 0);
            }
        }

        private static Vector3 CalendarCell(int index) =>
            new Vector3(2.48f + index % 6 * .095f, 1.77f - index / 6 * .09f, 4.62f);

        private void BuildOffice()
        {
            // Piso executivo de madeira + tapete central
            CreateBox("Floor", new Vector3(0f, -0.05f, 0f), new Vector3(12f, 0.1f, 10f), new Color(0.24f, 0.19f, 0.15f));
            Box("Rug", 0f, 0.005f, 1.4f, 4.8f, 0.01f, 3.6f, new Color(0.14f, 0.16f, 0.21f));

            // Paredes + rodapés
            BuildInterior();
            Color wallSide = new Color(0.50f, 0.52f, 0.54f);
            CreateBox("WallLeft", new Vector3(-5.9f, 1.5f, 0f), new Vector3(0.2f, 3f, 10f), wallSide);
            CreateBox("WallRight", new Vector3(5.9f, 1.5f, 0f), new Vector3(0.2f, 3f, 10f), wallSide);
            Box("BaseLeft", -5.78f, 0.08f, 0f, 0.05f, 0.16f, 9.8f, DarkWood);
            Box("BaseRight", 5.78f, 0.08f, 0f, 0.05f, 0.16f, 9.8f, DarkWood);
            Box("BaseFront", 0f, 0.08f, -4.78f, 11.6f, 0.16f, 0.05f, DarkWood);

            // Mesa executiva + setup duplo de monitores
            CreateBox("DeskTop", new Vector3(0f, 0.75f, 2.2f), new Vector3(2.8f, 0.08f, 1.05f), Oak);
            CreateBox("DeskLegL", new Vector3(-1.24f, 0.37f, 2.2f), new Vector3(0.09f, 0.74f, 0.92f), DarkWood);
            CreateBox("DeskLegR", new Vector3(1.24f, 0.37f, 2.2f), new Vector3(0.09f, 0.74f, 0.92f), DarkWood);
            Box("DeskModesty", 0f, 0.45f, 2.62f, 2.4f, 0.52f, 0.06f, DarkWood);

            // Monitor principal + secundário inclinado
            CreateBox("Monitor", new Vector3(-0.22f, 1.25f, 2.48f), new Vector3(0.88f, 0.52f, 0.05f), Ink);
            CreateBox("MonitorStand", new Vector3(-0.22f, 0.92f, 2.48f), new Vector3(0.07f, 0.25f, 0.07f), Ink);
            CreateBox("MonitorBase", new Vector3(-0.22f, 0.80f, 2.48f), new Vector3(0.32f, 0.03f, 0.22f), Ink);
            CreateBox("ScreenGlow", new Vector3(-0.22f, 1.25f, 2.445f), new Vector3(0.81f, 0.45f, 0.015f), new Color(0.14f, 0.52f, 0.72f), true);

            var sideMon = CreateBox("Monitor2", new Vector3(0.54f, 1.21f, 2.38f), new Vector3(0.62f, 0.40f, 0.04f), Ink);
            sideMon.transform.rotation = Quaternion.Euler(0, -18f, 0);
            var sideScr = CreateBox("ScreenGlow2", new Vector3(0.53f, 1.21f, 2.348f), new Vector3(0.56f, 0.34f, 0.015f), new Color(0.12f, 0.58f, 0.42f), true);
            sideScr.transform.rotation = Quaternion.Euler(0, -18f, 0);
            Box("Monitor2Stand", 0.54f, 0.90f, 2.38f, 0.06f, 0.22f, 0.06f, Ink);

            // Teclado, mouse e caneca de café
            CreateBox("Keyboard", new Vector3(-0.18f, 0.805f, 1.96f), new Vector3(0.52f, 0.025f, 0.17f), Ink);
            Box("Mouse", 0.22f, 0.805f, 1.97f, 0.08f, 0.025f, 0.12f, Ink);
            Box("Mug", -0.88f, 0.845f, 1.92f, 0.09f, 0.11f, 0.09f, White);

            // Cadeira executiva
            CreateBox("ChairSeat", new Vector3(1.35f, 0.46f, 1.15f), new Vector3(0.58f, 0.09f, 0.58f), new Color(0.11f, 0.13f, 0.16f));
            CreateBox("ChairBack", new Vector3(1.35f, 0.88f, 0.89f), new Vector3(0.58f, 0.74f, 0.08f), new Color(0.11f, 0.13f, 0.16f));
            Box("ChairPost", 1.35f, .23f, 1.15f, .09f, .44f, .09f, Ink);
            Box("ChairFoot", 1.35f, .04f, 1.15f, .52f, .08f, .52f, Ink);

            // Planta de escritório no canto esquerdo
            Box("Pot", -4.7f, 0.24f, 3.6f, 0.52f, 0.48f, 0.52f, White);
            Box("Soil", -4.7f, 0.49f, 3.6f, 0.44f, 0.04f, 0.44f, DarkWood);
            Box("PlantTrunk", -4.7f, 0.85f, 3.6f, 0.08f, 0.70f, 0.08f, TrunkBrown);
            Box("PlantTop", -4.7f, 1.32f, 3.6f, 0.68f, 0.58f, 0.68f, LeafGreen);

            // Estante com livros na parede esquerda
            Box("Bookshelf", -5.45f, 1.05f, 0.2f, 0.52f, 2.1f, 2.2f, DarkWood);
            Color[] bookCols = { new(.65f,.22f,.22f), new(.22f,.45f,.68f), new(.25f,.58f,.35f), Brass };
            for (int r = 0; r < 3; r++)
            {
                float y = 0.55f + r * 0.52f;
                for (int b = 0; b < 5; b++)
                    Box("Book", -5.32f, y + 0.14f, -0.5f + b * 0.26f, 0.24f, 0.26f, 0.10f, bookCols[(r + b) % bookCols.Length]);
            }

            // Sofá de descanso na parede direita
            Box("SofaBase", 4.95f, 0.28f, -0.4f, 1.1f, 0.42f, 2.3f, new Color(0.16f, 0.20f, 0.26f));
            Box("SofaBack", 5.38f, 0.70f, -0.4f, 0.26f, 0.58f, 2.3f, new Color(0.14f, 0.18f, 0.24f));

            // Luz solar direcional entrando pela janela
            var sunGo = new GameObject("SunLight");
            sunGo.transform.rotation = Quaternion.Euler(38f, -145f, 0f);
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.2f;
            sun.color = new Color(1f, 0.96f, 0.89f);

            // Luz principal do escritório
            var lightGo = new GameObject("OfficeLight");
            lightGo.transform.position = new Vector3(0f, 2.7f, 0.5f);
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Point;
            light.intensity = 4.2f;
            light.range = 14f;
            light.color = new Color(1f, 0.96f, 0.90f);

            // Gatilho do computador na mesa
            var terminal = new GameObject("ComputerTerminal");
            terminal.transform.position = new Vector3(0f, 1.0f, 1.8f);
            var col = terminal.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.size = new Vector3(2.4f, 2.0f, 2.2f);
            terminal.AddComponent<ComputerTerminal>();

            var screenLight = new GameObject("ScreenLight");
            screenLight.transform.position = new Vector3(0f, 1.2f, 2.0f);
            var sl = screenLight.AddComponent<Light>();
            sl.type = LightType.Point;
            sl.intensity = 0.25f;
            sl.range = 3.2f;
            sl.color = new Color(0.22f, 0.78f, 0.95f);
        }

        private void BuildInterior()
        {
            Color plaster = new Color(.54f, .56f, .58f);
            Box("Front", 0, 1.5f, -4.9f, 12, 3, .2f, plaster);
            Box("Ceiling", 0, 3.06f, 0, 12, .12f, 10, White);
            Box("Pendant", 0, 2.95f, .5f, 2.2f, .09f, .41f, Ink);
            Box("Diffuser", 0, 2.89f, .5f, 2.1f, .04f, .36f, White, true);

            // Janela panorâmica larga com vista para a rua
            Box("BackLeft", -4.4f, 1.5f, 4.8f, 3.2f, 3, .2f, plaster);
            Box("BackRight", 4.4f, 1.5f, 4.8f, 3.2f, 3, .2f, plaster);
            Box("BelowWindow", 0, .40f, 4.8f, 5.6f, .80f, .2f, plaster);
            Box("AboveWindow", 0, 2.85f, 4.8f, 5.6f, .3f, .2f, plaster);
            Box("Sill", 0, .81f, 4.68f, 5.8f, .08f, .42f, Oak);
            Box("Lintel", 0, 2.69f, 4.71f, 5.8f, .08f, .18f, Ink);
            for (int i = -2; i <= 2; i++)
                Box("WindowFrame", i * 1.4f, 1.75f, 4.72f, .05f, 1.88f, .14f, Ink);

            // Barreira invisível: impede sair pela janela
            var glass = new GameObject("WindowBarrier").AddComponent<BoxCollider>();
            glass.transform.position = new Vector3(0, 1.8f, 4.8f);
            glass.size = new Vector3(5.8f, 2.0f, .12f);

            var fill = new GameObject("WindowLight").AddComponent<Light>();
            fill.transform.position = new Vector3(0, 2.2f, 4.1f);
            fill.type = LightType.Point;
            fill.color = new Color(.70f, .86f, 1f);
            fill.range = 8f;
            fill.intensity = 2.8f;

            // Porta, armário, calendário e relógio
            Box("DoorFrame", -4.2f, 1.16f, 4.64f, 1.39f, 2.32f, .13f, Ink);
            Box("Door", -4.2f, 1.1f, 4.56f, 1.2f, 2.2f, .08f, Oak);
            Box("Handle", -3.75f, 1, 4.47f, .19f, .05f, .12f, Brass);
            Box("Cabinet", 4.3f, .96f, 4.27f, 1.65f, 1.92f, .75f, Ink);
            for (int i = 0; i < 4; i++)
            {
                float y = .25f + i * .47f;
                Box("Drawer", 4.3f, y, 3.88f, 1.57f, .43f, .07f, Oak);
                Box("Pull", 4.3f, y, 3.81f, .32f, .04f, .08f, Brass);
            }

            Box("Planner", 3.10f, 1.66f, 4.66f, .72f, .76f, .06f, White);
            Box("Binding", 3.10f, 1.98f, 4.62f, .72f, .12f, .02f, Ink);
            for (int i = 0; i < 30; i++)
                CreateBox("Day", new Vector3(2.86f + i % 6 * .095f, 1.77f - i / 6 * .09f, 4.62f), new Vector3(.058f, .047f, .012f), Ink);
            _today = Box("Today", 2.86f, 1.77f, 4.606f, .08f, .07f, .014f, Brass).transform;

            Box("Clock", -3.05f, 2.0f, 4.62f, .64f, .64f, .12f, Ink);
            Box("Dial", -3.05f, 2.0f, 4.55f, .57f, .57f, .02f, White);
            Box("Minute", -3.05f, 2.12f, 4.53f, .018f, .24f, .015f, Ink);
            _hand = new GameObject("HourPivot").transform;
            _hand.position = new Vector3(-3.05f, 2.0f, 4.51f);
            Box("Hour", -3.05f, 2.085f, 4.51f, .034f, .17f, .015f, Oak).transform.SetParent(_hand, true);

            Box("Phone", -.88f, .84f, 2.24f, .34f, .1f, .36f, Ink);
            Box("Receiver", -.99f, .92f, 2.24f, .09f, .07f, .36f, Color.black);
            for (int i = 0; i < 4; i++)
                Box("Keypad", -.82f, .894f, 2.14f + i * .06f, .14f, .01f, .028f, White);
            Box("Folder", .96f, .805f, 2.09f, .44f, .03f, .55f, Brass);
            Box("Reports", .96f, .83f, 2.09f, .39f, .02f, .49f, White);
            for (int i = 0; i < 5; i++)
                Box("Print", .94f, .843f, 2.25f - i * .04f, .28f, .005f, .011f, Ink);
        }

        private void BuildCityOutside()
        {
            // Chão contínuo até o horizonte (zero vazio cinza)
            Box("CityGround", 0f, -0.45f, 52f, 160f, 0.2f, 96f, new Color(.26f, .28f, .30f));

            // Calçada próxima (z: 5.0..9.0), Avenida (z: 9.0..21.0), Calçada oposta (z: 21.0..25.0)
            Box("NearSidewalk", 0f, -0.22f, 7.0f, 140f, 0.26f, 4.0f, Sidewalk);
            Box("MainRoad", 0f, -0.34f, 15.0f, 140f, 0.14f, 12.0f, Asphalt);
            Box("FarSidewalk", 0f, -0.22f, 23.0f, 140f, 0.26f, 4.0f, Sidewalk);

            // Faixas tracejadas amarelas + faixa de pedestre
            for (float x = -56f; x <= 56f; x += 5.5f)
                Box("LaneDash", x, -0.26f, 15.0f, 2.6f, 0.02f, 0.22f, new Color(.94f, .78f, .22f));
            for (int i = 0; i < 6; i++)
                Box("Crosswalk", -4f, -0.255f, 10.2f + i * 1.9f, 2.2f, 0.02f, 0.9f, White);

            // Postes de luz e árvores nas duas calçadas
            for (float x = -36f; x <= 36f; x += 12f)
            {
                BuildStreetLamp(x, 8.6f);
                BuildStreetLamp(x + 6f, 21.4f);
                BuildTree(x + 3f, 7.6f);
                BuildTree(x - 3f, 22.8f);
            }

            // Skyline denso em 2 camadas (sem buracos cinzas!)
            Color[] facades =
            {
                new(.20f, .27f, .36f),
                new(.34f, .36f, .39f),
                new(.24f, .31f, .40f),
                new(.46f, .38f, .32f),
                new(.18f, .24f, .31f),
                new(.39f, .42f, .46f)
            };
            Color glassLit = new(.62f, .80f, .96f);
            Color glassWarm = new(.98f, .85f, .58f);

            int idx = 0;
            for (float x = -56f; x <= 56f; x += 7.2f)
            {
                float h = 11f + ((idx * 7) % 15) * 1.4f;
                float w = 5.8f + ((idx * 3) % 3) * 0.45f;
                float z = 29.5f + ((idx % 2) * 1.6f);
                Color col = facades[idx % facades.Length];
                Box("Building", x, h * 0.5f - 0.35f, z, w, h, 5.2f, col);
                int rows = Mathf.Min(8, Mathf.FloorToInt(h / 2.6f));
                for (int r = 1; r <= rows; r++)
                {
                    Color win = (r + idx) % 4 == 0 ? glassWarm : glassLit;
                    Box("WinStrip", x, r * 2.2f - 0.4f, z - 2.63f, w * 0.84f, 0.55f, 0.04f, win, true);
                }
                idx++;
            }

            for (float x = -64f; x <= 64f; x += 9.5f)
            {
                float h = 20f + ((idx * 11) % 14) * 1.8f;
                Color col = facades[(idx + 2) % facades.Length];
                Box("TowerBg", x, h * 0.5f - 0.35f, 44f + (idx % 3) * 6f, 8.2f, h, 7.5f, col);
                idx++;
            }

            // Carros circulando em 2 faixas opostas
            Color[] carColors =
            {
                new(.82f, .18f, .20f),
                new(.90f, .92f, .95f),
                new(.16f, .34f, .68f),
                new(.20f, .22f, .25f),
                new(.88f, .62f, .14f),
                new(.16f, .52f, .36f),
                new(.55f, .58f, .62f),
                new(.42f, .18f, .52f)
            };
            for (int i = 0; i < 8; i++)
            {
                bool goRight = (i % 2 == 0);
                float laneZ = goRight ? 12.1f : 17.9f;
                float startX = -38f + (i / 2) * 20f + (goRight ? 0f : 8f);
                SpawnCar(startX, laneZ, goRight ? 1f : -1f, 7.5f + (i % 3) * 2.2f, carColors[i]);
            }

            // NPCs andando normalmente nas duas calçadas
            Color[] shirts =
            {
                new(.22f, .52f, .82f),
                new(.82f, .28f, .32f),
                new(.28f, .68f, .44f),
                new(.88f, .66f, .22f),
                new(.58f, .36f, .76f),
                new(.88f, .88f, .90f)
            };
            for (int i = 0; i < 12; i++)
            {
                bool near = (i % 2 == 0);
                float z = near ? (6.4f + (i % 3) * 0.45f) : (22.2f + (i % 3) * 0.45f);
                float dir = ((i / 2) % 2 == 0) ? 1f : -1f;
                float x = -30f + i * 5.2f;
                SpawnNpc(x, z, dir, 1.5f + (i % 4) * 0.25f, shirts[i % shirts.Length], i * 1.1f);
            }
        }

        private void BuildStreetLamp(float x, float z)
        {
            Box("LampPole", x, 2.0f, z, 0.14f, 4.4f, 0.14f, Ink);
            Box("LampHead", x, 4.2f, z, 0.52f, 0.14f, 0.30f, new Color(1f, .94f, .72f), true);
        }

        private void BuildTree(float x, float z)
        {
            Box("TreeTrunk", x, 1.0f, z, 0.34f, 2.2f, 0.34f, TrunkBrown);
            Box("TreeCanopy", x, 2.9f, z, 2.1f, 2.0f, 2.1f, LeafGreen);
        }

        private void SpawnCar(float x, float z, float dir, float speed, Color bodyColor)
        {
            var root = new GameObject("CityCar").transform;
            root.position = new Vector3(x, 0.34f, z);
            if (dir < 0) root.rotation = Quaternion.Euler(0, 180f, 0);

            MakePart(root, "Body", new Vector3(0, 0.15f, 0), new Vector3(3.6f, 0.65f, 1.7f), bodyColor);
            MakePart(root, "Cabin", new Vector3(-0.15f, 0.68f, 0), new Vector3(2.0f, 0.52f, 1.5f), new Color(.14f, .20f, .28f));
            MakePart(root, "WheelFL", new Vector3(1.1f, -0.18f, 0.85f), new Vector3(0.62f, 0.62f, 0.25f), Ink);
            MakePart(root, "WheelFR", new Vector3(1.1f, -0.18f, -0.85f), new Vector3(0.62f, 0.62f, 0.25f), Ink);
            MakePart(root, "WheelRL", new Vector3(-1.1f, -0.18f, 0.85f), new Vector3(0.62f, 0.62f, 0.25f), Ink);
            MakePart(root, "WheelRR", new Vector3(-1.1f, -0.18f, -0.85f), new Vector3(0.62f, 0.62f, 0.25f), Ink);
            MakePart(root, "HeadlightL", new Vector3(1.82f, 0.18f, 0.52f), new Vector3(0.08f, 0.18f, 0.32f), new Color(1f, .96f, .78f), true);
            MakePart(root, "HeadlightR", new Vector3(1.82f, 0.18f, -0.52f), new Vector3(0.08f, 0.18f, 0.32f), new Color(1f, .96f, .78f), true);
            MakePart(root, "TailL", new Vector3(-1.82f, 0.20f, 0.52f), new Vector3(0.08f, 0.16f, 0.32f), new Color(.95f, .18f, .18f), true);
            MakePart(root, "TailR", new Vector3(-1.82f, 0.20f, -0.52f), new Vector3(0.08f, 0.16f, 0.32f), new Color(.95f, .18f, .18f), true);

            _cars.Add(new MovingCar { Root = root, Dir = dir, Speed = speed, Limit = 48f });
        }

        private void SpawnNpc(float x, float z, float dir, float speed, Color shirt, float phase)
        {
            var root = new GameObject("StreetNPC").transform;
            root.position = new Vector3(x, -0.09f, z);
            root.rotation = Quaternion.Euler(0, dir > 0 ? 90f : -90f, 0);

            Color skin = new Color(.88f, .72f, .58f);
            Color pants = new Color(.16f, .19f, .26f);

            var legL = MakePart(root, "LegL", new Vector3(-0.10f, 0.36f, 0), new Vector3(0.16f, 0.72f, 0.16f), pants).transform;
            var legR = MakePart(root, "LegR", new Vector3(0.10f, 0.36f, 0), new Vector3(0.16f, 0.72f, 0.16f), pants).transform;
            MakePart(root, "Torso", new Vector3(0, 1.00f, 0), new Vector3(0.42f, 0.58f, 0.24f), shirt);
            MakePart(root, "Head", new Vector3(0, 1.48f, 0), new Vector3(0.30f, 0.30f, 0.30f), skin);

            _npcs.Add(new MovingNpc
            {
                Root = root,
                LeftLeg = legL,
                RightLeg = legR,
                Dir = dir,
                Speed = speed,
                Limit = 42f,
                Phase = phase,
                BaseY = -0.09f
            });
        }

        private GameObject MakePart(Transform parent, string name, Vector3 localPos, Vector3 scale, Color color, bool glow = false)
        {
            GameObject go = CreateBox(name, Vector3.zero, scale, color, glow);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var col = go.GetComponent<Collider>();
            if (col != null) Destroy(col);
            return go;
        }

        private GameObject Box(string name, float x, float y, float z, float w, float h, float d, Color color, bool glow = false)
            => CreateBox(name, new Vector3(x, y, z), new Vector3(w, h, d), color, glow);

        private void SpawnPlayer()
        {
            if (FindAnyObjectByType<SimpleFirstPersonController>() != null) return;

            var player = new GameObject("Player");
            player.transform.position = new Vector3(0f, 1.0f, -1.5f);

            var cc = player.AddComponent<CharacterController>();
            cc.height = 1.8f;
            cc.radius = 0.3f;
            cc.center = Vector3.zero;

            var camGo = new GameObject("PlayerCamera");
            camGo.transform.SetParent(player.transform, false);
            camGo.transform.localPosition = new Vector3(0f, 0.7f, 0f);
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 220f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.45f, 0.67f, 0.88f); // céu azul diurno
            camGo.AddComponent<AudioListener>();

            player.AddComponent<SimpleFirstPersonController>().Initialize(cam.transform);

            var cams = Object.FindObjectsByType<Camera>();
            for (int i = 0; i < cams.Length; i++)
            {
                if (cams[i] == cam) continue;
                if (cams[i].CompareTag("MainCamera"))
                {
                    cams[i].enabled = false;
                    var al = cams[i].GetComponent<AudioListener>();
                    if (al != null) al.enabled = false;
                }
            }
        }

        private GameObject CreateBox(string name, Vector3 position, Vector3 scale, Color color, bool glow = false)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.position = position;
            go.transform.localScale = scale;
            if (!_materials.TryGetValue((color, glow), out Material mat))
            {
                var source = Resources.Load<Material>(glow ? "OfficeGlow" : "OfficeLit");
                mat = new Material(source) { color = color };
                if (glow)
                {
                    mat.EnableKeyword("_EMISSION");
                    mat.SetColor("_EmissionColor", color);
                }
                _materials.Add((color, glow), mat);
            }
            go.GetComponent<Renderer>().sharedMaterial = mat;
            if (scale.sqrMagnitude < .4f || glow) Destroy(go.GetComponent<Collider>());
            return go;
        }

        private void OnDestroy()
        {
            foreach (Material material in _materials.Values) Destroy(material);
        }
    }
}
