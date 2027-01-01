using System;
using System.Collections.Generic;
using System.Globalization;
using Empire.Companies;
using Empire.Core;
using Empire.Finance;
using Empire.World;
using UnityEngine;
using UnityEngine.UI;

namespace Empire.UI
{
    public sealed partial class EmpireOSController
    {
        private static readonly CultureInfo PtMoney = CultureInfo.GetCultureInfo("pt-BR");
        private static string BrMoney(Money amount) => amount.ToUnits().ToString("C2", PtMoney);

        private static string CompactMoney(decimal value)
        {
            decimal abs = Math.Abs(value);
            if (abs >= 1000000000m) return (value/1000000000m).ToString("0.##", PtMoney) + " bi";
            if (abs >= 1000000m) return (value/1000000m).ToString("0.##", PtMoney) + " mi";
            if (abs >= 10000m) return (value/1000m).ToString("0.##", PtMoney) + " mil";
            return value.ToString("N2", PtMoney);
        }

        private static RectAnchors Bounds(float x, float y, float w, float h, float l, float b, float r, float t)
            => new RectAnchors(new Vector2(x,y), new Vector2(x+w,y+h), new Vector2(l,b), new Vector2(-r,-t));

        private static Text ChartTitle(Transform parent, string title)
        {
            var text = CreateText(parent, "Title", Bounds(0,1,1,0,22,-47,15,12), 20, TextAnchor.MiddleLeft, Text, true);
            text.text = title;
            return text;
        }

        private Text _teamCount, _teamSummary, _productCount, _productSummary, _cashDetail;
        private readonly Text[,] _transactions = new Text[5,3];
        private RectTransform _riskMeter;
        private Plot _wealth, _income, _forecast;
        private Text _riskTag;
        private Image _riskBadge;
        private Ledger _shownLedger;
        private int _shownEntries = -1;

