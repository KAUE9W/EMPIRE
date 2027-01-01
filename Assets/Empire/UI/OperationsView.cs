using System;
using System.Collections.Generic;
using Empire.Core;
using Empire.Products;
using Empire.World;
using UnityEngine;
using UnityEngine.UI;

namespace Empire.UI
{
    public sealed partial class EmpireOSController
    {
        private sealed class OperationRow
        {
            public Image Background;
            public Text[] Cells;
            public string ProductId;
        }

        private sealed class InvestmentCard
        {
            public Image Background;
            public Text Title, Benefit, Terms, Risk;
            public int Index;
        }

        private sealed class OperationsPager
        {
            public int Page;
            public Button Previous, Next;
            public Text Label;

            public void Bind(int count, int size)
            {
                int pages = Mathf.Max(1, (count + size - 1) / size);
                Page = Mathf.Clamp(Page, 0, pages - 1);
                Label.text = $"{Page + 1} / {pages}";
                Previous.interactable = Page > 0;
                Next.interactable = Page + 1 < pages;
            }
        }

        private readonly OperationRow[] _operationRows = new OperationRow[8];
        private readonly InvestmentCard[] _catalogCards = new InvestmentCard[6];
        private readonly Dictionary<string, Money> _salesByProduct = new();
        private OperationsPager _productPager, _catalogPager;
        private Text _emptyPortfolio, _catalogTitle;
        private int _journalCursor, _lastCatalogIndex = -1;
        private ProductInstance _lastProduct;
        private Empire.Companies.Company _operationsCompany;
        private static readonly Color OperationGreen = new Color(.25f, .84f, .54f);
        private static readonly Color ActiveOperation = new Color(.1f, .25f, .2f);

        private static RectAnchors Area(float x, float y, float w, float h, float inset = 0) =>
            new RectAnchors(new Vector2(x, 1-y-h), new Vector2(x+w, 1-y),
                new Vector2(inset, inset), new Vector2(-inset, -inset));

        private static Text OperationText(Transform parent, string name, RectAnchors bounds,
            int size, Color color, bool bold = false, TextAnchor align = TextAnchor.MiddleLeft)
        {
            var label = CreateText(parent, name, bounds, size, align, color, bold);
            label.supportRichText = false;
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = 14;
            label.resizeTextMaxSize = size;
            return label;
        }

        private static Button OperationButton(Transform parent, string label, RectAnchors bounds,
            Action action, bool primary = false)
        {
            var go = CreatePanel(parent, label, bounds, primary ? OperationGreen : Panel2);
            var button = go.AddComponent<Button>();
            button.targetGraphic = go.GetComponent<Image>();
            button.onClick.AddListener(() => action());
            OperationText(go.transform, "Label", Stretch(), 17, primary ? Color.black : Text,
                true, TextAnchor.MiddleCenter).text = label;
            return button;
        }

        private OperationsPager CreateOperationsPager(Transform parent, float top)
        {
            var pager = new OperationsPager();
            pager.Previous = OperationButton(parent, "Anterior", Area(.77f,top,.08f,.054f),
                () => { pager.Page--; Refresh(); });
            pager.Next = OperationButton(parent, "Próxima", Area(.9f,top,.08f,.054f),
                () => { pager.Page++; Refresh(); });
            pager.Label = OperationText(parent, "Página", Area(.85f,top,.05f,.054f),
                16, Muted, false, TextAnchor.MiddleCenter);
            return pager;
        }

        private static Text[] OperationColumns(Transform parent, bool header)
        {
            string[] names = { "Produto", "Preço atual", "Vendas totais", "Receita total", "Situação" };
            float[] x = { .015f, .31f, .475f, .62f, .81f, .99f };
            var cells = new Text[names.Length];
            for (int i = 0; i < cells.Length; i++)
            {
                cells[i] = OperationText(parent, names[i], Area(x[i],0,x[i+1]-x[i]-.01f,1),
                    header ? 16 : 18, header ? Muted : Text, i == 0);
                if (header) cells[i].text = names[i];
            }
            return cells;
        }

