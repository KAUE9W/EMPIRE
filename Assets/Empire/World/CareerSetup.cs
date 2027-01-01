using System;
using System.Collections.Generic;
using System.IO;
using Empire.Core;
using Empire.Companies;
using Empire.Finance;
using Empire.Persistence;
using Empire.Sectors;
using Empire.UI;
using UnityEngine;

namespace Empire.World
{
    public sealed partial class GameBootstrap
    {
        public CareerState Career { get; private set; } = new CareerState();
        public bool InSetup => PlayerCompany == null;
        private bool Liquidated => PlayerCompany != null && PlayerCompany.Status == CompanyStatus.Bankrupt;
        public bool MenuVisible => Liquidated || _title || _loadMenu || _setup || _phone || _paused || _studio || _hiring;
        private bool _title = true, _loadMenu, _setup, _phone, _paused;
        private string _founder = "", _company = "", _country = "Brasil", _city = "São Paulo", _nationality = "Brasileira";
        private int _sector, _origin, _difficulty = 1, _year = 2026, _allocation = 80;
        private bool _ironman;
        private Vector2 _saveScroll;
        private static readonly string[] Origins = {"Empreendedor", "Trabalhador", "Endividado", "Herdeiro", "Investidor", "Milionário"};
        private static readonly string[] Difficulties = {"Fácil", "Normal", "Difícil", "Realista"};
        private static readonly string[] Industries = {"IA", "Automóveis", "Smartphones", "Jogos", "Chips", "Banco", "Varejo"};
        private static readonly decimal[] OriginFactors = {1m, .8m, .9m, 2m, 1.4m, 4m};
        private static readonly decimal[] DifficultyFactors = {1.5m, 1m, .8m, .6m};
        private static readonly string[] RandomFounders = {"Lucas Mendes", "Ana Oliveira", "Rafael Costa", "Marina Souza", "Gabriel Rocha", "Sofia Almeida"};
        private static readonly string[] RandomCompanies = {"Nexus", "Vanguard", "Aurora", "Krono", "Solis", "Apex", "Nova", "Atlas"};
        private static readonly string[] RandomSuffixes = {"AI", "Motors", "Mobile", "Studios", "Silicon", "Bank", "Market"};

        // Paleta Nexus dark slate
        private static readonly Color SetupBg = new Color32(14, 17, 23, 250);
        private static readonly Color SetupCard = new Color32(20, 25, 34, 255);
        private static readonly Color SetupCard2 = new Color32(29, 36, 48, 255);
        private static readonly Color SetupBorder = new Color32(38, 48, 66, 255);
        private static readonly Color SetupCyan = new Color32(56, 189, 248, 255);
        private static readonly Color SetupGreen = new Color32(34, 197, 94, 255);
        private static readonly Color SetupWarn = new Color32(249, 115, 22, 255);
        private static readonly Color SetupMuted = new Color32(148, 163, 184, 255);

        public static decimal StartingFunds(SectorDescriptor sector, int difficulty, int origin)
        {
            decimal amount = GetSectorStarterCapital(sector.Id) * OriginFactors[origin] * DifficultyFactors[difficulty];
            return Math.Max(sector.SuggestedMinCapital.ToUnits(), amount);
        }

        public void OpenSetup()
        {
            if (InSetup) { _title = _loadMenu = false; _setup = true; }
        }

        private bool HandleMenus()
        {
            if (Liquidated) return true;
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (_studio || _hiring) _studio = _hiring = false;
                else if (_loadMenu) { _loadMenu = false; if (InSetup) _title = true; }
                else if (_setup) { _setup = false; if (InSetup) _title = true; }
                else if (_title) return true;
                else if (_phone) _phone = false;
                else _paused = !_paused;
                return true;
            }
            if (!_title && !_loadMenu && !_studio && !_hiring && !_setup && !_paused && Input.GetKeyDown(KeyCode.Tab)) _phone = !_phone;
            return InSetup || MenuVisible;
        }

