using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;
using Empire.Companies;
using Empire.Core;
using UnityEngine.EventSystems;
using Empire.Products;
using Empire.World;
using Empire.Sectors;

namespace Empire.UI
{
    /// <summary>Interface do computador de gestão.</summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed partial class EmpireOSController : MonoBehaviour
    {
        private static readonly Color Bg = new Color32(14,17,23,255);
        private static readonly Color Panel = new Color32(20,25,34,255);
        private static readonly Color Panel2 = new Color32(29,36,48,255);
        private static readonly Color Border = new Color32(38,48,66,255);
        private static readonly Color Accent = new Color32(34,197,94,255);
        private static readonly Color Accent2 = new Color32(99,102,241,255);
        private static readonly Color Warn = new Color32(249,115,22,255);
        private static readonly Color Danger = new Color32(244,63,94,255);
        private static readonly Color Text = new Color32(241,245,249,255);
        private static readonly Color Muted = new Color32(148,163,184,255);

        private readonly StringBuilder _sb = new StringBuilder(1024);
        private readonly List<Button> _navButtons = new List<Button>();
        private readonly List<GameObject> _pages = new List<GameObject>();

        private GameObject _root;
        private CanvasGroup _input;
        private Text _headerLeft;
        private Text _headerRight;
        private Text _dashboardFeed;
        private Text _financeText;
        private Text _productsText;
        private Text _investmentsText;
        private Text _hrText;
        private Text _riskText;
        private Text _actionFeedback;
        private Text _kpiCash;
        private Text _kpiRevenue;
        private Text _kpiProfit;
        private Text _kpiRisk;
        private int _activePage;
        private float _refresh;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoCreate()
        {
            if (FindAnyObjectByType<EmpireOSController>() != null) return;
            var go = new GameObject("EmpireOS");
            DontDestroyOnLoad(go);
            go.AddComponent<EmpireOSController>();
        }

        private void Awake()
        {
            if (FindAnyObjectByType<EventSystem>() == null)
            {
                var events = new GameObject("EmpireEvents", typeof(EventSystem), typeof(StandaloneInputModule));
                DontDestroyOnLoad(events);
            }
            BuildUi();
            ShowPage(0);
            _root.SetActive(false);
        }

        private void Start()
        {
            // O HUD antigo pode surgir depois do EmpireOS.
            var legacy = FindAnyObjectByType<EmpireDebugHUD>();
            if (legacy != null) legacy.gameObject.SetActive(false);
        }

        public void SetOpen(bool open)
        {
            if (_root == null) return;
            if (open && GameBootstrap.Instance != null && GameBootstrap.Instance.InSetup) return;
            _root.SetActive(open);
            Cursor.lockState = open ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = open;
            if (open) Refresh();
        }

        private void Update()
        {
            var boot = GameBootstrap.Instance;
            if (!_root.activeSelf) return;
            bool allowInput = boot != null && !boot.MenuVisible && !boot.InSetup;
            _input.alpha = allowInput ? 1f : 0f;
            if (_input.interactable != allowInput)
                _input.interactable = _input.blocksRaycasts = allowInput;
            if (!allowInput) return;
            _refresh -= Time.unscaledDeltaTime;
            if (_refresh > 0f) return;
            _refresh = 0.25f;
            Refresh();
        }

        private static readonly Color Cyan = new Color32(56,189,248,255);
        private readonly string[] _sections = { "Visão geral", "Financeiro", "Produtos", "Investimentos", "Equipe", "Risco", "Bolsa", "Pesquisa" };
        private readonly Text[] _tabs = new Text[8];
        private readonly OsGlyph[] _tabIcons = new OsGlyph[8];
        private readonly GameObject[] _context = new GameObject[8];
        private readonly Text[] _speeds = new Text[4];
        private readonly SimulationSpeed[] _rates = { SimulationSpeed.Paused, SimulationSpeed.Normal, SimulationSpeed.Fast2, SimulationSpeed.Fast3 };
        private Text _title, _founderLabel, _sectorLabel, _primaryAction, _quickCreate, _chosenProduct;

        private static RectAnchors At(float x, float y, float width, float height)
            => Bounds(0,1,0,0,x,-y-height,-x-width,y);

        private static RectAnchors FromRight(float x, float y, float width, float height)
            => Bounds(1,1,0,0,-x-width,-y-height,x,y);

        private static Text Caption(Transform p, string label, RectAnchors box, int size, Color color, bool bold=false, TextAnchor align=TextAnchor.MiddleLeft)
        {
            var t=CreateText(p,"Label",box,size,align,color,bold);
            t.text=label;
            t.resizeTextForBestFit=true;
            t.resizeTextMinSize=Math.Min(13,size);
            t.resizeTextMaxSize=size;
            return t;
        }

        private static OsGlyph Glyph(Transform p, int symbol, RectAnchors box, Color color)
        {
            var g = CreateRect(p,"Icon",box).AddComponent<OsGlyph>();
            g.Symbol=symbol;
            g.raycastTarget=false;
            g.color=color;
            return g;
        }

        private static Button Clickable(Transform parent, string name, RectAnchors rect, Color tint, Action callback)
        {
            var go=CreatePanel(parent,name,rect,tint);
            var button=go.AddComponent<Button>();
            button.targetGraphic=go.GetComponent<Image>();
            button.navigation=new Navigation {mode=Navigation.Mode.None};
            var colors=button.colors;
            colors.normalColor=colors.selectedColor=Color.white;
            colors.highlightedColor=new Color(.68f,.91f,1f);
            colors.pressedColor=new Color(.75f,.86f,.95f);
            colors.fadeDuration=.08f;
            button.colors=colors;
            button.onClick.AddListener(() => {
                var b=GameBootstrap.Instance;
                if (b==null || b.MenuVisible || b.InSetup) return;
                callback();
            });
            return button;
        }

        private Text Command(Transform p,string name,RectAnchors box,Action<GameBootstrap> action,bool primary=false)
        {
            var button=Clickable(p,name,box,primary ? Cyan : Panel2,() => { action(GameBootstrap.Instance); Refresh(); });
            return Caption(button.transform,name,Bounds(0,0,1,1,5,2,5,2),16,primary?Bg:Text,primary,TextAnchor.MiddleCenter);
        }

        private void BuildUi()
        {
            _root=CreateCanvas("EmpireOSCanvas",transform,2000).gameObject;
            _input=_root.AddComponent<CanvasGroup>();
            CreatePanel(_root.transform,"Surface",Stretch(),Bg);
            var sidebar=CreatePanel(_root.transform,"Barra lateral",Bounds(0,0,0,1,0,0,-228,0),Panel).transform;
            CreatePanel(sidebar,"Divider",Bounds(1,0,0,1,-1,0,0,0),Border);
            Glyph(sidebar,7,At(22,18,30,30),Cyan);
            Caption(sidebar,"EmpireOS",At(62,14,148,38),26,Cyan,true);
            Caption(sidebar,"VISÃO GERAL",At(22,74,184,22),13,Muted,true);
            Caption(sidebar,"OPERAÇÕES",At(22,196,184,22),13,Muted,true);
            Caption(sidebar,"MERCADO",At(22,412,184,22),13,Muted,true);
            // Índices: 0 Visão, 1 Financeiro, 2 Produtos, 3 Invest., 4 Equipe, 5 Risco, 6 Bolsa, 7 Pesquisa
            int[] offsets={98,142,222,266,354,438,482,310};
            for(int i=0;i<_sections.Length;i++)
            {
                int page=i;
                var b=Clickable(sidebar,_sections[i],At(12,offsets[i],204,40),Panel,()=>ShowPage(page));
                _tabIcons[i]=Glyph(b.transform,i==7?3:i,At(12,10,20,20),Muted);
                _tabs[i]=Caption(b.transform,_sections[i],At(42,0,154,40),16,Text);
                _navButtons.Add(b);
            }
            Caption(sidebar,"NOTÍCIAS",At(22,534,184,22),13,Muted,true);
            _dashboardFeed=CreateText(sidebar,"Feed",Bounds(0,0,1,1,22,160,16,560),14,TextAnchor.UpperLeft,Muted);
            Command(sidebar,"Salvar",Bounds(0,0,.5f,0,12,102,4,-138),b=>b.QuickSave());
            Command(sidebar,"Carregar",Bounds(.5f,0,.5f,0,4,102,12,-138),b=>b.QuickLoad());
            var profile=CreatePanel(sidebar,"Perfil",Bounds(0,0,1,0,12,14,12,-86),Panel2).transform;
            Glyph(profile,4,At(12,24,24,24),Cyan);
            _founderLabel=Caption(profile,"",At(48,10,144,27),16,Text,true);
            _sectorLabel=Caption(profile,"",At(48,36,144,26),14,Muted);

            var main=CreateRect(_root.transform,"Workspace",Bounds(0,0,1,1,228,0,0,0)).transform;
            var top=CreatePanel(main,"Header",Bounds(0,1,1,0,0,-66,0,0),Panel).transform;
            CreatePanel(top,"HeaderBorder",Bounds(0,0,1,0,0,0,0,-1),Border);
            _headerLeft=Caption(top,"",Bounds(0,0,1,1,24,7,580,7),20,Text,true);
            _headerRight=Caption(top,"",FromRight(362,11,196,44),16,Text,false,TextAnchor.MiddleCenter);
            for(int i=0;i<_rates.Length;i++)
            {
                int index=i;
                _speeds[i]=Command(top,i==0?"II":((int)_rates[i])+"x",FromRight(302-i*54,14,48,38),b=>b.Clock.SetSpeed(_rates[index]));
            }
            Command(top,"Fechar  E",FromRight(18,14,96,38),b=>SetOpen(false));

            var sub=CreateRect(main,"Title",Bounds(0,1,1,0,24,-139,24,67)).transform;
            _title=Caption(sub,"",At(0,10,210,52),23,Text,true);
            _actionFeedback=Caption(sub,"",Bounds(0,0,1,1,210,8,166,8),14,Muted);
            _primaryAction=Command(sub,"Criar produto",FromRight(0,16,148,40),CreateNew,true);
            foreach(int page in new[]{2,3,4})
                _context[page]=CreateRect(sub,"Ferramentas",Bounds(0,0,1,1,0,0,162,0));
            var products=_context[2].transform;
            Command(products,"Anterior",FromRight(380,16,95,40),b=>b.CycleProduct(-1));
            Command(products,"Próximo",FromRight(279,16,95,40),b=>b.CycleProduct(1));
            Command(products,"Preço -10%",FromRight(162,16,111,40),b=>b.DebugAdjustPrice(.9f));
            Command(products,"Preço +10%",FromRight(45,16,111,40),b=>b.DebugAdjustPrice(1.1f));
            var invest=_context[3].transform;
            _chosenProduct=Caption(invest,"",FromRight(322,10,217,52),15,Muted);
            Command(invest,"Anterior",FromRight(218,16,93,40),b=>b.CycleInvestment(-1));
            Command(invest,"Próximo",FromRight(119,16,93,40),b=>b.CycleInvestment(1));
            Command(invest,"Investir",FromRight(0,16,111,40),b=>b.DebugIssueSelectedInvestment());
            var hr=_context[4].transform;
            Command(hr,"Contratar",FromRight(322,16,110,40),b=>b.OpenHiring());
            Command(hr,"Demitir último",FromRight(171,16,145,40),b=>b.DebugFireLast());
            Command(hr,"Emitir ordem",FromRight(0,16,165,40),b=>b.DebugIssueDepartmentOrder());

            var content=CreateRect(main,"Content",Bounds(0,0,1,1,16,13,16,134));
            CreatePage(content.transform,"Dashboard",out GameObject dashboard,false);
            BuildDashboard(dashboard);
            _financeText=CreatePage(content.transform,"Financeiro",out _);
            BuildOperations(content.transform);
            BuildInvestments(content.transform);
            _hrText=CreatePage(content.transform,"Equipe",out _);
            BuildRisk(content.transform);
            BuildExchange(content.transform);
            BuildResearch(content.transform);
        }

        private static void CreateNew(GameBootstrap boot)
        {
            if (boot.PlayerCompany.SectorId=="GameDevelopment") boot.OpenNewGame();
            else boot.OpenStudio();
        }

        private Text CreatePage(Transform parent, string name, out GameObject page, bool createDefaultText = true)
        {
            page = CreatePanel(parent, "Page_" + name, Stretch(), new Color(0, 0, 0, 0));
            _pages.Add(page);
            if (!createDefaultText) return null;
            GameObject card = CreatePanel(page.transform, "Card", Stretch(), Panel);
            var scroll = card.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 32;
            card.AddComponent<RectMask2D>();
            var body = CreateText(card.transform, "Text", new RectAnchors(Vector2.up, Vector2.one, new Vector2(28, -24), new Vector2(-28, -24)), 20, TextAnchor.UpperLeft, Text);
            body.rectTransform.pivot = new Vector2(0, 1);
            body.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.content = body.rectTransform;
            return body;
        }

        private void ShowPage(int index)
        {
            _activePage = Mathf.Clamp(index, 0, _pages.Count - 1);
            for (int i=0;i<_pages.Count;i++)
            {
                bool active=i==_activePage;
                _pages[i].SetActive(active);
                if (_context[i]!=null) _context[i].SetActive(active);
                _navButtons[i].image.color=active?new Color32(20,42,64,255):Panel;
                _tabs[i].color=active?Cyan:Text;
                _tabIcons[i].color=active?Cyan:Muted;
            }
            Refresh();
        }

        private string _lastMessage;
        private void Refresh()
        {
            var boot = GameBootstrap.Instance;
            if (boot == null || boot.PlayerCompany == null)
            {
                if (_headerLeft != null) _headerLeft.text = "EMPIRE OS - aguardando simulação";
                return;
            }

            if (_lastMessage != boot.LastSaveMessage)
            {
                _lastMessage = boot.LastSaveMessage;
                if (!string.IsNullOrWhiteSpace(_lastMessage)) _actionFeedback.text = _lastMessage;
            }
            Company c = boot.PlayerCompany;
            SimulationClock clock = boot.Clock;
            ProductInstance selected = boot.SelectedProduct;
            bool games=c.SectorId=="GameDevelopment";
            _tabs[2].text=games?"Estúdio":"Produtos";
            _primaryAction.text=games?"Criar jogo":"Criar produto";
            _quickCreate.text=games?"Criar jogo":"Criar";
            _title.text=_tabs[_activePage].text;
            _founderLabel.text=boot.Career.PlayerName;
            _sectorLabel.text=boot.GetCurrentSectorModule()?.Descriptor.Name ?? c.SectorId;
            _headerLeft.text=c.Name;
            _headerRight.text=clock.GetFormattedDate();
            for (int i=0; i<_rates.Length;i++)
                _speeds[i].color=_rates[i]==clock.Speed?Cyan:Muted;
            _chosenProduct.text=selected?.Name ?? "Sem produto";
            _sb.Clear();
            var news=boot.News.Items;
            for (int i=news.Count-1;i>=0 && i>=news.Count-3;i--)
                _sb.AppendLine($"<color=#60D7E6>{news[i].Date:dd/MM}</color>   {news[i].Headline}\n");
            _dashboardFeed.text=news.Count==0?"Nenhuma notícia.":_sb.ToString();

            switch (_activePage)
            {
                case 0: RefreshDashboard(boot, c); break;
                case 1: RefreshFinance(c); break;
                case 2: RefreshProducts(boot, selected); break;
                case 3: RefreshInvestments(boot, c); break;
                case 4: RefreshHr(boot, c); break;
                case 5: RefreshRisk(c); break;
                case 6: RefreshExchange(boot); break;
                case 7: RefreshResearch(boot, c); break;
            }
        }

        private void RefreshFinance(Company c)
        {
            _sb.Clear();
            _sb.AppendLine("<b>Resultado mensal</b>\n");
            _sb.AppendLine($"Receita   {BrMoney(c.MonthlyRevenue)}      Despesas   {BrMoney(c.MonthlyExpenses)}      Resultado   {BrMoney(c.MonthlyProfit())}");
            _sb.AppendLine($"\nCaixa   {BrMoney(c.CashOnHand)}      Dívida   {BrMoney(c.TotalDebt)}");
            _sb.AppendLine($"Ativos   {BrMoney(c.Ledger.TotalAssets())}      Passivos   {BrMoney(c.Ledger.TotalLiabilities())}");
            _sb.AppendLine("\n<b>Últimos lançamentos</b>\n");
            var journal = c.Ledger.Journal;
            for (int i = journal.Count - 1; i >= 0 && i >= journal.Count - 25; i--)
            {
                var entry = journal[i];
                _sb.AppendLine($"{entry.Date:dd/MM/yyyy}     {BrMoney(entry.TotalDebits())}     {entry.Description}");
            }
            _financeText.text = _sb.ToString() + "\n";
        }

        private void RefreshInvestments(GameBootstrap boot, Company c)
        {
            RefreshInvestmentCatalog(boot);
            _sb.Clear();
            var inv = boot.SelectedInvestment;
            if (inv != null)
            {
                _sb.AppendLine($"<b>{inv.Name}</b>    {inv.DepartmentId}    Risco {inv.Risk:P0}");
                _sb.AppendLine($"{inv.MinCost} a {inv.MaxCost}    {inv.MinDays} a {inv.MaxDays} dias");
                _sb.AppendLine($"{inv.Goal}\n{inv.ExpectedBenefit}");
                _sb.AppendLine($"Atributos    {Summarize(inv.AffectedAttributes)}");
            }
            _sb.AppendLine("\n<b>Investimentos da empresa</b>");
            foreach (var order in boot.Simulation.Investments)
                if (order.CompanyId == c.Id)
                    _sb.AppendLine($"{order.InvestmentDefinitionId}    {order.Status}    {order.Progress:0}%    {order.ElapsedDays}/{order.DeadlineDays} dias    {order.Budget}");
            _sb.AppendLine("\n<b>Ordens por departamento</b>");
            foreach (var project in boot.Simulation.Projects)
                if (project.CompanyId == c.Id)
                    _sb.AppendLine($"{project.Name}    {project.Status}    {project.Progress:0}%    {project.Spent} de {project.Budget}");
            _investmentsText.text = _sb.ToString() + "\n";
        }

        private void RefreshHr(GameBootstrap boot, Company c)
        {
            var sim = boot.Simulation;
            _sb.Clear();
            _sb.AppendLine($"<b>Equipe</b>    {sim.CountEmployees(c.Id)} pessoas    Folha mensal {sim.Hr.MonthlyPayroll(c, sim.Employees).ToRawString()}\n");
            foreach (var e in sim.Employees)
                if (e.CompanyId == c.Id && e.IsEmployed)
                    _sb.AppendLine($"<b>{e.Name}</b>    {e.RoleId}    {e.Seniority}    {e.Salary.ToRawString()}\n{e.DepartmentId}    Moral {e.Morale:0}/100    Produtividade {e.Productivity:0}/100\n");
            _hrText.text = _sb.ToString() + "\n";
        }

        private static string Summarize(string[] values) =>
            values == null || values.Length == 0 ? "—" : string.Join(", ", values);

        private readonly struct RectAnchors
        {
            public readonly Vector2 Min, Max, Start, End;
            public RectAnchors(Vector2 min, Vector2 max, Vector2 start, Vector2 end)
            {
                Min = min;
                Max = max;
                Start = start;
                End = end;
            }
        }

        private static RectAnchors Stretch() => new RectAnchors(Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

        private static Canvas CreateCanvas(string name, Transform parent, int order)
        {
            var go = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.transform.SetParent(parent, false);
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = order;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            scaler.referenceResolution = new Vector2(1600, 1000);
            return canvas;
        }

        private static GameObject CreateRect(Transform parent, string name, RectAnchors bounds)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = bounds.Min;
            rect.anchorMax = bounds.Max;
            rect.offsetMin = bounds.Start;
            rect.offsetMax = bounds.End;
            return go;
        }

        private static GameObject CreatePanel(Transform parent, string name, RectAnchors bounds, Color color)
        {
            var go = CreateRect(parent, name, bounds);
            go.AddComponent<Image>().color = color;
            return go;
        }

        private static Text CreateText(Transform parent, string name, RectAnchors bounds, int size,
            TextAnchor alignment, Color color, bool bold = false)
        {
            var label = CreateRect(parent, name, bounds).AddComponent<Text>();
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.fontSize = size;
            label.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            label.alignment = alignment;
            label.color = color;
            label.raycastTarget = false;
            return label;
        }
    }
}