        // Página 2: apenas Produtos (separada de Investimentos).
        private void BuildOperations(Transform parent)
        {
            CreatePage(parent, "Operações", out var page, false);
            var host = page.transform;
            _productsText = OperationText(host, "Título", Area(.02f,.015f,.52f,.068f), 20, Text, true);
            _productsText.text = "Produtos";
            OperationButton(host, "Novo produto / lançar", Area(.56f,.02f,.19f,.058f),
                () => GameBootstrap.Instance.OpenStudio(), true);
            _productPager = CreateOperationsPager(host, .02f);
            var header = CreatePanel(host, "Colunas", Area(.02f,.10f,.96f,.054f), Bg);
            OperationColumns(header.transform, true);
            for (int i = 0; i < _operationRows.Length; i++)
            {
                var go = CreatePanel(host, "Produto", Area(.02f,.16f+i*.092f,.96f,.084f), Panel2);
                var row = new OperationRow { Background = go.GetComponent<Image>(), Cells = OperationColumns(go.transform, false) };
                _operationRows[i] = row;
                var button = go.AddComponent<Button>();
                button.targetGraphic = row.Background;
                button.onClick.AddListener(() => {
                    GameBootstrap.Instance.SelectProductById(row.ProductId);
                    Refresh();
                });
            }
            _emptyPortfolio = OperationText(host, "Sem produtos", Area(.04f,.24f,.92f,.22f),
                21, Muted, false, TextAnchor.MiddleCenter);
            _emptyPortfolio.text = "Nenhum produto criado ainda. Clique em 'Novo produto / lançar' para começar.";
        }

        // Página 3: catálogo de Investimentos + ordens ativas e por departamento.
        private void BuildInvestments(Transform parent)
        {
            CreatePage(parent, "Investimentos", out var page, false);
            var host = page.transform;
            _catalogTitle = OperationText(host, "Catálogo", Area(.02f,.012f,.72f,.056f), 23, Text, true);
            _catalogPager = CreateOperationsPager(host, .014f);
            for (int i = 0; i < _catalogCards.Length; i++)
            {
                var go = CreatePanel(host, "Investimento", Area(.015f+i%3*.323f,.078f+i/3*.268f,.323f,.262f,6), Panel2);
                var t = go.transform;
                var card = new InvestmentCard {
                    Background = go.GetComponent<Image>(),
                    Title = OperationText(t,"Nome",Area(.045f,.04f,.91f,.18f),21,Text,true),
                    Benefit = OperationText(t,"Benefício",Area(.045f,.23f,.91f,.24f),17,Muted),
                    Terms = OperationText(t,"Condições",Area(.045f,.49f,.91f,.17f),17,Text,true),
                    Risk = OperationText(t,"Risco",Area(.045f,.72f,.41f,.21f),16,Warn)
                };
                _catalogCards[i] = card;
                OperationButton(t, "Investir no selecionado", Area(.45f,.705f,.505f,.23f), () =>
                {
                    var boot = GameBootstrap.Instance;
                    boot.CycleInvestment(card.Index - boot.SelectedInvestmentIndex);
                    boot.DebugIssueSelectedInvestment();
                    Refresh();
                }, true);
            }

            GameObject listCard = CreatePanel(host, "Ordens", Area(.02f,.625f,.96f,.355f), Panel);
            var scroll = listCard.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 32;
            listCard.AddComponent<RectMask2D>();
            _investmentsText = CreateText(listCard.transform, "Text",
                new RectAnchors(Vector2.up, Vector2.one, new Vector2(24, -18), new Vector2(-24, -18)),
                18, TextAnchor.UpperLeft, Text);
            _investmentsText.rectTransform.pivot = new Vector2(0, 1);
            _investmentsText.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.content = _investmentsText.rectTransform;
        }

        // Use posted sales, so repricing does not change historic revenue.
        private void UpdateOperationSales(GameBootstrap boot)
        {
            var company = boot.PlayerCompany;
            var journal = company.Ledger.Journal;
            if (_operationsCompany != company || _journalCursor > journal.Count)
            {
                _operationsCompany = company;
                _journalCursor = 0;
                _salesByProduct.Clear();
                _productPager.Page = _catalogPager.Page = 0;
                _lastCatalogIndex = -1;
            }
            for (; _journalCursor < journal.Count; _journalCursor++)
            {
                var entry = journal[_journalCursor];
                string reference = entry.Reference;
                if (reference == null || !reference.StartsWith("SALE-", StringComparison.Ordinal)) continue;
                int end = reference.LastIndexOf('-');
                if (end <= 5) continue;
                string id = reference.Substring(5, end-5);
                _salesByProduct.TryGetValue(id, out Money revenue);
                foreach (var line in entry.Lines)
                    if (line.AccountCode == "4000") revenue += line.Credit - line.Debit;
                _salesByProduct[id] = revenue;
            }
        }

