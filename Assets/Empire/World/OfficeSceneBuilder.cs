using System.Collections.Generic;
using UnityEngine;

namespace Empire.World
{
    /// <summary>
    /// Constrói a sede 3D da empresa adaptada ao setor atual (Jogos, IA, Banco, Auto, Varejo, Chips, Mobile),
    /// exibe os funcionários contratados trabalhando em estações reais com animação esquelética,
    /// e mantém a rua viva vista pela janela (carros, NPCs articulados, árvores, postes e skyline).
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

        private sealed class StreetPedestrian
        {
            public ProceduralCharacterRig Rig;
            public float Speed;
            public float Dir;
            public float Limit;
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
        private string _builtSector = "";
        private int _builtWorkers = -1;
        private GameObject _sectorRoot;

        private readonly List<MovingCar> _cars = new();
        private readonly List<StreetPedestrian> _npcs = new();
        private readonly List<ProceduralCharacterRig> _workers = new();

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
            BuildOfficeShell();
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
                    _today.position = new Vector3(2.86f + (day - 1) % 6 * .095f, 1.77f - (day - 1) / 6 * .09f, 4.606f);
                    _lastDay = day;
                }
            }

            // Sincroniza a sede 3D com o setor e a quantidade de funcionários contratados!
            if (game != null && game.PlayerCompany != null)
            {
                string sector = game.PlayerCompany.SectorId ?? "ArtificialIntelligence";
                int empCount = Mathf.Min(8, game.PlayerCompany.EmployeeIds.Count);
                if (sector != _builtSector || empCount != _builtWorkers)
                {
                    RebuildSectorWorkspace(sector, empCount);
                }
            }

            float dt = Time.deltaTime;
            float t = Time.time;

            if (dt > 0f)
            {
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

                for (int i = 0; i < _npcs.Count; i++)
                {
                    var npc = _npcs[i];
                    if (npc.Rig?.Root == null) continue;
                    Vector3 p = npc.Rig.Root.position;
                    p.x += npc.Dir * npc.Speed * dt;
                    if (npc.Dir > 0 && p.x > npc.Limit) p.x = -npc.Limit;
                    else if (npc.Dir < 0 && p.x < -npc.Limit) p.x = npc.Limit;
                    npc.Rig.Root.position = p;
                    npc.Rig.AnimateWalk(t, npc.Speed);
                }
            }

            for (int i = 0; i < _workers.Count; i++)
            {
                if (_workers[i]?.Root != null)
                    _workers[i].AnimateWork(t);
            }
        }

        private void RebuildSectorWorkspace(string sector, int workerCount)
        {
            _builtSector = sector;
            _builtWorkers = workerCount;
            if (_sectorRoot != null) Destroy(_sectorRoot);
            _workers.Clear();

            _sectorRoot = new GameObject("SectorWorkspace_" + sector);

            Color accent = sector switch
            {
                "GameDevelopment" => new Color(.22f, .86f, .52f),
                "ArtificialIntelligence" => new Color(.22f, .72f, .96f),
                "Banking" => new Color(.95f, .72f, .22f),
                "Automotive" => new Color(.92f, .30f, .24f),
                "Retail" => new Color(.95f, .52f, .18f),
                "Semiconductor" or "Semiconductors" => new Color(.58f, .42f, .96f),
                _ => new Color(.25f, .78f, .92f)
            };

            // Decoração característica por setor na parede/fundo
            if (sector == "ArtificialIntelligence")
            {
                // Racks de servidores GPU com LEDs acesos
                for (int r = 0; r < 2; r++)
                {
                    float rx = 4.95f;
                    float rz = -2.2f + r * 1.4f;
                    MakeChildBox(_sectorRoot.transform, "ServerRack", new Vector3(rx, 1.15f, rz), new Vector3(0.85f, 2.3f, 1.1f), Ink, 0.35f, 0.55f);
                    for (int l = 0; l < 5; l++)
                        MakeChildBox(_sectorRoot.transform, "ServerLED", new Vector3(rx - 0.44f, 0.5f + l * 0.36f, rz), new Vector3(0.03f, 0.06f, 0.72f), accent, 0f, 0.5f, true);
                }
            }
            else if (sector == "Banking")
            {
                // Balcão de banco / divisor de vidro
                MakeChildBox(_sectorRoot.transform, "BankCounter", new Vector3(4.2f, 0.55f, -0.4f), new Vector3(0.9f, 1.1f, 3.8f), White, 0.08f, 0.65f);
                MakeChildBox(_sectorRoot.transform, "VaultAccent", new Vector3(5.3f, 1.1f, -2.5f), new Vector3(0.7f, 2.2f, 1.6f), new Color(.35f, .38f, .42f), 0.75f, 0.72f);
            }
            else if (sector == "Retail")
            {
                // Gôndolas de produtos da loja
                for (int s = 0; s < 2; s++)
                    MakeChildBox(_sectorRoot.transform, "RetailShelf", new Vector3(4.6f, 0.9f, -1.5f + s * 2.0f), new Vector3(0.7f, 1.8f, 1.5f), White, 0.05f, 0.45f);
            }
            else if (sector == "Automotive")
            {
                // Bancada técnica / painel de chassi
                MakeChildBox(_sectorRoot.transform, "AutoStand", new Vector3(4.4f, 0.45f, -0.6f), new Vector3(1.4f, 0.9f, 2.8f), new Color(.22f, .24f, .28f), 0.55f, 0.65f);
            }

            // Estações de trabalho com os funcionários contratados trabalhando!
            Vector3[] slots =
            {
                new(-3.2f, 0f, 1.8f), new(-3.2f, 0f, -0.4f), new(-3.2f, 0f, -2.5f), new(3.0f, 0f, 1.8f),
                new(3.0f, 0f, -0.4f), new(3.0f, 0f, -2.5f), new(-0.9f, 0f, -2.5f), new(1.1f, 0f, -2.5f)
            };
            Color[] shirts =
            {
                accent, new(.24f,.52f,.82f), new(.82f,.30f,.34f), new(.28f,.68f,.44f),
                new(.88f,.66f,.22f), new(.56f,.36f,.76f), new(.22f,.64f,.64f), new(.86f,.46f,.22f)
            };
            Color[] skins = { new(.91f,.76f,.62f), new(.74f,.54f,.38f), new(.56f,.38f,.26f), new(.85f,.68f,.54f) };
            Color[] hairs = { new(.10f,.08f,.06f), new(.28f,.18f,.10f), new(.18f,.14f,.12f), new(.42f,.28f,.12f) };

            for (int i = 0; i < workerCount && i < slots.Length; i++)
            {
                Vector3 pos = slots[i];
                float yaw = pos.z < -2f ? 180f : (pos.x < 0 ? -90f : 90f);
                Vector3 fwd = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;

                // Mesa + monitor da estação
                Vector3 deskPos = pos + fwd * 0.72f + Vector3.up * 0.72f;
                var desk = MakeChildBox(_sectorRoot.transform, "WorkDesk", deskPos, new Vector3(1.5f, 0.07f, 0.78f), Oak, 0.05f, 0.42f);
                desk.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

                Vector3 monPos = pos + fwd * 0.88f + Vector3.up * 1.08f;
                var mon = MakeChildBox(_sectorRoot.transform, "WorkMon", monPos, new Vector3(0.66f, 0.38f, 0.04f), Ink, 0.25f, 0.65f);
                mon.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

                Vector3 scrPos = pos + fwd * 0.855f + Vector3.up * 1.08f;
                var scr = MakeChildBox(_sectorRoot.transform, "WorkScr", scrPos, new Vector3(0.60f, 0.32f, 0.015f), accent, 0f, 0.5f, true);
                scr.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

                // Cadeira
                MakeChildBox(_sectorRoot.transform, "WorkChair", pos + Vector3.up * 0.42f, new Vector3(0.46f, 0.08f, 0.46f), Ink, 0.1f, 0.4f);

                // NPC funcionário articulado sentado e trabalhando!
                var rig = ProceduralCharacterRig.Build(
                    "Worker_" + i,
                    pos,
                    yaw,
                    shirts[i % shirts.Length],
                    new Color(.15f, .18f, .24f),
                    skins[i % skins.Length],
                    hairs[i % hairs.Length],
                    i * 1.3f,
                    seated: true
                );
                rig.Root.SetParent(_sectorRoot.transform, true);
                _workers.Add(rig);
            }
        }

        private void BuildOfficeShell()
        {
            // Piso executivo de madeira com material físico (PBR)
            CreateBox("Floor", new Vector3(0f, -0.05f, 0f), new Vector3(12f, 0.1f, 10f), new Color(0.24f, 0.19f, 0.15f), false, 0.02f, 0.50f);
            CreateBox("Rug", new Vector3(0f, 0.005f, 1.4f), new Vector3(4.8f, 0.01f, 3.6f), new Color(0.14f, 0.16f, 0.21f), false, 0f, 0.15f);

            Color wallSide = new Color(0.50f, 0.52f, 0.54f);
            CreateBox("WallLeft", new Vector3(-5.9f, 1.5f, 0f), new Vector3(0.2f, 3f, 10f), wallSide);
            CreateBox("WallRight", new Vector3(5.9f, 1.5f, 0f), new Vector3(0.2f, 3f, 10f), wallSide);
            Box("Front", 0, 1.5f, -4.9f, 12, 3, .2f, wallSide);
            Box("Ceiling", 0, 3.06f, 0, 12, .12f, 10, White);
            Box("Pendant", 0, 2.95f, .5f, 2.2f, .09f, .41f, Ink);
            Box("Diffuser", 0, 2.89f, .5f, 2.1f, .04f, .36f, White, true);

            // Rodapés
            Box("BaseLeft", -5.78f, 0.08f, 0f, 0.05f, 0.16f, 9.8f, DarkWood);
            Box("BaseRight", 5.78f, 0.08f, 0f, 0.05f, 0.16f, 9.8f, DarkWood);
            Box("BaseFront", 0f, 0.08f, -4.78f, 11.6f, 0.16f, 0.05f, DarkWood);

            // Mesa principal do jogador (CEO) + 2 monitores
            CreateBox("DeskTop", new Vector3(0f, 0.75f, 2.2f), new Vector3(2.8f, 0.08f, 1.05f), Oak, false, 0.04f, 0.48f);
            CreateBox("DeskLegL", new Vector3(-1.24f, 0.37f, 2.2f), new Vector3(0.09f, 0.74f, 0.92f), DarkWood);
            CreateBox("DeskLegR", new Vector3(1.24f, 0.37f, 2.2f), new Vector3(0.09f, 0.74f, 0.92f), DarkWood);
            CreateBox("Monitor", new Vector3(-0.22f, 1.25f, 2.48f), new Vector3(0.88f, 0.52f, 0.05f), Ink, false, 0.35f, 0.65f);
            CreateBox("MonitorStand", new Vector3(-0.22f, 0.92f, 2.48f), new Vector3(0.07f, 0.25f, 0.07f), Ink, false, 0.45f, 0.7f);
            CreateBox("ScreenGlow", new Vector3(-0.22f, 1.25f, 2.445f), new Vector3(0.81f, 0.45f, 0.015f), new Color(0.14f, 0.52f, 0.72f), true);

            var sideMon = CreateBox("Monitor2", new Vector3(0.54f, 1.21f, 2.38f), new Vector3(0.62f, 0.40f, 0.04f), Ink, false, 0.35f, 0.65f);
            sideMon.transform.rotation = Quaternion.Euler(0, -18f, 0);
            var sideScr = CreateBox("ScreenGlow2", new Vector3(0.53f, 1.21f, 2.348f), new Vector3(0.56f, 0.34f, 0.015f), new Color(0.12f, 0.58f, 0.42f), true);
            sideScr.transform.rotation = Quaternion.Euler(0, -18f, 0);

            CreateBox("Keyboard", new Vector3(-0.18f, 0.805f, 1.96f), new Vector3(0.52f, 0.025f, 0.17f), Ink);
            Box("Mouse", 0.22f, 0.805f, 1.97f, 0.08f, 0.025f, 0.12f, Ink);
            Box("Mug", -0.88f, 0.845f, 1.92f, 0.09f, 0.11f, 0.09f, White);

            // Janela panorâmica larga com vista para a rua
            Box("BackLeft", -4.4f, 1.5f, 4.8f, 3.2f, 3, .2f, wallSide);
            Box("BackRight", 4.4f, 1.5f, 4.8f, 3.2f, 3, .2f, wallSide);
            Box("BelowWindow", 0, .40f, 4.8f, 5.6f, .80f, .2f, wallSide);
            Box("AboveWindow", 0, 2.85f, 4.8f, 5.6f, .3f, .2f, wallSide);
            Box("Sill", 0, .81f, 4.68f, 5.8f, .08f, .42f, Oak);
            Box("Lintel", 0, 2.69f, 4.71f, 5.8f, .08f, .18f, Ink);
            for (int i = -2; i <= 2; i++)
                Box("WindowFrame", i * 1.4f, 1.75f, 4.72f, .05f, 1.88f, .14f, Ink);

            var glass = new GameObject("WindowBarrier").AddComponent<BoxCollider>();
            glass.transform.position = new Vector3(0, 1.8f, 4.8f);
            glass.size = new Vector3(5.8f, 2.0f, .12f);

            // Planta + Calendário + Relógio
            Box("Pot", -4.9f, 0.24f, 3.6f, 0.52f, 0.48f, 0.52f, White);
            Box("PlantTrunk", -4.9f, 0.85f, 3.6f, 0.08f, 0.70f, 0.08f, TrunkBrown);
            Box("PlantTop", -4.9f, 1.32f, 3.6f, 0.68f, 0.58f, 0.68f, LeafGreen);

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

            // Iluminação
            var sunGo = new GameObject("SunLight");
            sunGo.transform.rotation = Quaternion.Euler(38f, -145f, 0f);
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.25f;
            sun.color = new Color(1f, 0.96f, 0.89f);

            var lightGo = new GameObject("OfficeLight");
            lightGo.transform.position = new Vector3(0f, 2.7f, 0.5f);
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Point;
            light.intensity = 4.2f;
            light.range = 14f;
            light.color = new Color(1f, 0.96f, 0.90f);

            var terminal = new GameObject("ComputerTerminal");
            terminal.transform.position = new Vector3(0f, 1.0f, 1.8f);
            var col = terminal.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.size = new Vector3(2.4f, 2.0f, 2.2f);
            terminal.AddComponent<ComputerTerminal>();
        }

        private void BuildCityOutside()
        {
            Box("CityGround", 0f, -0.45f, 52f, 160f, 0.2f, 96f, new Color(.26f, .28f, .30f));
            Box("NearSidewalk", 0f, -0.22f, 7.0f, 140f, 0.26f, 4.0f, Sidewalk);
            Box("MainRoad", 0f, -0.34f, 15.0f, 140f, 0.14f, 12.0f, Asphalt);
            Box("FarSidewalk", 0f, -0.22f, 23.0f, 140f, 0.26f, 4.0f, Sidewalk);

            for (float x = -56f; x <= 56f; x += 5.5f)
                Box("LaneDash", x, -0.26f, 15.0f, 2.6f, 0.02f, 0.22f, new Color(.94f, .78f, .22f));
            for (int i = 0; i < 6; i++)
                Box("Crosswalk", -4f, -0.255f, 10.2f + i * 1.9f, 2.2f, 0.02f, 0.9f, White);

            for (float x = -36f; x <= 36f; x += 12f)
            {
                BuildStreetLamp(x, 8.6f);
                BuildStreetLamp(x + 6f, 21.4f);
                BuildTree(x + 3f, 7.6f);
                BuildTree(x - 3f, 22.8f);
            }

            Color[] facades = { new(.20f,.27f,.36f), new(.34f,.36f,.39f), new(.24f,.31f,.40f), new(.46f,.38f,.32f), new(.18f,.24f,.31f), new(.39f,.42f,.46f) };
            Color glassLit = new(.62f, .80f, .96f);
            Color glassWarm = new(.98f, .85f, .58f);

            int idx = 0;
            for (float x = -56f; x <= 56f; x += 7.2f)
            {
                float h = 11f + ((idx * 7) % 15) * 1.4f;
                float w = 5.8f + ((idx * 3) % 3) * 0.45f;
                float z = 29.5f + ((idx % 2) * 1.6f);
                CreateBox("Building", new Vector3(x, h * 0.5f - 0.35f, z), new Vector3(w, h, 5.2f), facades[idx % facades.Length], false, 0.15f, 0.55f);
                int rows = Mathf.Min(8, Mathf.FloorToInt(h / 2.6f));
                for (int r = 1; r <= rows; r++)
                    Box("WinStrip", x, r * 2.2f - 0.4f, z - 2.63f, w * 0.84f, 0.55f, 0.04f, (r + idx) % 4 == 0 ? glassWarm : glassLit, true);
                idx++;
            }
            for (float x = -64f; x <= 64f; x += 9.5f)
            {
                float h = 20f + ((idx * 11) % 14) * 1.8f;
                CreateBox("TowerBg", new Vector3(x, h * 0.5f - 0.35f, 44f + (idx % 3) * 6f), new Vector3(8.2f, h, 7.5f), facades[(idx + 2) % facades.Length], false, 0.25f, 0.6f);
                idx++;
            }

            Color[] carColors = { new(.82f,.18f,.20f), new(.90f,.92f,.95f), new(.16f,.34f,.68f), new(.20f,.22f,.25f), new(.88f,.62f,.14f), new(.16f,.52f,.36f), new(.55f,.58f,.62f), new(.42f,.18f,.52f) };
            for (int i = 0; i < 8; i++)
            {
                bool goRight = (i % 2 == 0);
                SpawnCar(-38f + (i / 2) * 20f + (goRight ? 0f : 8f), goRight ? 12.1f : 17.9f, goRight ? 1f : -1f, 7.5f + (i % 3) * 2.2f, carColors[i]);
            }

            // NPCs articulados e suavizados andando normalmente nas calçadas
            Color[] shirts = { new(.22f,.52f,.82f), new(.82f,.28f,.32f), new(.28f,.68f,.44f), new(.88f,.66f,.22f), new(.58f,.36f,.76f), new(.88f,.88f,.90f) };
            Color[] skins = { new(.91f,.76f,.62f), new(.74f,.54f,.38f), new(.56f,.38f,.26f), new(.85f,.68f,.54f) };
            Color[] hairs = { new(.10f,.08f,.06f), new(.28f,.18f,.10f), new(.18f,.14f,.12f), new(.42f,.28f,.12f) };
            for (int i = 0; i < 12; i++)
            {
                bool near = (i % 2 == 0);
                float z = near ? (6.4f + (i % 3) * 0.45f) : (22.2f + (i % 3) * 0.45f);
                float dir = ((i / 2) % 2 == 0) ? 1f : -1f;
                var rig = ProceduralCharacterRig.Build(
                    "StreetNPC_" + i,
                    new Vector3(-30f + i * 5.2f, -0.09f, z),
                    dir > 0 ? 90f : -90f,
                    shirts[i % shirts.Length],
                    new Color(.16f, .19f, .26f),
                    skins[i % skins.Length],
                    hairs[i % hairs.Length],
                    i * 1.1f,
                    seated: false
                );
                _npcs.Add(new StreetPedestrian { Rig = rig, Dir = dir, Speed = 1.5f + (i % 4) * 0.25f, Limit = 42f });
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
            var canopy = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            canopy.name = "TreeCanopy";
            canopy.transform.position = new Vector3(x, 3.0f, z);
            canopy.transform.localScale = new Vector3(2.3f, 2.1f, 2.3f);
            canopy.GetComponent<Renderer>().sharedMaterial = ProceduralCharacterRig.GetPbrMaterial(LeafGreen, 0f, 0.22f);
            Destroy(canopy.GetComponent<Collider>());
        }

        private void SpawnCar(float x, float z, float dir, float speed, Color bodyColor)
        {
            var root = new GameObject("CityCar").transform;
            root.position = new Vector3(x, 0.34f, z);
            if (dir < 0) root.rotation = Quaternion.Euler(0, 180f, 0);

            MakeChildBox(root, "Body", new Vector3(0, 0.15f, 0), new Vector3(3.6f, 0.65f, 1.7f), bodyColor, 0.55f, 0.78f);
            MakeChildBox(root, "Cabin", new Vector3(-0.15f, 0.68f, 0), new Vector3(2.0f, 0.52f, 1.5f), new Color(.14f, .20f, .28f), 0.25f, 0.85f);
            MakeChildBox(root, "WheelFL", new Vector3(1.1f, -0.18f, 0.85f), new Vector3(0.62f, 0.62f, 0.25f), Ink, 0.15f, 0.3f);
            MakeChildBox(root, "WheelFR", new Vector3(1.1f, -0.18f, -0.85f), new Vector3(0.62f, 0.62f, 0.25f), Ink, 0.15f, 0.3f);
            MakeChildBox(root, "WheelRL", new Vector3(-1.1f, -0.18f, 0.85f), new Vector3(0.62f, 0.62f, 0.25f), Ink, 0.15f, 0.3f);
            MakeChildBox(root, "WheelRR", new Vector3(-1.1f, -0.18f, -0.85f), new Vector3(0.62f, 0.62f, 0.25f), Ink, 0.15f, 0.3f);
            MakeChildBox(root, "HeadlightL", new Vector3(1.82f, 0.18f, 0.52f), new Vector3(0.08f, 0.18f, 0.32f), new Color(1f, .96f, .78f), 0f, 0.5f, true);
            MakeChildBox(root, "HeadlightR", new Vector3(1.82f, 0.18f, -0.52f), new Vector3(0.08f, 0.18f, 0.32f), new Color(1f, .96f, .78f), 0f, 0.5f, true);
            MakeChildBox(root, "TailL", new Vector3(-1.82f, 0.20f, 0.52f), new Vector3(0.08f, 0.16f, 0.32f), new Color(.95f, .18f, .18f), 0f, 0.5f, true);
            MakeChildBox(root, "TailR", new Vector3(-1.82f, 0.20f, -0.52f), new Vector3(0.08f, 0.16f, 0.32f), new Color(.95f, .18f, .18f), 0f, 0.5f, true);

            _cars.Add(new MovingCar { Root = root, Dir = dir, Speed = speed, Limit = 48f });
        }

        private GameObject MakeChildBox(Transform parent, string name, Vector3 localPos, Vector3 scale, Color color, float metallic = 0f, float smoothness = 0.4f, bool glow = false)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = ProceduralCharacterRig.GetPbrMaterial(color, metallic, smoothness, glow);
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
            cam.backgroundColor = new Color(0.45f, 0.67f, 0.88f);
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

        private GameObject CreateBox(string name, Vector3 position, Vector3 scale, Color color, bool glow = false, float metallic = 0f, float smoothness = 0.42f)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.position = position;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = ProceduralCharacterRig.GetPbrMaterial(color, metallic, smoothness, glow);
            if (scale.sqrMagnitude < .4f || glow) Destroy(go.GetComponent<Collider>());
            return go;
        }

        private void OnDestroy()
        {
            ProceduralCharacterRig.ClearCache();
        }
    }
}