        private void BuildDashboard(GameObject dashboard)
        {
            var root=dashboard.transform;
            var cash=CreatePanel(root,"Tesouraria",Bounds(0,.48f,.30f,.52f,8,8,8,8),Panel).transform;
            Caption(cash,"CAIXA DISPONÍVEL",At(22,16,242,28),15,Muted,true);
            _kpiCash=Caption(cash,"",Bounds(0,1,1,0,22,-102,20,43),34,Text,true);
            var monthly=CreatePanel(cash,"Mês",Bounds(0,.33f,1,.37f,20,0,20,0),Panel2).transform;
            Caption(monthly,"Receita mensal",Bounds(0,.62f,.5f,.36f,13,0,2,0),16,Muted);
            Caption(monthly,"Resultado",Bounds(.5f,.62f,.5f,.36f,9,0,4,0),16,Muted);
            _kpiRevenue=Caption(monthly,"",Bounds(0,.32f,.5f,.32f,13,0,4,0),21,Text,true);
            _kpiProfit=Caption(monthly,"",Bounds(.5f,.32f,.5f,.32f,9,0,8,0),21,Accent,true);
            _cashDetail=Caption(monthly,"",Bounds(0,0,1,.32f,13,4,11,0),15,Muted);
            var risk=Clickable(cash,"Risco",Bounds(0,0,1,.30f,20,18,20,0),Panel,()=>ShowPage(5)).transform;
            Caption(risk,"Risco de falência",Bounds(0,.50f,.54f,.50f,0,0,0,0),16,Text);
            _kpiRisk=Caption(risk,"",Bounds(.49f,.50f,.21f,.50f,0,0,0,0),17,Text,true,TextAnchor.MiddleCenter);
            _riskBadge=CreatePanel(risk,"Status",Bounds(.71f,.75f,.29f,0,0,-14,0,-14),Panel2).GetComponent<Image>();
            _riskTag=Caption(_riskBadge.transform,"",Stretch(),14,Accent,true,TextAnchor.MiddleCenter);
            var track=CreatePanel(risk,"Escala",Bounds(0,.24f,1,0,0,-4,0,-4),Panel2);
            _riskMeter=(RectTransform)CreatePanel(track.transform,"Nível",Stretch(),Accent).transform;

            _income=new Plot(root,Bounds(.30f,.48f,.49f,.52f,8,8,8,8),"Fluxo mensal");
            _wealth=new Plot(root,Bounds(0,0,.39f,.48f,8,8,8,8),"Patrimônio líquido");
            BuildCountPanel(root,.74f,"Equipe",4,out _teamCount,out _teamSummary);
            BuildCountPanel(root,.48f,"Portfólio",2,out _productCount,out _productSummary);

            var recent=CreatePanel(root,"Movimentos",Bounds(.39f,0,.40f,.48f,8,8,8,8),Panel).transform;
            ChartTitle(recent,"Transações recentes");
            Command(recent,"Ver todas",FromRight(18,13,94,34),b=>ShowPage(1));
            var rows=CreateRect(recent,"Extrato",Bounds(0,0,1,1,20,10,20,62)).transform;
            Caption(rows,"Data",Bounds(0,.86f,.16f,.14f,0,0,0,0),15,Muted);
            Caption(rows,"Lançamento",Bounds(.16f,.86f,.48f,.14f,0,0,0,0),15,Muted);
            Caption(rows,"Caixa",Bounds(.64f,.86f,.36f,.14f,0,0,0,0),15,Muted,false,TextAnchor.MiddleRight);
            for(int i=0;i<5;i++)
            {
                float y=.86f-(i+1)*.172f;
                CreatePanel(rows,"Linha",Bounds(0,y+.172f,1,0,0,-1,0,0),Panel2);
                _transactions[i,0]=Caption(rows,"",Bounds(0,y,.16f,.172f,0,0,4,0),15,Muted);
                _transactions[i,1]=Caption(rows,"",Bounds(.16f,y,.48f,.172f,0,2,5,2),16,Text);
                _transactions[i,2]=Caption(rows,"",Bounds(.64f,y,.36f,.172f,0,0,0,0),16,Text,true,TextAnchor.MiddleRight);
            }

            var quick=CreatePanel(root,"Ações",Bounds(.79f,0,.21f,.48f,8,8,8,8),Panel).transform;
            ChartTitle(quick,"Ações rápidas");
            var tools=CreateRect(quick,"Atalhos",Bounds(0,0,1,1,9,12,9,57)).transform;
            _quickCreate=Shortcut(tools,0,8,"Criar",CreateNew);
            Shortcut(tools,1,4,"Contratar",b=>b.OpenHiring());
            Shortcut(tools,2,3,"Investir",b=>ShowPage(3));
            Shortcut(tools,3,2,"Projetos",b=>b.OpenStudio());
            Shortcut(tools,4,9,"Ordem",b=>b.DebugIssueDepartmentOrder());
            Shortcut(tools,5,6,"Bolsa",b=>ShowPage(6));
            Shortcut(tools,6,1,"Extrato",b=>ShowPage(1));
            Shortcut(tools,7,5,"Risco",b=>ShowPage(5));
            Shortcut(tools,8,10,"Salvar",b=>b.QuickSave());
        }

        private void BuildCountPanel(Transform root,float y,string title,int page,out Text value,out Text detail)
        {
            var card=Clickable(root,title,Bounds(.79f,y,.21f,.26f,8,8,8,8),Panel,()=>ShowPage(page)).transform;
            ChartTitle(card,title);
            Glyph(card,page,FromRight(20,18,24,24),Cyan);
            value=Caption(card,"",Bounds(0,.38f,1,.32f,22,0,20,0),30,Text,true);
            detail=Caption(card,"",Bounds(0,.04f,1,.33f,22,0,20,0),16,Muted);
        }

        private Text Shortcut(Transform tools,int index,int symbol,string label,Action<GameBootstrap> action)
        {
            var box=Bounds(index%3/3f, (2-index/3)/3f, 1/3f, 1/3f, 2, 2, 2, 2);
            var item=Clickable(tools,label,box,Panel,()=>{action(GameBootstrap.Instance);Refresh();}).transform;
            var tile=CreatePanel(item,"Tile",Bounds(.5f,.64f,0,0,-21,-21,-21,-21),Panel2);
            Glyph(tile.transform,symbol,Bounds(0,0,1,1,10,10,10,10),index==0?Cyan:Text);
            return Caption(item,label,Bounds(0,0,1,.38f,0,0,0,0),15,Muted,false,TextAnchor.MiddleCenter);
        }