        private static string FormatProductStatus(GameBootstrap boot, ProductInstance product)
        {
            if (product.Status == ProductStatus.InDevelopment)
            {
                bool ready = boot.Simulation.CanRelease(product);
                if (product.Game != null)
                    return ready ? $"Pronto p/ lançar ({product.Game.Progress:0}%)" : $"Em dev ({product.Game.Progress:0}%)";
                float best = 0f;
                var invs = boot.Simulation.Investments;
                for (int i = 0; i < invs.Count; i++)
                    if (invs[i].TargetProductId == product.Id.Value && invs[i].Progress > best)
                        best = invs[i].Progress;
                return ready ? $"Pronto p/ lançar ({best:0}%)" : $"Em dev ({best:0}%)";
            }
            return product.Status switch
            {
                ProductStatus.Testing => "Em testes",
                ProductStatus.Launched => "À venda",
                ProductStatus.Discontinued => "Descontinuado",
                _ => "Planejado"
            };
        }

        private void RefreshProducts(GameBootstrap boot, ProductInstance selected)
        {
            UpdateOperationSales(boot);
            var products = boot.GetPlayerProducts();
            if (_lastProduct != selected)
            {
                _lastProduct = selected;
                _productPager.Page = boot.SelectedProductIndex / _operationRows.Length;
            }
            _productPager.Bind(products.Count, _operationRows.Length);
            _emptyPortfolio.gameObject.SetActive(products.Count == 0);
            for (int i = 0; i < _operationRows.Length; i++)
            {
                var row = _operationRows[i];
                int index = _productPager.Page * _operationRows.Length + i;
                row.Background.gameObject.SetActive(index < products.Count);
                if (index >= products.Count) continue;
                var product = products[index];
                row.ProductId = product.Id.Value;
                bool active = product == selected;
                row.Background.color = active ? ActiveOperation : Panel2;
                row.Cells[0].color = active ? OperationGreen : Text;
                row.Cells[0].text = (active ? ">  " : "") + product.Name;
                row.Cells[1].text = product.Status == ProductStatus.Launched ? product.UnitPrice.ToRawString() : "—";
                row.Cells[2].text = product.UnitsSoldTotal.ToString("N0");
                _salesByProduct.TryGetValue(row.ProductId, out Money revenue);
                row.Cells[3].text = revenue.ToRawString();
                row.Cells[4].text = FormatProductStatus(boot, product);
            }

            if (selected?.Ai != null)
            {
                selected.Ai.Evaluate(selected, boot.PlayerCompany);
                _productsText.text = $"IA {selected.Ai.TierLabel}  |  MMLU {selected.Ai.Mmlu:0}  •  HumanEval {selected.Ai.HumanEval:0}  •  GSM8K {selected.Ai.Gsm8k:0}  •  {selected.Ai.LatencyMs:0}ms  •  Aluc. {selected.Ai.HallucinationRate:0.#}%  •  B2B: {selected.Ai.ApiContracts}";
            }
            else if (selected?.Game != null)
            {
                string hot = GameProject.CurrentHotGenre(boot.Clock.Month);
                _productsText.text = $"Estúdio  |  Tendência: {hot}  •  Wishlist {selected.Game.Wishlist:N0}  •  {selected.Game.Sentiment}  •  Bugs {selected.Game.Bugs}  •  Temp. {selected.Game.Seasons}";
            }
            else if (selected?.SectorProfile != null)
            {
                selected.SectorProfile.Evaluate(selected, boot.PlayerCompany);
                _productsText.text = selected.SectorProfile.SummaryLine();
            }
            else
            {
                _productsText.text = "Produtos";
            }
        }

        private void RefreshInvestmentCatalog(GameBootstrap boot)
        {
            var catalog = boot.GetCurrentSectorInvestments();
            _catalogTitle.text = "Investimentos   /   " + boot.GetCurrentSectorModule()?.Descriptor.Name;
            if (_lastCatalogIndex != boot.SelectedInvestmentIndex)
            {
                _lastCatalogIndex = boot.SelectedInvestmentIndex;
                _catalogPager.Page = _lastCatalogIndex / _catalogCards.Length;
            }
            _catalogPager.Bind(catalog.Count, _catalogCards.Length);
            for (int i = 0; i < _catalogCards.Length; i++)
            {
                var card = _catalogCards[i];
                card.Index = _catalogPager.Page * _catalogCards.Length + i;
                card.Background.gameObject.SetActive(card.Index < catalog.Count);
                if (card.Index >= catalog.Count) continue;
                var inv = catalog[card.Index];
                card.Background.color = card.Index == boot.SelectedInvestmentIndex ? ActiveOperation : Panel2;
                card.Title.text = inv.Name;
                card.Benefit.text = inv.ExpectedBenefit;
                card.Terms.text = $"{inv.MinCost} a {inv.MaxCost}    /    {inv.MinDays}–{inv.MaxDays} dias";
                card.Risk.text = $"Risco   {inv.Risk:P0}";
                card.Risk.color = inv.Risk >= .3f ? Warn : Muted;
            }
        }