        private void Found(SectorDescriptor sector, decimal funds, decimal budget)
        {
            var date = new DateTime(_year, 1, 1, 8, 0, 0, DateTimeKind.Utc);
            Clock.SetDate(date);
            PlayerCompany = Simulation.CreatePlayerCompany(sector.Id, _company.Trim(), _country.Trim(), _city.Trim(), date, Money.FromUnits(budget));
            Career = new CareerState
            {
                PlayerName = _founder.Trim(), Nationality = _nationality.Trim(), Country = _country.Trim(),
                City = _city.Trim(), Origin = Origins[_origin], Difficulty = Difficulties[_difficulty],
                CompanyId = PlayerCompany.Id.Value, YearStarted = _year, IronmanBankruptcyEndsCareer = _ironman,
                PersonalCashCents = Money.FromUnits(funds - budget).Cents,
                PersonalDebtCents = _origin == 2 ? Money.FromUnits(funds / 2).Cents : 0
            };
            Services.Register(PlayerCompany);
            Competitors.EnsureDefaultCompetitors(Simulation, date);
            News.Add(date, "empresa", PlayerCompany.Name + " iniciou as operações", Career.PlayerName + " • " + sector.Name, Career.CompanyId);
            _title = _loadMenu = _setup = false;
            Clock.Resume();
            LastSaveMessage = "Empresa fundada. Contrate sua equipe e crie seu primeiro produto.";
            FindAnyObjectByType<EmpireOSController>()?.SetOpen(true);
        }

        private struct SaveSlotInfo
        {
            public string Slot;
            public DateTime ModifiedLocal;
            public long SizeBytes;
        }

        private static List<SaveSlotInfo> ListSavedSlots()
        {
            var list = new List<SaveSlotInfo>();
            try
            {
                string dir = SaveService.DefaultSaveDirectory;
                if (!Directory.Exists(dir)) return list;
                var files = Directory.GetFiles(dir, "*.json");
                Array.Sort(files, (a, b) => File.GetLastWriteTimeUtc(b).CompareTo(File.GetLastWriteTimeUtc(a)));
                for (int i = 0; i < files.Length; i++)
                {
                    var fi = new FileInfo(files[i]);
                    list.Add(new SaveSlotInfo
                    {
                        Slot = Path.GetFileNameWithoutExtension(files[i]),
                        ModifiedLocal = fi.LastWriteTime,
                        SizeBytes = fi.Length
                    });
                }
            }
            catch { }
            return list;
        }

        private static void FillRect(Rect r, Color c)
        {
            Color prev = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = prev;
        }

        private static void Card(Rect r, Color fill, Color border)
        {
            FillRect(r, border);
            FillRect(new Rect(r.x + 1, r.y + 1, r.width - 2, r.height - 2), fill);
        }

        private static bool StyledButton(Rect r, string label, bool active = false, bool primary = false, bool enabled = true, int fontSize = 14)
        {
            Color bg = !enabled ? new Color32(29, 36, 48, 160)
                : primary ? SetupGreen
                : active ? SetupCyan
                : SetupCard2;
            if (enabled && r.Contains(Event.current.mousePosition))
                bg = Color.Lerp(bg, Color.white, 0.14f);
            FillRect(r, bg);
            var st = new GUIStyle(GUI.skin.label)
            {
                fontSize = fontSize,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };
            st.normal.textColor = !enabled ? SetupMuted : (primary || active) ? new Color32(10, 14, 20, 255) : Color.white;
            GUI.Label(r, label, st);
            return enabled && GUI.Button(r, GUIContent.none, GUIStyle.none);
        }

        private static int StyledToolbar(Rect r, int selected, string[] labels, int fontSize = 13)
        {
            float gap = 6f;
            float w = (r.width - gap * (labels.Length - 1)) / labels.Length;
            for (int i = 0; i < labels.Length; i++)
            {
                Rect br = new Rect(r.x + i * (w + gap), r.y, w, r.height);
                if (StyledButton(br, labels[i], active: selected == i, fontSize: fontSize))
                    selected = i;
            }
            return selected;
        }

        private static void LabelText(Rect r, string text, Color color, int size = 14, bool bold = false, TextAnchor align = TextAnchor.MiddleLeft)
        {
            var st = new GUIStyle(GUI.skin.label)
            {
                fontSize = size,
                fontStyle = bold ? FontStyle.Bold : FontStyle.Normal,
                alignment = align,
                wordWrap = true,
                richText = false
            };
            st.normal.textColor = color;
            GUI.Label(r, text, st);
        }

