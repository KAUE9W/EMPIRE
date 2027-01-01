using UnityEngine;

namespace Empire.World
{
    /// <summary>
    /// ConstrÃ³i um escritÃ³rio 3D simples em runtime (sem depender de scene authoring).
    /// Gera piso, mesa, monitor, luz e player FPS.
    /// </summary>
    public sealed class OfficeSceneBuilder : MonoBehaviour
    {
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
            SpawnPlayer();
        }

        private void Start()
        {
            // No modo escritÃ³rio, comeÃ§a com OS fechado; jogador abre no computador (E) ou Tab.
            var os = FindAnyObjectByType<Empire.UI.EmpireOSController>();
            if (os != null)
            {
                Transform canvas = os.transform.Find("EmpireOSCanvas");
                if (canvas != null) canvas.gameObject.SetActive(false);
            }

        }

        private void BuildOffice()
        {
            // Floor
            CreateBox("Floor", new Vector3(0f, -0.05f, 0f), new Vector3(12f, 0.1f, 10f), new Color(0.18f, 0.18f, 0.20f));

            // Walls
            BuildInterior();
            CreateBox("WallLeft", new Vector3(-5.9f, 1.5f, 0f), new Vector3(0.2f, 3f, 10f), new Color(0.15f, 0.16f, 0.19f));
            CreateBox("WallRight", new Vector3(5.9f, 1.5f, 0f), new Vector3(0.2f, 3f, 10f), new Color(0.15f, 0.16f, 0.19f));

            // Desk
            CreateBox("DeskTop", new Vector3(0f, 0.75f, 2.2f), new Vector3(2.4f, 0.08f, 1.0f), new Color(0.28f, 0.20f, 0.14f));
            CreateBox("DeskLegL", new Vector3(-1.05f, 0.37f, 2.2f), new Vector3(0.08f, 0.74f, 0.9f), new Color(0.20f, 0.14f, 0.10f));
            CreateBox("DeskLegR", new Vector3(1.05f, 0.37f, 2.2f), new Vector3(0.08f, 0.74f, 0.9f), new Color(0.20f, 0.14f, 0.10f));

            // Monitor
            CreateBox("Monitor", new Vector3(0f, 1.25f, 2.45f), new Vector3(0.9f, 0.55f, 0.06f), new Color(0.05f, 0.06f, 0.08f));
            CreateBox("MonitorStand", new Vector3(0f, 0.92f, 2.45f), new Vector3(0.08f, 0.25f, 0.08f), new Color(0.10f, 0.10f, 0.12f));
            CreateBox("MonitorBase", new Vector3(0f, 0.80f, 2.45f), new Vector3(0.35f, 0.03f, 0.25f), new Color(0.10f, 0.10f, 0.12f));
            CreateBox("ScreenGlow", new Vector3(0f, 1.25f, 2.41f), new Vector3(0.82f, 0.46f, 0.02f), new Color(0.12f, 0.45f, 0.35f),true);

            // Keyboard
            CreateBox("Keyboard", new Vector3(0f, 0.81f, 1.95f), new Vector3(0.55f, 0.03f, 0.18f), new Color(0.10f, 0.10f, 0.11f));

            // Chair
            CreateBox("ChairSeat", new Vector3(1.35f, 0.45f, 1.1f), new Vector3(0.55f, 0.08f, 0.55f), new Color(0.12f, 0.12f, 0.14f));
            CreateBox("ChairBack", new Vector3(1.35f, 0.85f, 0.86f), new Vector3(0.55f, 0.7f, 0.08f), new Color(0.12f, 0.12f, 0.14f));

            Box("ChairPost", 1.35f,.22f,1.1f, .09f,.42f,.09f, Ink);
            Box("ChairFoot", 1.35f,.04f,1.1f, .48f,.08f,.48f, Ink);

            // Light
            var lightGo = new GameObject("OfficeLight");
            lightGo.transform.position = new Vector3(0f, 2.7f, 0.5f);
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Point;
            light.intensity = 5f;
            light.range = 12f;
            light.color = new Color(1f, 0.96f, 0.90f);

            // Interaction trigger at desk
            var terminal = new GameObject("ComputerTerminal");
            terminal.transform.position = new Vector3(0f, 1.0f, 1.8f);
            var col = terminal.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.size = new Vector3(2.2f, 2.0f, 2.2f);
            terminal.AddComponent<ComputerTerminal>();

            // Subtle accent light from screen
            var screenLight = new GameObject("ScreenLight");
            screenLight.transform.position = new Vector3(0f, 1.2f, 2.1f);
            var sl = screenLight.AddComponent<Light>();
            sl.type = LightType.Point;
            sl.intensity = 0.16f;
            sl.range = 3f;
            sl.color = new Color(0.25f, 0.9f, 0.7f);
        }

