using System;
using Empire.Core;
using Empire.Finance;
using Empire.Companies;
using Empire.Products;

namespace Empire.Products
{
    [Serializable]
    public sealed class GameProject
    {
        public int Genre, Platform, Engine, Art, Audience, Scope, World, Realism, Model, Funding=1, Schedule=1, Focus;
        public bool Campaign=true, Online;
        public int Days, Bugs, Critics, Players, Updates, DLC, Months, UpdateType, UpdateDay;
        public int Wishlist, ReviewBombs, Seasons;
        public long Spent, UpdateCost, LastRevenue;
        public float Progress, Effort, TestEffort;
        public string Blocked="", Sentiment="Sem avaliação";
        public static readonly string[] Genres={"Ação","Aventura","RPG","Simulação","Estratégia","Corrida","Esportes","Terror","Mundo aberto","Luta","FPS","Casual"};
        public static readonly string[] Platforms={"PC","Console","Mobile","Multiplataforma"};
        public static readonly string[] Models={"Premium","Gratuito + itens","Assinatura","Licenciamento"};
        public static readonly string[] Phases={"Pré-produção","Protótipo","Produção","Alpha","Beta","Otimização","Testes","Pronto"};
        public static readonly string[] Tasks={"","Correção","DLC","Expansão","Temporada"};
        public static readonly int[] TaskDays={0,7,14,28,21};
        public static readonly int[] TaskPrices={0,4000,15000,45000,22000};
        static readonly string[] Needs={"gameplay","story","story","physics","ai","physics","animation","audio","content","animation","performance","ui"};
        public int Phase => Progress<10?0:Progress<22?1:Progress<65?2:Progress<76?3:Progress<86?4:Progress<94?5:Progress<100?6:7;
        public int Work => (Scope==0?24:Scope==1?55:110) + World*10 + Realism*6 + (Online?15:0) + (Campaign?6:0)
            + (Platform==3?18:0) + (Engine==2?18:0) + Art*3 + (Genre==8?20:0);
        public int Deadline => (Scope==0?40:Scope==1?80:150)*(Schedule+2)/3;
        public long Budget => (long)Work*(Scope==0?650:Scope==1?1300:2400)*(Funding+2)*100/3;
        public float FeatureFit => (Genre==11 && Platform==2 || Genre==10 && Online || Genre==2 && Campaign || Genre==8 && World==2 ? 1.18f:1f)
            * (Audience==0 && (Genre==7 || Genre==10)?0.72f:1f);
        public static int CurrentHotGenreIndex(int month) => Math.Abs(month - 1) % Genres.Length;
        public static string CurrentHotGenre(int month) => Genres[CurrentHotGenreIndex(month)];
        public static float Stat(ProductInstance p,string id) => p.GetAttribute(id)?.Value ?? 30f;
        static void Add(ProductInstance p,string id,float amount) => p.SetAttribute(id,Math.Clamp(Stat(p,id)+amount,0,100));
        public void Initialize(ProductInstance product)
        {
            Add(product,"graphics",Art*6+Realism*4);
            Add(product,"performance",Engine==0?10-Realism*5:Engine==1?-Realism*5:14-Realism*5);
            Add(product,"content",Scope*8+World*6);
            Add(product,"story",Campaign?12:-8);
            Add(product,"originality",Engine==2?14:3);
            Add(product,"multiplayer",Online?14:0);
            Bugs=Work/4+(Online?7:0)+World*3;
        }
        public void Advance(ProductInstance p,float step,float skill,float qa)
        {
            float next=Math.Min(100,Progress+step);
            float gain=next-Progress;
            Effort+=gain*skill;
            TestEffort+=gain*(qa+(Focus==2?1.6f:0f)+(next>75?1.25f:0f));
            int removed=(int)(TestEffort/6);
            TestEffort-=removed*6;
            Bugs=Math.Max(0,Bugs-removed);
            float output=gain*(.18f+.055f*Funding+.05f*skill);
            Add(p,"gameplay",output);
            Add(p,Needs[Genre],output*.55f);
            Add(p,"stability",output*(Focus==2?1.5f:.7f));
            Add(p,Focus==0?"content":Focus==1?"originality":"performance",output*.68f);
            // Wishlists crescem mais rápido após Alpha/Beta conforme a qualidade sobe.
            float hypeRate = next >= 65f ? 320f : next >= 22f ? 140f : 55f;
            Wishlist += Math.Max(10, (int)Math.Round(gain * hypeRate * (0.5f + p.QualityScore / 100f)));
            Progress=next;
            p.QualityScore=InvestmentEngine.ComputeQualityScore(p);
        }
        public void Review(ProductInstance p,Company c)
        {
            float quality=(Stat(p,"gameplay")*2+Stat(p,Needs[Genre])*2+Stat(p,"stability")+Stat(p,"originality")+p.ComputeAverageAttribute())/7;
            float penalty=(100-Progress)*.78f + Math.Min(25,Bugs*.75f);
            Critics=Math.Clamp((int)(quality+13+Effort*.035f-penalty),1,100);
            int bombPenalty = 0;
            if (Bugs >= 18) { bombPenalty = 12; ReviewBombs++; }
            Players=Math.Clamp((int)(Critics*.7f+Stat(p,"performance")*.3f+5-Bugs*.4f-bombPenalty),1,100);
            Sentiment = Players >= 85 ? "Extremamente positivo" : Players >= 72 ? "Muito positivo" : Players >= 58 ? "Positivo" : Players >= 42 ? "Misto" : "Negativo";
            c.Reputation=Math.Clamp(c.Reputation+(Players-60)*.15f,0,100);
        }
        public void FinishUpdate(ProductInstance p)
        {
            int kind=UpdateType;
            Updates++;
            if (kind==4) Seasons++;
            else if (kind>1) DLC+=kind-1;
            Bugs=Math.Max(0,Bugs-(kind==1?15:3));
            Add(p,kind==1?"stability":"content",kind==3?18:kind==4?14:10);
            Add(p,kind==1?"performance":"retention",kind==4?15:8);
            Players=Math.Min(100,Players+(kind==1?6:kind==2?4:kind==4?8:9));
            if (kind==4) Wishlist += 4500;
            Sentiment = Players >= 85 ? "Extremamente positivo" : Players >= 72 ? "Muito positivo" : Players >= 58 ? "Positivo" : Players >= 42 ? "Misto" : "Negativo";
            p.QualityScore=InvestmentEngine.ComputeQualityScore(p);
            p.Version="1."+Updates;
            UpdateType=UpdateDay=0;
        }
        public float Reach(ProductInstance p, int month = 0)
        {
            float access=Platform==3?1.55f:Platform==2?1.22f:Platform==1?.88f:1;
            float decay=Model==0?Math.Max(.22f,1.35f-Months*.12f):Math.Max(.6f,1-Months*.025f);
            float trendBoost = (month >= 1 && Genre == CurrentHotGenreIndex(month)) ? 1.22f : 1.0f;
            float wishBoost = 1f + Math.Min(0.60f, Wishlist / 50000f);
            float seasonBoost = 1f + Math.Min(0.45f, Seasons * 0.12f);
            return FeatureFit*access*decay*trendBoost*wishBoost*seasonBoost*(.24f+Players*.009f+Critics*.004f)*(.7f+Stat(p,"performance")*.006f)
                *(Model==1?3.2f:Model==2?1.25f:Model==3?.55f:1)*(1+Math.Min(5,DLC)*.09f);
        }
    }
}