        private static string Field(float x, float y, string title, string value, float width)
        {
            LabelText(new Rect(x, y, width, 22), title, SetupMuted, 13, true);
            return GUI.TextField(new Rect(x, y + 22, width, 34), value, 36).Replace("<", "").Replace(">", "");
        }

        private void OnGUI()
        {
            if (!InSetup && !MenuVisible) return;
            float scale = Mathf.Min(Screen.width / 1100f, Screen.height / 720f);
            GUI.matrix = Matrix4x4.TRS(new Vector3((Screen.width - 1100 * scale) / 2, (Screen.height - 720 * scale) / 2, 0), Quaternion.identity, Vector3.one * scale);
            GUI.depth = -100;
            var title = new GUIStyle(GUI.skin.label) { fontSize = 23, fontStyle = FontStyle.Bold };
            title.normal.textColor = SetupCyan;

            if (!MenuVisible)
            {
                Card(new Rect(230, 604, 640, 72), SetupCard, SetupBorder);
                LabelText(new Rect(250, 612, 600, 28), "EMPIRE    /    Escritório", SetupCyan, 19, true);
                LabelText(new Rect(250, 642, 610, 24), "WASD para andar   •   Aproxime-se da mesa e pressione E para abrir o EmpireOS.", SetupMuted, 13);
                return;
            }

            if (_title && InSetup && !Liquidated)
            {
                DrawTitleScreen();
                return;
            }

            if (_loadMenu && !Liquidated)
            {
                DrawLoadScreen();
                return;
            }

            Card(new Rect(40, 24, 1020, 672), SetupBg, SetupBorder);
            if (Liquidated) { DrawRestart(title); return; }
            if (_studio || _hiring) { DrawOperations(title); return; }

            if (_paused || _phone)
            {
                LabelText(new Rect(76, 48, 760, 38), _paused ? "EMPIRE    /    Pausa" : "EMPIRE    /    Celular", SetupCyan, 23, true);
                if (StyledButton(new Rect(908, 48, 116, 36), "Voltar  Esc")) { _paused = _phone = false; return; }
                LabelText(new Rect(76, 124, 900, 120), InSetup ? "Use o computador na mesa para iniciar sua carreira." :
                    $"{Career.PlayerName}   /   {PlayerCompany.Name}     •     {Clock.CurrentDate:dd/MM/yyyy}\n\nCaixa da empresa     {PlayerCompany.CashOnHand.ToRawString()}\nReserva pessoal     {Money.FromCents(Career.PersonalCashCents).ToRawString()}\nDívida pessoal     {Money.FromCents(Career.PersonalDebtCents).ToRawString()}", Color.white, 16);
                LabelText(new Rect(76, 265, 900, 60), "E   Computador      Tab   Celular      Ctrl   Cursor      Shift   Correr      Espaço   Pausar tempo\n1   Pausa      2   1x      3   2x      4   3x      F5   Salvar      F9   Carregar", SetupMuted, 14);
                if (!InSetup && _paused)
                {
                    if (StyledButton(new Rect(76, 350, 200, 42), "Salvar no slot 1", primary: true)) QuickSave();
                    if (StyledButton(new Rect(292, 350, 200, 42), "Carregar jogo")) { _paused = false; _loadMenu = true; }
                }
                if (_phone && !InSetup && Career.PersonalCashCents > 0)
                {
                    Money amount = Money.FromCents(Math.Min(5000000L, Career.PersonalCashCents));
                    if (StyledButton(new Rect(76, 350, 440, 42), "Aportar " + amount.ToRawString() + " da reserva na empresa", primary: true))
                    {
                        PlayerCompany.Ledger.Post(Clock.CurrentDate, "Aporte do fundador", "CAPITAL",
                            new LedgerEntryLine("1000", amount, Money.Zero, "Caixa"),
                            new LedgerEntryLine("3000", Money.Zero, amount, "Capital social"));
                        Career.PersonalCashCents -= amount.Cents;
                        BankruptcySystem.Evaluate(PlayerCompany, Clock.CurrentDate, closing: false);
                        LastSaveMessage = "Aporte registrado no caixa e no capital social.";
                    }
                }
                LabelText(new Rect(76, 412, 900, 36), LastSaveMessage, SetupGreen, 14);
                return;
            }

            DrawNewGameSetup();
        }

