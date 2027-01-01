using System;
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
        public bool MenuVisible => Liquidated || _setup || _phone || _paused || _studio || _hiring;
        private bool _setup, _phone, _paused;
        private string _founder = "", _company = "", _country = "Brasil", _city = "São Paulo", _nationality = "Brasileira";
        private int _sector, _origin, _difficulty = 1, _year = 2026, _allocation = 80;
        private bool _ironman;
        private static readonly string[] Origins = {"Empreendedor", "Trabalhador", "Endividado", "Herdeiro", "Investidor", "Milionário"};
        private static readonly string[] Difficulties = {"Fácil", "Normal", "Difícil", "Realista"};
        private static readonly string[] Industries = {"IA", "Automóveis", "Smartphones", "Jogos", "Chips", "Banco", "Varejo"};
        private static readonly decimal[] OriginFactors = {1m, .8m, .9m, 2m, 1.4m, 4m};
        private static readonly decimal[] DifficultyFactors = {1.5m, 1m, .8m, .6m};

        public static decimal StartingFunds(SectorDescriptor sector, int difficulty, int origin)
        {
            decimal amount = GetSectorStarterCapital(sector.Id) * OriginFactors[origin] * DifficultyFactors[difficulty];
            return Math.Max(sector.SuggestedMinCapital.ToUnits(), amount);
        }

        public void OpenSetup()
        {
            if (InSetup && !MenuVisible) _setup = true;
        }

        private bool HandleMenus()
        {
            if (Liquidated) return true;
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (_studio || _hiring) _studio = _hiring = false;
                else if (_setup) _setup = false;
                else if (_phone) _phone = false;
                else _paused = !_paused;
                return true;
            }
            if (!_studio && !_hiring && !_setup && !_paused && Input.GetKeyDown(KeyCode.Tab)) _phone = !_phone;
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
            _setup = false;
            Clock.Resume();
            LastSaveMessage = "Empresa fundada. Contrate sua equipe e crie seu primeiro produto.";
            FindAnyObjectByType<EmpireOSController>()?.SetOpen(true);
        }

        private static string Field(float x, float y, string title, string value, float width)
        {
            GUI.Label(new Rect(x,y,width,24),title);
            return GUI.TextField(new Rect(x,y+24,width,34),value,36).Replace("<","").Replace(">","");
        }

        private void OnGUI()
        {
            if (!InSetup && !MenuVisible) return;
            float scale = Mathf.Min(Screen.width / 1100f, Screen.height / 720f);
            GUI.matrix = Matrix4x4.TRS(new Vector3((Screen.width-1100*scale)/2,(Screen.height-720*scale)/2,0),Quaternion.identity,Vector3.one*scale);
            GUI.depth = -100;
            var title = new GUIStyle(GUI.skin.label) { fontSize=23, fontStyle=FontStyle.Bold };
            title.normal.textColor = new Color(.34f,.91f,.72f);
            if (!MenuVisible)
            {
                GUI.Box(new Rect(230,604,640,72),"");
                GUI.Label(new Rect(250,612,600,28),"EMPIRE    /    Primeiro dia",title);
                GUI.Label(new Rect(250,646,610,24),"WASD para andar   •   Aproxime-se da mesa e pressione E para fundar ou carregar uma empresa.");
                return;
            }
            GUI.color = new Color(.035f,.075f,.105f,.99f);
            GUI.DrawTexture(new Rect(40,24,1020,672),Texture2D.whiteTexture);
            GUI.color = Color.white;
            if (Liquidated) { DrawRestart(title); return; }
            if (_studio || _hiring) { DrawOperations(title); return; }
            GUI.Label(new Rect(76,51,760,38),_paused ? "EMPIRE    /    Pausa" : _phone ? "EMPIRE    /    Celular" : "EMPIRE    /    Registro empresarial",title);
            if (GUI.Button(new Rect(916,50,108,34),"Voltar   Esc")) { _paused=_setup=_phone=false; return; }
            if (_paused || _phone)
            {
                GUI.Label(new Rect(76,130,900,120), InSetup ? "Use o computador na mesa para iniciar sua carreira." :
                    $"{Career.PlayerName}   /   {PlayerCompany.Name}     •     {Clock.CurrentDate:dd/MM/yyyy}\n\nCaixa da empresa     {PlayerCompany.CashOnHand.ToRawString()}\nReserva pessoal     {Money.FromCents(Career.PersonalCashCents).ToRawString()}\nDívida pessoal     {Money.FromCents(Career.PersonalDebtCents).ToRawString()}");
                GUI.Label(new Rect(76,265,900,60),"E   Computador      Tab   Celular      Ctrl   Cursor      Shift   Correr      Espaço   Pausar tempo\nPage Down   Avançar um dia      Page Up   Avançar uma semana      F5   Salvar      F9   Carregar");
                if (!InSetup && _paused && GUI.Button(new Rect(76,350,200,42),"Salvar no slot 1")) QuickSave();
                if (_phone && !InSetup && Career.PersonalCashCents > 0)
                {
                    Money amount = Money.FromCents(Math.Min(5000000L, Career.PersonalCashCents));
                    if (GUI.Button(new Rect(76,350,440,42),"Aportar " + amount.ToRawString() + " da reserva na empresa"))
                    {
                        PlayerCompany.Ledger.Post(Clock.CurrentDate, "Aporte do fundador", "CAPITAL",
                            new LedgerEntryLine("1000", amount, Money.Zero, "Caixa"),
                            new LedgerEntryLine("3000", Money.Zero, amount, "Capital social"));
                        Career.PersonalCashCents -= amount.Cents;
                        BankruptcySystem.Evaluate(PlayerCompany, Clock.CurrentDate, closing: false);
                        LastSaveMessage = "Aporte registrado no caixa e no capital social.";
                    }
                }
                GUI.Label(new Rect(76,410,900,40),LastSaveMessage);
                return;
            }
            _founder=Field(76,105,"Fundador",_founder,284);
            _company=Field(380,105,"Empresa",_company,322);
            _nationality=Field(722,105,"Nacionalidade",_nationality,302);
            _country=Field(76,176,"País",_country,284);
            _city=Field(380,176,"Cidade",_city,322);
            GUI.Label(new Rect(722,176,300,24),"Ano inicial    " + _year);
            _year=Mathf.RoundToInt(GUI.HorizontalSlider(new Rect(724,211,296,22),_year,1990,2050));
            GUI.Label(new Rect(76,251,250,25),"Origem");
            _origin=GUI.Toolbar(new Rect(76,275,600,34),_origin,Origins);
            GUI.Label(new Rect(700,251,260,25),"Dificuldade");
            _difficulty=GUI.Toolbar(new Rect(700,275,324,34),_difficulty,Difficulties);
            _sector=GUI.Toolbar(new Rect(76,332,948,38),_sector,Industries);
            var sector=Sectors.Get((SectorId)_sector).Descriptor;
            GUI.Label(new Rect(76,384,948,43),sector.Description);
            GUI.Label(new Rect(76,429,948,28),"Risco    " + First(sector.KeyRisks) + "       /       Oportunidade    " + First(sector.KeyOpportunities));
            decimal funds=StartingFunds(sector,_difficulty,_origin);
            decimal min=sector.SuggestedMinCapital.ToUnits();
            _allocation=Mathf.RoundToInt(GUI.HorizontalSlider(new Rect(76,484,320,26),_allocation,0,100));
            decimal budget=Math.Max(min, funds*_allocation/100);
            GUI.Label(new Rect(76,505,948,26),$"Capital disponível   R$ {funds:N0}      •      Empresa   R$ {budget:N0}      •      Reserva pessoal   R$ {funds-budget:N0}");
            GUI.Label(new Rect(416,479,608,26),$"Mínimo do setor   R$ {min:N0}      Dívida pessoal   R$ {(_origin==2?funds/2:0):N0}");
            _ironman=GUI.Toggle(new Rect(76,541,570,28),_ironman," Encerrar carreira em caso de falência pessoal");
            bool valid=!string.IsNullOrWhiteSpace(_founder) && !string.IsNullOrWhiteSpace(_company) && !string.IsNullOrWhiteSpace(_city) && !string.IsNullOrWhiteSpace(_country) && !string.IsNullOrWhiteSpace(_nationality);
            GUI.Label(new Rect(76,578,948,29),LastSaveMessage.Length>0?LastSaveMessage:valid?"Confira o capital antes de registrar.":"Preencha os dados do fundador e da empresa.");
            if (GUI.Button(new Rect(76,621,190,43),"Carregar slot 1")) Continue("slot1");
            if (GUI.Button(new Rect(282,621,190,43),"Carregar automático")) Continue("autosave");
            GUI.enabled=valid;
            GUI.backgroundColor=new Color(.25f,.95f,.68f);
            if (GUI.Button(new Rect(748,621,276,43),"Fundar empresa") && InSetup) Found(sector,funds,budget);
            GUI.enabled=true;
        }

        private void DrawRestart(GUIStyle title)
        {
            GUI.Label(new Rect(76,58,900,42),"Encerramento de " + PlayerCompany.Name,title);
            long available = Math.Max(0L, Career.PersonalCashCents - Career.PersonalDebtCents);
            GUI.Label(new Rect(76,130,900,68),"A empresa continuou insolvente no fechamento. A equipe foi dispensada.\nReserva após dívidas pessoais    " + Money.FromCents(available).ToRawString());
            if (Career.IronmanBankruptcyEndsCareer && available == 0)
            {
                GUI.Label(new Rect(76,230,900,60),"Falência pessoal definitiva. Fim desta carreira.");
                if (GUI.Button(new Rect(76,340,235,42),"Sair do jogo")) Application.Quit();
                return;
            }
            _company = Field(76,234,"Nova empresa",_company,520);
            _sector = GUI.Toolbar(new Rect(76,330,948,38),_sector,Industries);
            var sector = Sectors.Get((SectorId)_sector).Descriptor;
            long cost = sector.SuggestedMinCapital.Cents;
            long loan = Math.Max(0L, cost - available);
            GUI.Label(new Rect(76,402,928,70),"Capital mínimo    " + Money.FromCents(cost).ToRawString() +
                "      /      Novo crédito pessoal necessário    " + Money.FromCents(loan).ToRawString());
            GUI.enabled = !string.IsNullOrWhiteSpace(_company) && (loan == 0 || (available < 10000000L && cost <= 10000000L));
            if (GUI.Button(new Rect(76,500,350,48),loan > 0 ? "Assumir dívida e recomeçar" : "Recomeçar com a reserva"))
            {
                var old = PlayerCompany;
                PlayerCompany = Simulation.CreatePlayerCompany(sector.Id,_company.Trim(),old.Country,old.City,Clock.CurrentDate,Money.FromCents(cost));
                old.IsPlayerControlled = false;
                Career.CompanyId = PlayerCompany.Id.Value;
                Career.PersonalDebtCents = Math.Max(0L, Career.PersonalDebtCents - Career.PersonalCashCents) + loan;
                Career.PersonalCashCents = Math.Max(0L,available-cost);
                Services.Register(PlayerCompany);
                SelectedProductIndex = SelectedInvestmentIndex = 0;
                Clock.Resume();
                LastSaveMessage = "Nova empresa registrada.";
                FindAnyObjectByType<EmpireOSController>()?.SetOpen(true);
            }
            GUI.enabled = true;
            if (loan > 0) GUI.Label(new Rect(76,570,930,54),"Sem capital suficiente, o recomeço financiado está disponível apenas em Jogos, até R$ 100 mil.");
        }

        private static string First(string[] values) => values != null && values.Length>0 ? values[0] : "—";

        private void Continue(string slot)
        {
            QuickLoad(slot);
            if (!InSetup) FindAnyObjectByType<EmpireOSController>()?.SetOpen(true);
        }
    }
}