        // Página 7: Pesquisa & Desenvolvimento (tecnologia permanente para toda a empresa).
        private sealed class ResearchCard
        {
            public Image Background;
            public Text Title, Desc, Meta, Status;
            public Button StartBtn;
            public Text StartLabel;
            public string NodeId;
        }

        private readonly ResearchCard[] _researchCards = new ResearchCard[6];
        private Text _researchHeader;

        private void BuildResearch(Transform parent)
        {
            CreatePage(parent, "Pesquisa", out var page, false);
            var host = page.transform;
            _researchHeader = OperationText(host, "TituloPesquisa", Area(.02f,.015f,.96f,.06f), 22, Text, true);
            _researchHeader.text = "Pesquisa & Desenvolvimento (bônus permanente)";

            for (int i = 0; i < _researchCards.Length; i++)
            {
                var go = CreatePanel(host, "PesquisaCard", Area(.015f+i%3*.323f,.095f+i/3*.425f,.323f,.41f,6), Panel2);
                var t = go.transform;
                var card = new ResearchCard
                {
                    Background = go.GetComponent<Image>(),
                    Title = OperationText(t, "Nome", Area(.05f,.05f,.90f,.16f), 20, Text, true),
                    Desc = OperationText(t, "Desc", Area(.05f,.22f,.90f,.26f), 16, Muted),
                    Meta = OperationText(t, "Meta", Area(.05f,.50f,.90f,.14f), 15, Cyan, true),
                    Status = OperationText(t, "Status", Area(.05f,.65f,.90f,.10f), 14, Warn)
                };
                card.StartBtn = OperationButton(t, "Pesquisar", Area(.05f,.77f,.90f,.16f), () =>
                {
                    var boot = GameBootstrap.Instance;
                    if (boot?.PlayerCompany == null || string.IsNullOrEmpty(card.NodeId)) return;
                    if (boot.Simulation.Research.StartResearch(boot.PlayerCompany, card.NodeId))
                    {
                        boot.Simulation.EventBus.Publish(new ProjectCompletedEvent
                        {
                            OccurredAt = new DateTimeOffset(boot.Clock.CurrentDate),
                            CompanyId = boot.PlayerCompany.Id,
                            ProjectName = "Pesquisa iniciada: " + card.Title.text,
                            Success = true
                        });
                    }
                    Refresh();
                }, true);
                card.StartLabel = card.StartBtn.GetComponentInChildren<Text>();
                _researchCards[i] = card;
            }
        }

        private void RefreshResearch(GameBootstrap boot, Empire.Companies.Company c)
        {
            var nodes = boot.Simulation.Research.GetNodesForSector(c.SectorId);
            int done = 0;
            for (int i = 0; i < nodes.Count; i++)
                if (boot.Simulation.Research.GetState(c.Id, nodes[i].Id)?.Status == Empire.Research.ResearchStatus.Completed) done++;
            _researchHeader.text = $"Pesquisa & Desenvolvimento   /   {boot.GetCurrentSectorModule()?.Descriptor.Name}   •   {done}/{nodes.Count} concluídas";

            for (int i = 0; i < _researchCards.Length; i++)
            {
                var card = _researchCards[i];
                bool show = i < nodes.Count;
                card.Background.gameObject.SetActive(show);
                if (!show) continue;
                var n = nodes[i];
                var st = boot.Simulation.Research.GetState(c.Id, n.Id);
                card.NodeId = n.Id;
                card.Title.text = n.Name;
                card.Desc.text = n.Description;
                card.Meta.text = $"{n.Cost}  •  {n.Days}d  •  +{n.BonusAmount:0} em {string.Join(", ", n.BonusAttributes)}";

                if (st == null)
                {
                    card.Background.color = Panel2;
                    card.Status.text = "Disponível";
                    card.Status.color = Muted;
                    card.StartBtn.interactable = true;
                    card.StartLabel.text = "Pesquisar";
                }
                else if (st.Status == Empire.Research.ResearchStatus.InProgress)
                {
                    card.Background.color = new Color32(20, 42, 64, 255);
                    card.Status.text = $"Em andamento: {st.Progress:0}% ({st.ElapsedDays}/{n.Days}d)";
                    card.Status.color = Cyan;
                    card.StartBtn.interactable = false;
                    card.StartLabel.text = "Pesquisando...";
                }
                else
                {
                    card.Background.color = ActiveOperation;
                    card.Status.text = "Concluída (bônus ativo)";
                    card.Status.color = OperationGreen;
                    card.StartBtn.interactable = false;
                    card.StartLabel.text = "Concluída";
                }
            }
        }
    }
}