        private void DrawTitleScreen()
        {
            FillRect(new Rect(0, 0, 1100, 720), new Color32(10, 13, 19, 238));
            Card(new Rect(290, 110, 520, 500), SetupCard, SetupBorder);

            LabelText(new Rect(290, 152, 520, 74), "EMPIRE", SetupCyan, 58, true, TextAnchor.MiddleCenter);
            LabelText(new Rect(290, 224, 520, 28), "SIMULAÇÃO ECONÔMICA & EMPRESARIAL", SetupMuted, 14, true, TextAnchor.MiddleCenter);

            var saves = ListSavedSlots();
            bool hasSave = saves.Count > 0;
            string contLabel = hasSave ? $"Continuar  ({saves[0].Slot})" : "Continuar";

            if (StyledButton(new Rect(350, 286, 400, 54), contLabel, primary: hasSave, enabled: hasSave, fontSize: 18))
            {
                Continue(saves[0].Slot);
                return;
            }
            if (StyledButton(new Rect(350, 356, 400, 54), "Novo jogo", active: !hasSave, fontSize: 18))
            {
                _title = false;
                _loadMenu = false;
                _setup = true;
                LastSaveMessage = "";
                return;
            }
            if (StyledButton(new Rect(350, 426, 400, 54), "Carregar jogo", enabled: hasSave, fontSize: 18))
            {
                _title = false;
                _loadMenu = true;
                LastSaveMessage = "";
                return;
            }
            if (StyledButton(new Rect(350, 496, 400, 48), "Sair", fontSize: 16))
            {
                Application.Quit();
                return;
            }

            string footer = hasSave
                ? $"Último save: {saves[0].Slot}  •  {saves[0].ModifiedLocal:dd/MM/yyyy HH:mm}"
                : "Nenhum save encontrado — comece um novo jogo.";
            LabelText(new Rect(310, 562, 480, 28), footer, SetupMuted, 13, false, TextAnchor.MiddleCenter);
        }

        private void DrawLoadScreen()
        {
            Card(new Rect(150, 68, 800, 584), SetupBg, SetupBorder);
            LabelText(new Rect(186, 94, 540, 40), "EMPIRE    /    Carregar jogo", SetupCyan, 24, true);
            if (StyledButton(new Rect(804, 94, 112, 36), "Voltar  Esc"))
            {
                _loadMenu = false;
                if (InSetup) _title = true;
                return;
            }

            var saves = ListSavedSlots();
            if (saves.Count == 0)
            {
                LabelText(new Rect(186, 260, 728, 60), "Nenhum jogo salvo encontrado.", SetupMuted, 18, false, TextAnchor.MiddleCenter);
                return;
            }

            Rect viewOuter = new Rect(184, 156, 732, 438);
            Rect viewInner = new Rect(0, 0, 708, Math.Max(438, saves.Count * 74));
            _saveScroll = GUI.BeginScrollView(viewOuter, _saveScroll, viewInner);
            for (int i = 0; i < saves.Count; i++)
            {
                var s = saves[i];
                Rect row = new Rect(4, i * 74, 700, 64);
                Card(row, SetupCard, SetupBorder);
                LabelText(new Rect(row.x + 18, row.y + 8, 360, 26), s.Slot, Color.white, 17, true);
                LabelText(new Rect(row.x + 18, row.y + 34, 420, 22),
                    $"{s.ModifiedLocal:dd/MM/yyyy HH:mm}   •   {s.SizeBytes / 1024f:0.#} KB", SetupMuted, 13);
                if (StyledButton(new Rect(row.x + 544, row.y + 13, 138, 38), "Carregar", primary: true, fontSize: 15))
                {
                    Continue(s.Slot);
                    GUI.EndScrollView();
                    return;
                }
            }
            GUI.EndScrollView();
            if (!string.IsNullOrWhiteSpace(LastSaveMessage))
                LabelText(new Rect(186, 606, 728, 28), LastSaveMessage, SetupWarn, 14);
        }