        private static readonly Color Ink = new Color(.095f,.13f,.17f);
        private static readonly Color Oak = new Color(.48f,.29f,.17f);
        private static readonly Color White = new Color(.92f,.92f,.87f);
        private static readonly Color Brass = new Color(.95f,.66f,.31f);
        private Transform _hand;
        private Transform _today;
        private int _lastHour = -1, _lastDay = -1;

        private void Update()
        {
            var game = GameBootstrap.Instance;
            if (game == null || game.Clock == null) return;
            int hour = game.Clock.HourOfDay;
            int day = game.Clock.DayOfMonth;
            if (_lastHour != hour)
            {
                _hand.localRotation = Quaternion.Euler(0, 0, -30f * hour);
                _lastHour = hour;
            }
            if (_lastDay != day)
            {
                _today.position = CalendarCell(day - 1) - Vector3.forward * .014f;
                _lastDay = day;
            }
        }

        private static Vector3 CalendarCell(int index) =>
            new Vector3(2.48f + index % 6 * .095f, 1.77f - index / 6 * .09f, 4.62f);

        private void BuildInterior()
        {
            Color plaster = new Color(.57f,.59f,.59f);
            Box("Front",0,1.5f,-4.9f,12,3,.2f,plaster);
            Box("Ceiling",0,3.06f,0,12,.12f,10,White);
            Box("Pendant",0,2.95f,.5f,2,.09f,.41f,Ink);
            Box("Diffuser",0,2.89f,.5f,1.94f,.04f,.36f,White,true);
            Box("BackLeft",-4,1.5f,4.8f,4,3,.2f,plaster);
            Box("BackRight",4,1.5f,4.8f,4,3,.2f,plaster);
            Box("BelowWindow",0,.43f,4.8f,4,.86f,.2f,plaster);
            Box("AboveWindow",0,2.85f,4.8f,4,.3f,.2f,plaster);
            Box("Sill",0,.86f,4.69f,4.2f,.08f,.41f,Oak);
            Box("Lintel",0,2.69f,4.71f,4.1f,.08f,.18f,Ink);
            for (int i=-2; i<=2; i++)
                Box("WindowFrame",i,1.78f,4.72f,.055f,1.8f,.16f,Ink);
            var glass = new GameObject("WindowBarrier").AddComponent<BoxCollider>();
            glass.transform.position = new Vector3(0,1.8f,4.8f);
            glass.size = new Vector3(4,1.85f,.08f);
            for (int i=-8; i<=8; i++)
            {
                float top = .7f + (i*i*7 % 13) * .14f;
                float x = i * 1.4f;
                Box("Tower",x,top-5,10,1.34f,10,1.3f,new Color(.21f,.29f,.37f));
                for(int j=0; j<3; j++)
                    Box("Windows",x,top-.24f-j*.32f,9.34f,1.1f,.09f,.02f,new Color(.54f,.74f,.87f),true);
            }
            var fill = new GameObject("WindowLight").AddComponent<Light>();
            fill.transform.position = new Vector3(0,2.2f,4.15f);
            fill.type = LightType.Point;
            fill.color = new Color(.65f,.83f,1);
            fill.range = 7;
            fill.intensity = 3;

            Box("DoorFrame",-4,1.16f,4.64f,1.39f,2.32f,.13f,Ink);
            Box("Door",-4,1.1f,4.56f,1.2f,2.2f,.08f,Oak);
            Box("Handle",-3.55f,1,4.47f,.19f,.05f,.12f,Brass);
            Box("Cabinet",4.3f,.96f,4.27f,1.65f,1.92f,.75f,Ink);
            for(int i=0; i<4; i++)
            {
                float y = .25f+i*.47f;
                Box("Drawer",4.3f,y,3.88f,1.57f,.43f,.07f,Oak);
                Box("Pull",4.3f,y,3.81f,.32f,.04f,.08f,Brass);
            }

            Box("Planner",2.72f,1.66f,4.66f,.72f,.76f,.06f,White);
            Box("Binding",2.72f,1.98f,4.62f,.72f,.12f,.02f,Ink);
            for (int i=0; i<30; i++)
                CreateBox("Day",CalendarCell(i),new Vector3(.058f,.047f,.012f),Ink);
            _today = Box("Today",2.48f,1.77f,4.606f,.08f,.07f,.014f,Brass).transform;
            Box("Clock",-2.68f,2,4.62f,.64f,.64f,.12f,Ink);
            Box("Dial",-2.68f,2,4.55f,.57f,.57f,.02f,White);
            Box("Minute",-2.68f,2.12f,4.53f,.018f,.24f,.015f,Ink);
            _hand = new GameObject("HourPivot").transform;
            _hand.position = new Vector3(-2.68f,2,4.51f);
            Box("Hour",-2.68f,2.085f,4.51f,.034f,.17f,.015f,Oak).transform.SetParent(_hand,true);

            Box("Phone",-.83f,.84f,2.24f,.34f,.1f,.36f,Ink);
            Box("Receiver",-.94f,.92f,2.24f,.09f,.07f,.36f,Color.black);
            for(int i=0; i<4; i++)
                Box("Keypad",-.77f,.894f,2.14f+i*.06f,.14f,.01f,.028f,White);
            Box("Folder",.78f,.805f,2.09f,.44f,.03f,.55f,Brass);
            Box("Reports",.78f,.83f,2.09f,.39f,.02f,.49f,White);
            for(int i=0; i<5; i++)
                Box("Print",.76f,.843f,2.25f-i*.04f,.28f,.005f,.011f,Ink);
        }