        private void RefreshDashboard(GameBootstrap boot,Company c)
        {
            c.CashOnHand = c.Ledger.GetBalance("1000");
            Money liveExpenses = SimulationController.ExpensesSinceLastClose(c.Ledger);
            Money shownExpenses = liveExpenses.Cents > 0 ? liveExpenses : c.MonthlyExpenses;
            Money shownProfit = c.MonthlyRevenue - shownExpenses;
            _kpiCash.text = BrMoney(c.CashOnHand);
            _kpiRevenue.text = "R$ " + CompactMoney(c.MonthlyRevenue.ToUnits());
            _kpiProfit.text = "R$ " + CompactMoney(shownProfit.ToUnits());
            _kpiProfit.color = shownProfit.IsNegative ? Danger : Accent;
            _cashDetail.text = "Despesas    " + BrMoney(shownExpenses);
            float risk=c.Risk.BankruptcyRisk;
            bool evaluated=c.Risk.LastEvaluatedAt!=default;
            _kpiRisk.text=evaluated?risk.ToString("0.#",PtMoney)+"%":"—";
            _riskTag.text=!evaluated?"EM ANÁLISE":risk>=70?"ALTO":risk>=40?"MODERADO":"BAIXO";
            _riskTag.color=_kpiRisk.color=!evaluated?Muted:risk>=70?Danger:risk>=40?Warn:Accent;
            _riskBadge.color=Color.Lerp(Panel,_riskTag.color,.18f);
            _riskMeter.anchorMax=new Vector2(Mathf.Clamp01(risk/100f),1);
            _riskMeter.GetComponent<Image>().color=_riskTag.color;
            int count=boot.Simulation.CountEmployees(c.Id);
            _teamCount.text=count+(count==1?" pessoa":" pessoas");
            _teamSummary.text="Folha mensal\n"+BrMoney(boot.Simulation.Hr.MonthlyPayroll(c,boot.Simulation.Employees));
            int products=c.ProductIds.Count;
            _productCount.text=products+(products==1?" produto":" produtos");
            _productSummary.text=boot.SelectedProduct?.Name??"Nenhum projeto iniciado";

            var journal=c.Ledger.Journal;
            for(int i=0;i<5;i++)
            {
                if(i>=journal.Count)
                {
                    for(int j=0;j<3;j++) _transactions[i,j].text="";
                    continue;
                }
                var entry=journal[journal.Count-1-i];
                Money net=Money.Zero;
                foreach(var line in entry.Lines)
                    if(line.AccountCode=="1000") net+=line.Debit-line.Credit;
                _transactions[i,0].text=entry.Date.ToString("dd/MM");
                _transactions[i,1].text=entry.Description;
                _transactions[i,2].text=net.IsZero?"—":BrMoney(net);
                _transactions[i,2].color=net.IsZero?Muted:net.IsNegative?Danger:Accent;
            }

            if (_shownLedger == c.Ledger && _shownEntries == c.Ledger.Journal.Count) return;
            _shownLedger = c.Ledger;
            _shownEntries = c.Ledger.Journal.Count;
            DrawHistory(c.Ledger);
        }

        // Cada lançamento OPEX-MONTH encerra o período de vendas, projetos e folha.
        // O último ponto inclui os movimentos posteriores ao último fechamento.
        private void DrawHistory(Ledger ledger)
        {
            var journal = ledger.Journal;
            var closes = new List<int>(7);
            for (int i = journal.Count-1; i >= 0 && closes.Count < 7; i--)
                if (journal[i].Reference == "OPEX-MONTH") closes.Add(i);
            int n = Math.Min(6, closes.Count);
            var revenue = new decimal[n];
            var expenses = new decimal[n];
            var labels = new string[n];
            var equity = new decimal[n+1];
            var dates = new string[n+1];
            dates[n] = "Hoje";
            decimal balance = (ledger.TotalAssets()-ledger.TotalLiabilities()).ToUnits();
            equity[n] = balance;
            int period = n;
            for (int i = journal.Count-1; i >= 0 && (closes.Count < 7 || i > closes[6]); i--)
            {
                var entry = journal[i];
                if (entry.Reference == "OPEX-MONTH")
                {
                    period--;
                    equity[period] = balance;
                    labels[period] = dates[period] = entry.Date.ToString("MM/yy", PtMoney);
                }
                foreach (var line in entry.Lines)
                {
                    var type = ledger.GetAccount(line.AccountCode).Type;
                    decimal debit = (line.Debit - line.Credit).ToUnits();
                    if (type == AccountType.Asset || type == AccountType.Liability) balance -= debit;
                    if (period == n) continue;
                    if (type == AccountType.Revenue) revenue[period] -= debit;
                    if (type == AccountType.Expense) expenses[period] += debit;
                }
            }
            _wealth.Show(dates, equity, "R$ " + CompactMoney(equity[n]));
            _income.Show(labels, revenue, "<color=#F08A4A>Receita</color>     <color=#9697FF>Despesas</color>", expenses);
        }