        private void DrawNewGameSetup()
        {
            LabelText(new Rect(72, 44, 640, 38), "EMPIRE    /    Novo jogo", SetupGreen, 24, true);
            if (StyledButton(new Rect(740, 46, 160, 36), "Nome aleatório", active: false, fontSize: 13))
            {
                int ri = UnityEngine.Random.Range(0, RandomFounders.Length);
                int ci = UnityEngine.Random.Range(0, RandomCompanies.Length);
                _founder = RandomFounders[ri];
                _company = RandomCompanies[ci] + " " + RandomSuffixes[_sector];
            }
            if (StyledButton(new Rect(914, 46, 114, 36), "Voltar  Esc")) { _setup = false; _title = true; return; }

            // Linha 1: Identidade
            Card(new Rect(68, 94, 964, 136), SetupCard, SetupBorder);
            _founder = Field(88, 104, "Fundador", _founder, 284);
            _company = Field(392, 104, "Empresa", _company, 314);
            _nationality = Field(726, 104, "Nacionalidade", _nationality, 286);
            _country = Field(88, 166, "País", _country, 284);
            _city = Field(392, 166, "Cidade", _city, 314);
            LabelText(new Rect(726, 166, 286, 22), $"Ano inicial:  {_year}", SetupMuted, 13, true);
            _year = Mathf.RoundToInt(GUI.HorizontalSlider(new Rect(728, 198, 282, 22), _year, 1990, 2050));

            // Linha 2: Origem, Dificuldade e Setor
            LabelText(new Rect(72, 242, 250, 22), "ORIGEM", SetupMuted, 12, true);
            _origin = StyledToolbar(new Rect(72, 264, 608, 36), _origin, Origins, 13);
            LabelText(new Rect(700, 242, 250, 22), "DIFICULDADE", SetupMuted, 12, true);
            _difficulty = StyledToolbar(new Rect(700, 264, 328, 36), _difficulty, Difficulties, 13);

            LabelText(new Rect(72, 312, 250, 22), "SETOR", SetupMuted, 12, true);
            _sector = StyledToolbar(new Rect(72, 334, 956, 40), _sector, Industries, 14);
            var sector = Sectors.Get((SectorId)_sector).Descriptor;

            // Card preview do setor
            Card(new Rect(68, 388, 964, 86), SetupCard, SetupBorder);
            LabelText(new Rect(88, 398, 924, 36), sector.Description, Color.white, 14);
            LabelText(new Rect(88, 438, 450, 26), "Risco:  " + First(sector.KeyRisks), SetupWarn, 13, true);
            LabelText(new Rect(550, 438, 460, 26), "Oportunidade:  " + First(sector.KeyOpportunities), SetupGreen, 13, true);

            // Card capital
            decimal funds = StartingFunds(sector, _difficulty, _origin);
            decimal min = sector.SuggestedMinCapital.ToUnits();
            _allocation = Mathf.RoundToInt(GUI.HorizontalSlider(new Rect(88, 502, 340, 24), _allocation, 0, 100));
            decimal budget = Math.Max(min, funds * _allocation / 100);
            decimal personal = funds - budget;
            decimal debt = _origin == 2 ? funds / 2 : 0;

            Card(new Rect(68, 488, 964, 100), SetupCard, SetupBorder);
            LabelText(new Rect(88, 526, 360, 24), $"Alocação na empresa: {_allocation}%  (mín. R$ {min:N0})", SetupMuted, 13);
            LabelText(new Rect(460, 502, 180, 22), "Capital total", SetupMuted, 12, true);
            LabelText(new Rect(460, 522, 180, 26), $"R$ {funds:N0}", Color.white, 17, true);
            LabelText(new Rect(648, 502, 180, 22), "Caixa empresa", SetupMuted, 12, true);
            LabelText(new Rect(648, 522, 180, 26), $"R$ {budget:N0}", SetupGreen, 17, true);
            LabelText(new Rect(836, 502, 180, 22), debt > 0 ? "Dívida pessoal" : "Reserva pessoal", SetupMuted, 12, true);
            LabelText(new Rect(836, 522, 180, 26), debt > 0 ? $"R$ {debt:N0}" : $"R$ {personal:N0}", debt > 0 ? SetupWarn : SetupCyan, 17, true);
            _ironman = GUI.Toggle(new Rect(88, 556, 500, 26), _ironman, " Encerrar carreira em caso de falência pessoal");

            bool valid = !string.IsNullOrWhiteSpace(_founder) && !string.IsNullOrWhiteSpace(_company) && !string.IsNullOrWhiteSpace(_city) && !string.IsNullOrWhiteSpace(_country) && !string.IsNullOrWhiteSpace(_nationality);
            string msg = LastSaveMessage.Length > 0 ? LastSaveMessage : valid ? "Pronto para fundar sua empresa." : "Preencha Fundador e Empresa (ou clique em Nome aleatório).";
            LabelText(new Rect(72, 600, 620, 30), msg, valid ? SetupGreen : SetupMuted, 14);

            if (StyledButton(new Rect(72, 634, 210, 42), "Carregar jogo")) { _setup = false; _loadMenu = true; return; }
            if (StyledButton(new Rect(740, 626, 288, 50), "Fundar empresa", primary: true, enabled: valid, fontSize: 17) && InSetup)
                Found(sector, funds, budget);
        }