        private GameObject Box(string name,float x,float y,float z,float w,float h,float d,Color color,bool glow=false)
        {
            return CreateBox(name,new Vector3(x,y,z),new Vector3(w,h,d),color,glow);
        }

        private void SpawnPlayer()
        {
            if (FindAnyObjectByType<SimpleFirstPersonController>() != null) return;

            var player = new GameObject("Player");
            player.transform.position = new Vector3(0f, 1.0f, -1.5f);

            var cc = player.AddComponent<CharacterController>();
            cc.height = 1.8f;
            cc.radius = 0.3f;
            cc.center = new Vector3(0f, 0f, 0f);

            var camGo = new GameObject("PlayerCamera");
            camGo.transform.SetParent(player.transform, false);
            camGo.transform.localPosition = new Vector3(0f, 0.7f, 0f);
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 100f;
            camGo.AddComponent<AudioListener>();

            player.AddComponent<SimpleFirstPersonController>().Initialize(cam.transform);

            // Disable any other main cameras to avoid conflicts.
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

        private readonly System.Collections.Generic.Dictionary<(Color,bool),Material> _materials = new();

        private GameObject CreateBox(string name, Vector3 position, Vector3 scale, Color color, bool glow = false)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.position = position;
            go.transform.localScale = scale;
            if (!_materials.TryGetValue((color,glow),out Material mat))
            {
                var source = Resources.Load<Material>(glow ? "OfficeGlow" : "OfficeLit");
                mat = new Material(source) { color = color };
                if (glow)
                {
                    mat.EnableKeyword("_EMISSION");
                    mat.SetColor("_EmissionColor",color);
                }
                _materials.Add((color,glow),mat);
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