        private void BuildRisk(Transform parent)
        {
            CreatePage(parent, "Risco", out var page, false);
            _forecast = new Plot(page.transform, Bounds(0, .5f, 1, .5f, 6, 6, 6, 4), "Projeção de caixa");
            var panel = CreatePanel(page.transform, "Indicadores", Bounds(0,0,1,.5f,6,4,6,6), Panel);
            _riskText = CreateText(panel.transform,"Details", Bounds(0,0,1,1,24,16,24,22), 19, TextAnchor.UpperLeft, Text);
        }

        private void RefreshRisk(Company c)
        {
            var risk = c.Risk;
            bool evaluated = risk.LastEvaluatedAt != default;
            if (!evaluated)
            {
                _forecast.Show(Array.Empty<string>(), Array.Empty<decimal>(), "Aguardando avaliação");
                _riskText.text = $"Reserva   {BrMoney(c.CashOnHand)}      Dívida   {BrMoney(c.TotalDebt)}";
                return;
            }
            var balance = new decimal[7];
            for (int i=0; i<7; i++) balance[i] = c.CashOnHand.ToUnits()-i*risk.ProjectedMonthlyBurn.ToUnits();
            _forecast.Show(new[]{"Hoje","+1 mês","+2 meses","+3 meses","+4 meses","+5 meses","+6 meses"}, balance, "Consumo constante de " + BrMoney(risk.ProjectedMonthlyBurn) + "/mês");
            string runway = risk.MonthsOfRunway == 999 ? "Sem consumo líquido" : $"{risk.MonthsOfRunway} meses";
            _sb.Clear();
            _sb.AppendLine($"<b>Risco de falência</b>     {risk.BankruptcyRisk.ToString("0.#", PtMoney)}%\n");
            _sb.AppendLine($"Liquidez   {risk.LiquidityScore:0}/100      Endividamento   {risk.DebtRatio.ToString("P1", PtMoney)}      Crédito   {risk.CreditRatingScore:0}/100");
            _sb.AppendLine($"Reserva   {BrMoney(c.CashOnHand)}      Dívida   {BrMoney(c.TotalDebt)}");
            _sb.AppendLine($"Autonomia financeira   {runway}");
            _sb.AppendLine("\n<b>Alertas financeiros</b>");
            if (risk.ActiveAlerts.Count == 0) _sb.AppendLine("Nenhum alerta ativo.");
            foreach (var alert in risk.ActiveAlerts) _sb.AppendLine(alert);
            _riskText.text = _sb.ToString();
        }

        private sealed class Plot
        {
            private readonly Text _legend, _empty;
            private readonly Text[] _ticks = new Text[5];
            private readonly Text[] _labels = new Text[7];
            private readonly FinancialPlotGraphic _graphic;

            public Plot(Transform parent, RectAnchors bounds, string title)
            {
                var card = CreatePanel(parent, title, bounds, Panel).transform;
                ChartTitle(card,title);
                _legend = CreateText(card,"Legend",Bounds(.43f,1,.57f,0,0,-47,22,12),17,TextAnchor.MiddleRight,Muted);
                _empty = CreateText(card,"Empty",Bounds(0,0,1,1,0,0,0,50),18,TextAnchor.MiddleCenter,Muted);
                var plot = CreateRect(card, "Plot", Bounds(0,0,1,1,109,48,36,72));
                _graphic = plot.AddComponent<FinancialPlotGraphic>();
                _graphic.raycastTarget = false;
                for (int i=0;i<5;i++)
                    _ticks[i] = CreateText(plot.transform,"Scale",Bounds(0,i/4f,0,0,-108,-14,9,-14),14,TextAnchor.MiddleRight,Muted);
                for (int i=0;i<7;i++)
                    _labels[i] = CreateText(plot.transform,"Month",Bounds(0,0,0,0,-33,-38,-33,6),14,TextAnchor.MiddleCenter,Muted);
            }

            public void Show(string[] dates, decimal[] values, string legend, decimal[] secondary = null)
            {
                _legend.text = legend;
                _empty.text = values.Length == 0 ? "Aguardando o primeiro fechamento mensal." : "";
                decimal min = secondary == null && values.Length > 0 ? values[0] : 0;
                decimal max = min;
                foreach (var value in values) { min = Math.Min(min,value); max = Math.Max(max,value); }
                if (secondary != null)
                    foreach (var value in secondary) { min = Math.Min(min,value); max = Math.Max(max,value); }
                if (min == max)
                {
                    decimal padding = Math.Max(1m,Math.Abs(max)*.1m);
                    max += padding;
                    if (secondary == null) min -= padding;
                }
                decimal step = (max-min)/4m;
                for (int i=0;i<5;i++)
                    _ticks[i].text = values.Length == 0 ? "" : "R$ " + CompactMoney(min + i*step);
                for (int i=0;i<7;i++)
                {
                    _labels[i].text = i < dates.Length ? dates[i] : "";
                    if (i >= dates.Length) continue;
                    var anchor = new Vector2(FinancialPlotGraphic.X(i, dates.Length, secondary != null),0);
                    _labels[i].rectTransform.anchorMin = _labels[i].rectTransform.anchorMax = anchor;
                }
                _graphic.SetData(values,secondary,min,max);
            }
        }
    }