namespace Empire.Companies
{
    public sealed partial class SimulationController
    {
        public ProductInstance StartGame(Company c,string title,GameProject design,DateTime date)
        {
            if(c.SectorId!="GameDevelopment" || string.IsNullOrWhiteSpace(title) || design==null || design.Days!=0 ||
                design.Progress!=0 || Products.Exists(p=>ReferenceEquals(p.Game,design)) || c.CashOnHand.Cents<design.Budget)
                throw new InvalidOperationException("Revise o projeto e o saldo disponível.");
            var p=CreateProduct(c,title.Trim(),"1.0");
            p.Game=design;
            p.CreatedAt=date;
            design.Initialize(p);
            if(design.Budget>0)
            {
                var upfront=Money.FromCents(design.Budget);
                c.Ledger.Post(date,"Produção: "+p.Name,"GAME-"+p.Id.Value,
                    new LedgerEntryLine("5400",upfront,Money.Zero,"Desenvolvimento"),
                    new LedgerEntryLine("1000",Money.Zero,upfront,"Caixa"));
                c.CashOnHand=c.Ledger.GetBalance("1000");
                design.Spent=design.Budget;
            }
            return p;
        }

        public bool ScheduleUpdate(ProductInstance p,int type)
        {
            if(p?.Game==null || p.Status!=ProductStatus.Launched || type<1 || type>4 || p.Game.UpdateType!=0) return false;
            var c=FindCompany(p.CompanyId);
            long priceCents=(long)GameProject.TaskPrices[type]*100;
            if(c==null || c.Ledger.GetBalance("1000").Cents<priceCents)return false;
            if(priceCents>0)
            {
                var amount=Money.FromCents(priceCents);
                c.Ledger.Post(DateTime.UtcNow,GameProject.Tasks[type]+" • "+p.Name,"GAME-"+p.Id.Value,
                    new LedgerEntryLine("5400",amount,Money.Zero,"Desenvolvimento"),
                    new LedgerEntryLine("1000",Money.Zero,amount,"Caixa"));
                c.CashOnHand=c.Ledger.GetBalance("1000");
            }
            p.Game.UpdateType=type;
            p.Game.UpdateDay=0;
            p.Game.UpdateCost=priceCents;
            return true;
        }

