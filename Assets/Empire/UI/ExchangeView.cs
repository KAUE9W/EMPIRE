using System;
using System.Globalization;
using Empire.World;
using Empire.Companies;
using Empire.Finance;
using UnityEngine;
using UnityEngine.UI;

namespace Empire.UI
{
    public sealed partial class EmpireOSController
    {
        private readonly Company[] _issuers = new Company[7];
        private readonly Text[,] _quotes = new Text[7,5];
        private readonly Image[] _tickerRows = new Image[7];
        private Text _portfolio, _reserve, _ticketName, _ticketDetails, _ticketSize, _tradeResult, _gross;
        private int _ticker, _quantity = 10;
        private static readonly CultureInfo Br = CultureInfo.GetCultureInfo("pt-BR");

        private static RectAnchors StockRect(float left, float top, float right, float bottom) =>
            new RectAnchors(new Vector2(left,1-bottom),new Vector2(right,1-top),new Vector2(3,3),new Vector2(-3,-3));

        private static Text StockText(Transform p, RectAnchors rect, string value, int size, Color color, bool bold=false)
        {
            var text = CreateText(p,"Value",rect,size,TextAnchor.MiddleLeft,color,bold);
            text.text=value;
            text.resizeTextForBestFit=true;
            text.resizeTextMinSize=12;
            text.resizeTextMaxSize=size;
            return text;
        }

        private static void StockButton(Transform p,RectAnchors rect,string label,Color color,Action action)
        {
            var go=CreatePanel(p,label,rect,color);
            var button=go.AddComponent<Button>();
            button.targetGraphic=go.GetComponent<Image>();
            button.onClick.AddListener(() => {
                var boot=GameBootstrap.Instance;
                if (boot==null || boot.MenuVisible || boot.InSetup) return;
                action();
            });
            CreateText(go.transform,"Label",Stretch(),18,TextAnchor.MiddleCenter,Color.white,true).text=label;
        }

        private void BuildExchange(Transform parent)
        {
            CreatePage(parent,"Bolsa",out var page,false);
            var root=page.transform;
            StockText(root,StockRect(.025f,.015f,.65f,.10f),"Bolsa de valores",31,Text,true);
            StockText(root,StockRect(.025f,.115f,.32f,.156f),"CARTEIRA PESSOAL",15,Muted);
            StockText(root,StockRect(.37f,.115f,.68f,.156f),"DISPONÍVEL PARA INVESTIR",15,Muted);
            _portfolio=StockText(root,StockRect(.025f,.155f,.35f,.235f),"",29,Accent,true);
            _reserve=StockText(root,StockRect(.37f,.155f,.68f,.235f),"",29,Text,true);
            var table=CreatePanel(root,"Mercado",StockRect(.018f,.265f,.692f,.975f),Bg).transform;
            string[] headers={"EMPRESA","COTAÇÃO","RESULTADO / MÊS","RISCO","AÇÕES"};
            float[] x={.02f,.31f,.49f,.75f,.89f,.995f};
            for(int j=0;j<5;j++) StockText(table,StockRect(x[j],.008f,x[j+1],.115f),headers[j],14,Muted,true);
            for(int i=0;i<7;i++)
            {
                int row=i;
                var go=CreatePanel(table,"Ativo",StockRect(.004f,.12f+i*.125f,.996f,.24f+i*.125f),Panel2);
                _tickerRows[i]=go.GetComponent<Image>();
                var button=go.AddComponent<Button>();
                button.targetGraphic=_tickerRows[i];
                button.onClick.AddListener(()=>{_ticker=row;_tradeResult.text="";RefreshExchange(GameBootstrap.Instance);});
                for(int j=0;j<5;j++) _quotes[i,j]=StockText(go.transform,StockRect(x[j],0,x[j+1],1),"",17,Text,j==0);
            }
            var ticket=CreatePanel(root,"Negociação",StockRect(.705f,.026f,.984f,.975f),Panel2).transform;
            StockText(ticket,StockRect(.065f,.03f,.95f,.09f),"NEGOCIAÇÃO",15,Accent2,true);
            _ticketName=StockText(ticket,StockRect(.065f,.09f,.95f,.19f),"",26,Text,true);
            _ticketDetails=StockText(ticket,StockRect(.065f,.19f,.96f,.44f),"",19,Text);
            StockText(ticket,StockRect(.065f,.445f,.95f,.50f),"QUANTIDADE",14,Muted);
            StockButton(ticket,StockRect(.06f,.51f,.24f,.59f),"-",Bg,()=>SetQuantity(-10));
            StockButton(ticket,StockRect(.76f,.51f,.94f,.59f),"+",Bg,()=>SetQuantity(10));
            _ticketSize=StockText(ticket,StockRect(.25f,.51f,.75f,.59f),"",22,Text,true);
            _ticketSize.alignment=TextAnchor.MiddleCenter;
            _gross=StockText(ticket,StockRect(.06f,.6f,.95f,.68f),"",18,Text,true);
            StockButton(ticket,StockRect(.06f,.69f,.49f,.78f),"Comprar",new Color(.025f,.48f,.32f),()=>TradeStock(1));
            StockButton(ticket,StockRect(.51f,.69f,.94f,.78f),"Vender",new Color(.76f,.15f,.26f),()=>TradeStock(-1));
            StockText(ticket,StockRect(.06f,.79f,.95f,.86f),"Taxa de 0,5%   •   Limite de 5.000 ações",14,Muted);
            _tradeResult=StockText(ticket,StockRect(.06f,.86f,.95f,.985f),"",16,Warn);
        }