        private void DrawRestart(GUIStyle title)
        {
            LabelText(new Rect(76, 58, 900, 42), "Encerramento de " + PlayerCompany.Name, SetupCyan, 24, true);
            long available = Math.Max(0L, Career.PersonalCashCents - Career.PersonalDebtCents);
            LabelText(new Rect(76, 130, 900, 68), "A empresa continuou insolvente no fechamento. A equipe foi dispensada.\nReserva após dívidas pessoais    " + Money.FromCents(available).ToRawString(), Color.white, 15);
            if (Career.IronmanBankruptcyEndsCareer && available == 0)
            {
                LabelText(new Rect(76, 230, 900, 60), "Falência pessoal definitiva. Fim desta carreira.", SetupWarn, 16, true);
                if (StyledButton(new Rect(76, 340, 235, 42), "Sair do jogo")) Application.Quit();
                return;
            }
            _company = Field(76, 234, "Nova empresa", _company, 520);
            _sector = StyledToolbar(new Rect(76, 330, 948, 38), _sector, Industries);
            var sector = Sectors.Get((SectorId)_sector).Descriptor;
            long cost = sector.SuggestedMinCapital.Cents;
            long loan = Math.Max(0L, cost - available);
            LabelText(new Rect(76, 402, 928, 70), "Capital mínimo    " + Money.FromCents(cost).ToRawString() +
                "      /      Novo crédito pessoal necessário    " + Money.FromCents(loan).ToRawString(), Color.white, 15);
            bool canRestart = !string.IsNullOrWhiteSpace(_company) && (loan == 0 || (available < 10000000L && cost <= 10000000L));
            if (StyledButton(new Rect(76, 500, 350, 48), loan > 0 ? "Assumir dívida e recomeçar" : "Recomeçar com a reserva", primary: true, enabled: canRestart, fontSize: 16))
            {
                var old = PlayerCompany;
                PlayerCompany = Simulation.CreatePlayerCompany(sector.Id, _company.Trim(), old.Country, old.City, Clock.CurrentDate, Money.FromCents(cost));
                old.IsPlayerControlled = false;
                Career.CompanyId = PlayerCompany.Id.Value;
                Career.PersonalDebtCents = Math.Max(0L, Career.PersonalDebtCents - Career.PersonalCashCents) + loan;
                Career.PersonalCashCents = Math.Max(0L, available - cost);
                Services.Register(PlayerCompany);
                SelectedProductIndex = SelectedInvestmentIndex = 0;
                Clock.Resume();
                LastSaveMessage = "Nova empresa registrada.";
                FindAnyObjectByType<EmpireOSController>()?.SetOpen(true);
            }
            if (loan > 0) LabelText(new Rect(76, 570, 930, 54), "Sem capital suficiente, o recomeço financiado está disponível apenas em Jogos, até R$ 100 mil.", SetupMuted, 14);
        }

        private static string First(string[] values) => values != null && values.Length > 0 ? values[0] : "—";

        private void Continue(string slot)
        {
            QuickLoad(slot);
            if (!InSetup)
            {
                _title = _loadMenu = _setup = false;
                FindAnyObjectByType<EmpireOSController>()?.SetOpen(true);
            }
        }
    }
}