        private void AdvanceGames(DateTime date)
        {
            foreach(var p in Products)
            {
                var g=p.Game;
                if(g==null || (p.Status!=ProductStatus.InDevelopment && (p.Status!=ProductStatus.Launched || g.UpdateType==0)))continue;
                var c=FindCompany(p.CompanyId);
                if(c==null || c.Status==CompanyStatus.Bankrupt || c.Status==CompanyStatus.Closed)continue;
                bool updating=g.UpdateType!=0;
                if(!updating && g.Progress>=100)continue;
                int projects=Products.FindAll(x=>x.CompanyId==p.CompanyId && x.Game!=null && (x.Game.UpdateType>0 ||
                    (x.Status==ProductStatus.InDevelopment && x.Game.Progress<100))).Count;
                float skill=0,qa=0;
                foreach(var e in Employees)
                {
                    if(e.CompanyId!=c.Id || !e.IsEmployed)continue;
                    float value=e.EffectiveOutput()/Math.Max(1,projects);
                    skill+=value*(e.RoleId=="gd_programmer" || e.RoleId=="gd_producer"?1.4f:1f);
                    if(e.RoleId=="gd_qa")qa+=value*2;
                }
                skill=Math.Min(4,skill);
                float step=100f*(.76f+skill*.31f)*(g.Focus==1?.81f:g.Focus==2?.86f:1f)/g.Work;
                int kind=g.UpdateType;
                long fullUpdate=(long)GameProject.TaskPrices[kind]*100;
                long due=updating ? Math.Max(0,fullUpdate-g.UpdateCost) : Math.Max(0,g.Budget-g.Spent);
                if(!updating)g.Days++;
                if(due>0 && c.CashOnHand.Cents<due){g.Blocked="Sem caixa • produção suspensa";continue;}
                g.Blocked="";
                if(due>0)
                {
                    var amount=Money.FromCents(due);
                    c.Ledger.Post(date,(updating?GameProject.Tasks[kind]:"Produção")+" • "+p.Name,"GAME-"+p.Id.Value,
                        new LedgerEntryLine("5400",amount,Money.Zero,"Desenvolvimento"),
                        new LedgerEntryLine("1000",Money.Zero,amount,"Caixa"));
                    c.CashOnHand=c.Ledger.GetBalance("1000");
                }
                if(updating)
                {
                    g.UpdateCost+=due;
                    if(++g.UpdateDay>=GameProject.TaskDays[kind])g.FinishUpdate(p);
                }
                else
                {
                    g.Spent+=due;
                    g.Advance(p,step,skill,qa);
                    if(g.Days==g.Deadline+1 && g.Progress<100)c.Reputation=Math.Max(0,c.Reputation-2);
                }
            }
        }
    }
}