        private void SetQuantity(int delta)
        {
            _quantity=Mathf.Clamp(_quantity+delta,10,5000);
            RefreshExchange(GameBootstrap.Instance);
        }

        private void TradeStock(int direction)
        {
            var boot=GameBootstrap.Instance;
            if (_issuers[_ticker]==null || !boot.Simulation.Companies.Contains(_issuers[_ticker])) return;
            _tradeResult.text=StockMarket.Trade(boot.Career,_issuers[_ticker],direction*_quantity);
            RefreshExchange(boot);
        }

        private void RefreshExchange(GameBootstrap boot)
        {
            if (_activePage!=6 || boot==null || boot.InSetup) return;
            int n=0;
            decimal portfolio=0;
            var career=boot.Career;
            foreach(var c in boot.Simulation.Companies)
            {
                if (c.IsPlayerControlled || c.Status==CompanyStatus.Closed || c.Status==CompanyStatus.Bankrupt) continue;
                if (n==7) break;
                _issuers[n]=c;
                int held=StockMarket.Owned(career,c);
                decimal price=StockMarket.Quote(c).ToUnits();
                portfolio+=price*held;
                _quotes[n,0].text=c.Name;
                _quotes[n,1].text=price.ToString("C2",Br);
                decimal profit=(c.MonthlyRevenue-c.MonthlyExpenses).ToUnits();
                _quotes[n,2].text=profit.ToString("C0",Br);
                _quotes[n,2].color=profit<0 ? Danger : Accent;
                _quotes[n,3].text=c.Risk.LastEvaluatedAt==default ? "—" : c.Risk.BankruptcyRisk.ToString("0")+"%";
                _quotes[n,4].text=held.ToString("N0",Br);
                n++;
            }
            _ticker=Mathf.Clamp(_ticker,0,Math.Max(0,n-1));
            for(int i=0;i<7;i++)
            {
                if (i>=n) _issuers[i]=null;
                _tickerRows[i].gameObject.SetActive(i<n);
                _tickerRows[i].color=i==_ticker ? new Color(.10f,.23f,.44f) : Panel;
            }
            _portfolio.text=portfolio.ToString("C2",Br);
            _reserve.text=(career.PersonalCashCents/100m).ToString("C2",Br);
            var issuer=_issuers[_ticker];
            if (issuer==null)
            {
                _ticketName.text="Sem ativos";
                _ticketDetails.text=_gross.text=_ticketSize.text="";
                return;
            }
            decimal quote=StockMarket.Quote(issuer).ToUnits();
            _ticketName.text=issuer.Name;
            _ticketDetails.text="Cotação    "+quote.ToString("C2",Br)+"\n\nNa carteira    "+StockMarket.Owned(career,issuer)+" ações\n\nPreço médio    "+StockMarket.AverageCost(career,issuer).ToUnits().ToString("C2",Br);
            _ticketSize.text=_quantity.ToString("N0",Br);
            _gross.text="Valor bruto    "+(quote*_quantity).ToString("C2",Br);
        }
    }
}
