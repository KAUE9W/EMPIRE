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
        private const int MaxListedIssuers = 8;
        private readonly Company[] _issuers = new Company[MaxListedIssuers];
        private readonly Text[,] _quotes = new Text[MaxListedIssuers, 3];
        private readonly Image[] _tickerRows = new Image[MaxListedIssuers];
        private Text _portfolio, _reserve, _ticketName, _ticketDetails, _ticketSize, _tradeResult, _gross, _stockHeaderMeta, _ipoLabel;
        private Button _ipoBtn;
        private Plot _stockChart;
        private int _ticker, _quantity = 10;
        private static readonly CultureInfo Br = CultureInfo.GetCultureInfo("pt-BR");

        private static RectAnchors StockRect(float left, float top, float right, float bottom) =>
            new RectAnchors(new Vector2(left, 1 - bottom), new Vector2(right, 1 - top), new Vector2(3, 3), new Vector2(-3, -3));

        private static Text StockText(Transform p, RectAnchors rect, string value, int size, Color color, bool bold = false, TextAnchor align = TextAnchor.MiddleLeft)
        {
            var text = CreateText(p, "Value", rect, size, align, color, bold);
            text.text = value;
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = 11;
            text.resizeTextMaxSize = size;
            return text;
        }

        private static Button StockButton(Transform p, RectAnchors rect, string label, Color color, Action action, out Text labelText)
        {
            var go = CreatePanel(p, label, rect, color);
            var button = go.AddComponent<Button>();
            button.targetGraphic = go.GetComponent<Image>();
            button.onClick.AddListener(() => {
                var boot = GameBootstrap.Instance;
                if (boot == null || boot.MenuVisible || boot.InSetup) return;
                action();
            });
            labelText = CreateText(go.transform, "Label", Stretch(), 15, TextAnchor.MiddleCenter, Color.white, true);
            labelText.text = label;
            return button;
        }

        private void BuildExchange(Transform parent)
        {
            CreatePage(parent, "Bolsa", out var page, false);
            var root = page.transform;

            // Barra superior estilo Binance / Rico
            var strip = CreatePanel(root, "ResumoBolsa", StockRect(.008f, .006f, .992f, .105f), Panel).transform;
            StockText(strip, StockRect(.02f, .12f, .22f, .44f), "CARTEIRA EM AÇÕES", 12, Muted, true);
            _portfolio = StockText(strip, StockRect(.02f, .42f, .24f, .90f), "", 24, Accent, true);
            StockText(strip, StockRect(.26f, .12f, .48f, .44f), "DISPONÍVEL P/ OPERAR", 12, Muted, true);
            _reserve = StockText(strip, StockRect(.26f, .42f, .50f, .90f), "", 24, Text, true);
            _ipoBtn = StockButton(strip, StockRect(.72f, .16f, .98f, .84f), "Fazer IPO na Bolsa", new Color32(20, 120, 88, 255), () => {
                var boot = GameBootstrap.Instance;
                if (boot?.PlayerCompany == null) return;
                _tradeResult.text = StockMarket.LaunchIpo(boot.PlayerCompany, boot.Clock.CurrentDate);
                RefreshExchange(boot);
            }, out _ipoLabel);

            // Painel esquerdo: Lista de ativos (Tickers)
            var listPanel = CreatePanel(root, "Ativos", StockRect(.008f, .118f, .295f, .992f), Panel).transform;
            StockText(listPanel, StockRect(.04f, .012f, .44f, .072f), "TICKER", 12, Muted, true);
            StockText(listPanel, StockRect(.44f, .012f, .74f, .072f), "PREÇO", 12, Muted, true, TextAnchor.MiddleRight);
            StockText(listPanel, StockRect(.74f, .012f, .96f, .072f), "12M %", 12, Muted, true, TextAnchor.MiddleRight);
            for (int i = 0; i < MaxListedIssuers; i++)
            {
                int row = i;
                var go = CreatePanel(listPanel, "Ativo", StockRect(.02f, .078f + i * .112f, .98f, .182f + i * .112f), Panel2);
                _tickerRows[i] = go.GetComponent<Image>();
                var btn = go.AddComponent<Button>();
                btn.targetGraphic = _tickerRows[i];
                btn.onClick.AddListener(() => { _ticker = row; _tradeResult.text = ""; RefreshExchange(GameBootstrap.Instance); });
                _quotes[i, 0] = StockText(go.transform, StockRect(.04f, .04f, .46f, .96f), "", 15, Text, true);
                _quotes[i, 1] = StockText(go.transform, StockRect(.44f, .04f, .73f, .96f), "", 15, Text, false, TextAnchor.MiddleRight);
                _quotes[i, 2] = StockText(go.transform, StockRect(.74f, .04f, .96f, .96f), "", 14, Accent, true, TextAnchor.MiddleRight);
            }

            // Painel central: Gráfico 12 meses estilo Binance / Rico
            _stockChart = new Plot(root, StockRect(.303f, .118f, .725f, .992f), "Desempenho 12 meses");
            _stockHeaderMeta = StockText(root, StockRect(.322f, .186f, .705f, .258f), "", 15, Muted, true);

            // Painel direito: Boleta de Compra / Venda
            var ticket = CreatePanel(root, "Boleta", StockRect(.733f, .118f, .992f, .992f), Panel).transform;
            StockText(ticket, StockRect(.06f, .02f, .94f, .075f), "BOLETA DE ORDEM", 13, Cyan, true);
            _ticketName = StockText(ticket, StockRect(.06f, .075f, .94f, .165f), "", 24, Text, true);
            _ticketDetails = StockText(ticket, StockRect(.06f, .165f, .94f, .40f), "", 16, Text);

            StockText(ticket, StockRect(.06f, .405f, .94f, .455f), "LOTE RÁPIDO", 12, Muted, true);
            int[] quickLots = { 1, 10, 50, 100, 500 };
            for (int i = 0; i < quickLots.Length; i++)
            {
                int q = quickLots[i];
                float l = .06f + i * .178f;
                StockButton(ticket, StockRect(l, .46f, l + .168f, .525f), q.ToString(), Panel2, () => { _quantity = q; RefreshExchange(GameBootstrap.Instance); }, out _);
            }

            StockButton(ticket, StockRect(.06f, .54f, .24f, .615f), "-", Bg, () => SetQuantity(-10), out _);
            StockButton(ticket, StockRect(.76f, .54f, .94f, .615f), "+", Bg, () => SetQuantity(10), out _);
            _ticketSize = StockText(ticket, StockRect(.25f, .54f, .75f, .615f), "", 21, Text, true, TextAnchor.MiddleCenter);
            _gross = StockText(ticket, StockRect(.06f, .625f, .94f, .695f), "", 16, Text, true);

            StockButton(ticket, StockRect(.06f, .705f, .49f, .795f), "COMPRAR", new Color32(22, 163, 74, 255), () => TradeStock(1), out _);
            StockButton(ticket, StockRect(.51f, .705f, .94f, .795f), "VENDER", new Color32(225, 29, 72, 255), () => TradeStock(-1), out _);
            StockText(ticket, StockRect(.06f, .805f, .94f, .86f), "Taxa 0,5%  •  Limite 5.000 ações/ativo", 12, Muted, false, TextAnchor.MiddleCenter);
            _tradeResult = StockText(ticket, StockRect(.06f, .865f, .94f, .98f), "", 14, Warn);
        }

        private void SetQuantity(int delta)
        {
            _quantity = Mathf.Clamp(_quantity + delta, 1, 5000);
            RefreshExchange(GameBootstrap.Instance);
        }

        private void TradeStock(int direction)
        {
            var boot = GameBootstrap.Instance;
            if (_issuers[_ticker] == null || !boot.Simulation.Companies.Contains(_issuers[_ticker])) return;
            _tradeResult.text = StockMarket.Trade(boot.Career, _issuers[_ticker], direction * _quantity);
            RefreshExchange(boot);
        }

        private void RefreshExchange(GameBootstrap boot)
        {
            if (_activePage != 6 || boot == null || boot.InSetup) return;

            var pc = boot.PlayerCompany;
            if (pc != null)
            {
                bool isPub = StockMarket.IsPublic(pc);
                bool canIpo = StockMarket.CanIpo(pc);
                _ipoBtn.interactable = !isPub && canIpo;
                _ipoBtn.image.color = isPub ? Panel2 : canIpo ? new Color32(22, 163, 74, 255) : Panel2;
                _ipoLabel.text = isPub ? $"Listada ({StockMarket.TickerCode(pc)}) ✓"
                    : canIpo ? $"Fazer IPO ({pc.Name})"
                    : $"IPO (Rep. {pc.Reputation:0}/{StockMarket.MinIpoReputation:0})";
            }

            int n = 0;
            decimal portfolio = 0;
            var career = boot.Career;
            foreach (var c in boot.Simulation.Companies)
            {
                if (!StockMarket.IsPublic(c) || c.Status == CompanyStatus.Closed || c.Status == CompanyStatus.Bankrupt) continue;
                if (n == MaxListedIssuers) break;
                _issuers[n] = c;
                int held = StockMarket.Owned(career, c);
                decimal price = StockMarket.Quote(c).ToUnits();
                float chg = StockMarket.Change12MPercent(c);
                portfolio += price * held;
                string badge = c.IsPlayerControlled ? "★ " : "";
                _quotes[n, 0].text = $"{badge}{StockMarket.TickerCode(c)}\n{c.Name}";
                _quotes[n, 1].text = price.ToString("C2", Br);
                _quotes[n, 2].text = (chg >= 0 ? "+" : "") + chg.ToString("0.0") + "%";
                _quotes[n, 2].color = chg >= 0 ? Accent : Danger;
                n++;
            }

            _ticker = Mathf.Clamp(_ticker, 0, Math.Max(0, n - 1));
            for (int i = 0; i < MaxListedIssuers; i++)
            {
                if (i >= n) _issuers[i] = null;
                _tickerRows[i].gameObject.SetActive(i < n);
                _tickerRows[i].color = i == _ticker ? new Color32(24, 52, 78, 255) : Panel2;
            }

            _portfolio.text = portfolio.ToString("C2", Br);
            _reserve.text = (career.PersonalCashCents / 100m).ToString("C2", Br);

            var issuer = _issuers[_ticker];
            if (issuer == null)
            {
                _ticketName.text = "Sem ativos";
                _ticketDetails.text = _gross.text = _ticketSize.text = _stockHeaderMeta.text = "";
                _stockChart.Show(Array.Empty<string>(), Array.Empty<decimal>(), "");
                return;
            }

            decimal quote = StockMarket.Quote(issuer).ToUnits();
            decimal[] hist = StockMarket.GetHistory12M(issuer);
            float change12 = StockMarket.Change12MPercent(issuer);
            decimal hi = quote, lo = quote;
            for (int i = 0; i < hist.Length; i++) { if (hist[i] > hi) hi = hist[i]; if (hist[i] < lo) lo = hist[i]; }
            string[] labels = { "-11m", "-9m", "-7m", "-5m", "-3m", "-1m", "Hoje" };
            decimal[] plotPts = hist.Length >= 12
                ? new[] { hist[0], hist[2], hist[4], hist[6], hist[8], hist[10], hist[11] }
                : hist;
            string sign = change12 >= 0 ? "+" : "";
            string col = change12 >= 0 ? "#22C55E" : "#F43F5E";
            _stockChart.Show(labels, plotPts, $"{StockMarket.TickerCode(issuer)}  <color={col}>{sign}{change12:0.0}% (12M)</color>");
            _stockHeaderMeta.text = $"Máx 12M: {hi.ToString("C2", Br)}   •   Mín 12M: {lo.ToString("C2", Br)}   •   Valor: R$ {CompactMoney(StockMarket.MarketCap(issuer).ToUnits())}";

            int shares = StockMarket.Owned(career, issuer);
            decimal avg = StockMarket.AverageCost(career, issuer).ToUnits();
            decimal pnl = shares > 0 ? (quote - avg) * shares : 0m;
            string pnlStr = shares > 0 ? $"\nResultado: {(pnl >= 0 ? "+" : "")}{pnl.ToString("C2", Br)}" : "";

            _ticketName.text = $"{StockMarket.TickerCode(issuer)}  •  {issuer.Name}";
            _ticketDetails.text = $"Cotação:  {quote.ToString("C2", Br)}\nCarteira:  {shares:N0} ações\nPreço médio:  {avg.ToString("C2", Br)}{pnlStr}";
            _ticketSize.text = _quantity.ToString("N0", Br);
            _gross.text = $"Total c/ taxa: {(quote * _quantity * 1.005m).ToString("C2", Br)}";
        }
    }
}