    // Gera uma única malha por gráfico, com pontos e barras ajustados ao painel.
    internal sealed class FinancialPlotGraphic : MaskableGraphic
    {
        private decimal[] _series = Array.Empty<decimal>();
        private decimal[] _other;
        private decimal _min, _range;
        private static readonly Color Grid = new Color(.22f,.24f,.28f);
        private static readonly Color Blue = new Color(.33f,.66f,1f);

        public void SetData(decimal[] series, decimal[] other, decimal min, decimal max)
        {
            _series = series;
            _other = other;
            _min = min;
            _range = max-min;
            SetVerticesDirty();
        }

        public static float X(int i, int n, bool bars) => bars ? (i+.5f)/n : n == 1 ? .5f : (float)i/(n-1);

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            int n = _series.Length;
            if (n == 0) return;
            Rect area = rectTransform.rect;
            float Y(decimal value) => area.yMin + area.height*(float)((value-_min)/_range);
            Vector2 Point(int i) => new Vector2(area.xMin+area.width*X(i,n,_other!=null),Y(_series[i]));
            for (int i=0;i<5;i++)
            {
                float y = area.yMin + area.height*i/4;
                Stroke(vh,new Vector2(area.xMin,y),new Vector2(area.xMax,y),1,Grid);
            }
            for (int i=0;i<n;i++)
            {
                float x = Point(i).x;
                Stroke(vh,new Vector2(x,area.yMin),new Vector2(x,area.yMax),1,Grid);
            }
            if (_min < 0 && _min + _range > 0)
                Stroke(vh,new Vector2(area.xMin,Y(0)),new Vector2(area.xMax,Y(0)),2,new Color(.53f,.56f,.60f));
            if (_other != null)
            {
                float w = Mathf.Min(33, area.width/n*.29f);
                for (int i=0;i<n;i++)
                {
                    float x = Point(i).x;
                    float left = x - w*.5f - 2, right = x + w*.5f + 2;
                    Stroke(vh,new Vector2(left,Y(0)),new Vector2(left,Y(_series[i])),w,new Color32(249,115,22,255));
                    Stroke(vh,new Vector2(right,Y(0)),new Vector2(right,Y(_other[i])),w,new Color32(99,102,241,255));
                }
                return;
            }
            for (int i=1;i<n;i++) Stroke(vh,Point(i-1),Point(i),3,Blue);
            for (int i=0;i<n;i++)
            {
                Vector2 p = Point(i);
                int first = vh.currentVertCount;
                vh.AddVert(p,Color.white,Vector2.zero);
                for (int j=0;j<=18;j++)
                {
                    float a = -j*Mathf.PI/9;
                    vh.AddVert(p+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*6,Blue,Vector2.zero);
                    if (j>0) vh.AddTriangle(first,first+j,first+j+1);
                }
            }
        }

        internal static void Stroke(VertexHelper vh, Vector2 a, Vector2 b, float width, Color color)
        {
            if (a == b) return;
            Vector2 d = Vector2.Perpendicular(b-a).normalized * (.5f*width);
            int first = vh.currentVertCount;
            vh.AddVert(a-d,color,Vector2.zero);
            vh.AddVert(a+d,color,Vector2.zero);
            vh.AddVert(b+d,color,Vector2.zero);
            vh.AddVert(b-d,color,Vector2.zero);
            vh.AddTriangle(first,first+1,first+2);
            vh.AddTriangle(first,first+2,first+3);
        }
    }
}