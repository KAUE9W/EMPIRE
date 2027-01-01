using System;
using System.Collections.Generic;
using System.Globalization;
using Empire.Core;
using Empire.Finance;
using Empire.Products;
using Empire.Sectors;
using UnityEngine;

namespace Empire.World
{
    public sealed partial class GameBootstrap
    {
        // Each design axis changes a pair of real product attributes before the first investment.
        private sealed class DesignAxis
        {
            public readonly string Label, First, Second;
            public readonly string[] Choices;

            public DesignAxis(string label, string first, string second, params string[] choices)
            {
                Label = label;
                First = first;
                Second = second;
                Choices = choices;
            }

            public void Apply(ProductInstance product, int choice)
            {
                Set(First, FirstDelta[choice]);
                Set(Second, SecondDelta[choice]);

                void Set(string id, float delta)
                {
                    var attr = product.GetAttribute(id);
                    attr.Value = attr.TargetValue = Mathf.Clamp(attr.Value + delta, 0, 100);
                }
            }
        }

        private static readonly int[] FirstDelta = { 9, 5, -4 };
        private static readonly int[] SecondDelta = { -6, 4, 19 };
        private static readonly string[] DesignScopes = { "Mínimo", "Médio", "Máximo" };
        private static readonly Dictionary<SectorId, (DesignAxis A, DesignAxis B, string Test)> Designs = new()
        {
            [SectorId.ArtificialIntelligence] = (
                new("Tipo de modelo", "speed", "coding", "Leve", "Assistente", "Programador"),
                new("Treinamento", "efficiency", "reasoning", "Destilação", "Misto", "Raciocínio"),
                "Benchmarks simulados"),
            [SectorId.Automotive] = (
                new("Categoria", "fuel_efficiency", "power", "Hatch", "Sedã", "Esportivo"),
                new("Suspensão", "handling", "comfort", "Firme", "Mista", "Adaptativa"),
                "Teste de pista"),
            [SectorId.Smartphone] = (
                new("Processador", "battery", "performance", "Econômico", "Equilibrado", "Alto desempenho"),
                new("Conjunto óptico", "price_competitiveness", "camera", "Lente única", "Dupla", "Teleobjetiva"),
                "Teste do aparelho"),
            [SectorId.Semiconductor] = (
                new("Arquitetura", "efficiency", "compute", "Embarcado", "Híbrido", "Acelerador"),
                new("Litografia", "yield", "node", "Consolidada", "Intermediária", "Avançada"),
                "Teste de bancada"),
            [SectorId.Banking] = (
                new("Tipo de conta", "fees_competitiveness", "credit_offer", "Essencial", "Corrente", "Empresarial"),
                new("Atendimento", "automation", "customer_support", "Automático", "Híbrido", "Gerente pessoal"),
                "Avaliação do serviço"),
            [SectorId.Retail] = (
                new("Formato de loja", "pricing", "assortment", "Desconto", "Mercado", "Hipermercado"),
                new("Canal de vendas", "store_quality", "digital_presence", "Balcão", "Retirada", "Entrega online"),
                "Avaliação da loja")
        };

        private int _designA, _designB;
        private static readonly Color DesignSurface = new Color32(25,28,32,255);
        private static readonly Color DesignCyan = new Color32(92,219,243,255);
        private static readonly Color DesignGreen = new Color32(80,224,151,255);
        private static readonly Color DesignMuted = new Color32(185,195,205,255);
        private static readonly Color DesignWarning = new Color32(255,179,110,255);

        private static void DesignFill(Rect area, Color color)
        {
            Color old = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(area, Texture2D.whiteTexture);
            GUI.color = old;
        }

        private static void DesignLabel(Rect area, string text, Color color, int size = 15, bool bold = false)
        {
            var style = new GUIStyle(GUI.skin.label) {
                fontSize = size, alignment = TextAnchor.MiddleLeft, wordWrap = true,
                clipping = TextClipping.Clip, richText = false,
                fontStyle = bold ? FontStyle.Bold : FontStyle.Normal
            };
            style.normal.textColor = color;
            GUI.Label(area, text, style);
        }

        private static bool DesignButton(Rect area, string text, bool chosen = false, bool primary = false, bool enabled = true)
        {
            Color background = primary ? DesignGreen : chosen ? DesignCyan : (Color)new Color32(46,53,61,255);
            if (!enabled) background = new Color32(47,55,60,255);
            else if (area.Contains(Event.current.mousePosition)) background = Color.Lerp(background, Color.white, .14f);
            DesignFill(area, background);
            var style = new GUIStyle(GUI.skin.label) {
                alignment = TextAnchor.MiddleCenter, fontSize = 14, fontStyle = FontStyle.Bold
            };
            style.normal.textColor = !enabled ? DesignMuted : primary || chosen ? Color.black : Color.white;
            GUI.Label(area, text, style);
            return enabled && GUI.Button(area, GUIContent.none, GUIStyle.none);
        }

        private static int DesignOptions(float x, float y, float width, string[] labels, int choice)
        {
            float column = (width + 6) / labels.Length;
            for (int i = 0; i < labels.Length; i++)
                if (DesignButton(new Rect(x + column*i,y,column-6,35),labels[i],choice == i)) choice = i;
            return choice;
        }

        private static ProductAttributeDefinition DesignAttribute(ISectorModule module, string id)
        {
            foreach (var definition in module.ProductAttributes)
                if (definition.Id == id) return definition;
            throw new InvalidOperationException("Atributo de projeto ausente: " + id);
        }

        private static int DrawDesignAxis(ISectorModule module, DesignAxis axis, float y, int choice)
        {
            DesignLabel(new Rect(85,y,460,24),axis.Label,DesignCyan,15,true);
            choice = DesignOptions(85,y+29,462,axis.Choices,choice);
            var a = DesignAttribute(module,axis.First);
            var b = DesignAttribute(module,axis.Second);
            string effects = $"{a.Name} {FirstDelta[choice]:+0;-0}     /     {b.Name} {SecondDelta[choice]:+0;-0}";
            DesignLabel(new Rect(85,y+67,464,38),effects,DesignMuted,14);
            return choice;
        }

        private static string DesignTest(ISectorModule module, ProductInstance product, DesignAxis axis)
        {
            string Score(string id) => $"{DesignAttribute(module,id).Name} {product.GetAttribute(id)?.Value:0.#}";
            return Score(axis.First) + "    /    " + Score(axis.Second);
        }

        private void DrawSectorDesign(GUIStyle title)
        {
            var module = GetCurrentSectorModule();
            var design = Designs[module.Descriptor.Id];
            var cash = PlayerCompany.CashOnHand;
            DesignFill(new Rect(40,24,1020,672),new Color32(17,19,21,255));
            GUI.Label(new Rect(64,41,560,38),module.Descriptor.Name + "    /    Desenvolvimento",title);
            DesignLabel(new Rect(634,43,258,34),"Caixa   " + cash.ToRawString(),DesignMuted);
            if (DesignButton(new Rect(908,42,126,36),"Voltar   Esc")) { _studio = false; return; }

            DesignFill(new Rect(64,96,504,384),DesignSurface);
            DesignFill(new Rect(582,96,452,384),DesignSurface);
            DesignFill(new Rect(64,494,970,178),DesignSurface);
            DesignLabel(new Rect(85,108,455,26),"01    /    Nome do projeto",Color.white,17,true);
            var inputStyle = new GUIStyle(GUI.skin.textField) { fontSize = 16, alignment = TextAnchor.MiddleLeft };
            _productName = GUI.TextField(new Rect(85,141,462,34),_productName,36,inputStyle).Replace("<","").Replace(">","");
            _designA = DrawDesignAxis(module,design.A,183,_designA);
            _designB = DrawDesignAxis(module,design.B,294,_designB);

            // Setup is paid once. The simulation separately distributes R&D spending over time.
            var setup = Money.FromUnits(GetSectorStarterCapital(module.Descriptor.Id) * .005m * (1 + _designA + _designB));
            DesignLabel(new Rect(85,408,465,28),"Protótipo agora    " + setup.ToRawString(),DesignGreen,16,true);
            DesignLabel(new Rect(85,439,468,27),"Os ajustes acima alteram os atributos iniciais do produto.",DesignMuted,14);

            DesignLabel(new Rect(602,108,300,26),"02    /    Primeiro investimento",Color.white,17,true);
            if (DesignButton(new Rect(924,106,39,32),"<")) CycleInvestment(-1);
            if (DesignButton(new Rect(971,106,39,32),">")) CycleInvestment(1);
            var inv = SelectedInvestment;
            DesignLabel(new Rect(602,144,411,42),inv.Name,DesignCyan,18,true);
            DesignLabel(new Rect(602,187,410,48),inv.ExpectedBenefit,DesignMuted);
            int days = SuggestInvestmentDeadline(inv);
            DesignLabel(new Rect(602,237,409,24),$"Prazo   {days} dias       /       Risco   {inv.Risk:P0}",Color.white);
            _scope = DesignOptions(602,270,408,DesignScopes,_scope);
            var budget = _scope == 0 ? inv.MinCost : _scope == 2 ? inv.MaxCost : (inv.MinCost + inv.MaxCost) / 2;
            var total = setup + budget;
            DesignLabel(new Rect(602,315,412,25),"Investimento gradual    " + budget.ToRawString(),DesignMuted);
            DesignLabel(new Rect(602,343,412,28),"Custo previsto    " + total.ToRawString(),Color.white,17,true);
            bool validName = !string.IsNullOrWhiteSpace(_productName);
            string note = !validName ? "Dê um nome ao projeto." : cash < total ?
                "Faltam " + (total - cash).ToRawString() : "Saldo previsto    " + (cash - total).ToRawString();
            DesignLabel(new Rect(602,374,409,28),note,cash < total || !validName ? DesignWarning : DesignMuted);
            if (DesignButton(new Rect(602,414,408,44),"Iniciar desenvolvimento",primary:true,enabled:validName && cash >= total))
            {
                string version = "1.0  /  " + design.A.Choices[_designA] + " + " + design.B.Choices[_designB];
                var product = Simulation.CreateProduct(PlayerCompany,_productName.Trim(),version);
                design.A.Apply(product,_designA);
                design.B.Apply(product,_designB);
                product.QualityScore = InvestmentEngine.ComputeQualityScore(product);
                Simulation.QueueInvestmentByDefinitionId(PlayerCompany,product,inv.Id,budget,days);
                PlayerCompany.Ledger.Post(Clock.CurrentDate,"Protótipo de " + product.Name,"DESIGN-" + product.Id.Value,
                    new LedgerEntryLine("5400",setup,Money.Zero,version),
                    new LedgerEntryLine("1000",Money.Zero,setup,"Caixa"));
                PlayerCompany.CashOnHand = PlayerCompany.Ledger.GetBalance("1000");
                SelectProductById(product.Id.Value);
                LastSaveMessage = $"Em desenvolvimento   {product.Name} • {days} dias";
                _studio = false;
                return;
            }

            var selected = SelectedProduct;
            DesignLabel(new Rect(85,507,566,28),"03    /    " + design.Test + "    •    Notas de 0 a 100",DesignCyan,16,true);
            if (selected == null)
            {
                DesignLabel(new Rect(85,544,898,89),"Inicie um projeto para acompanhar os testes aqui. Após concluir um investimento, defina o preço e lance o produto.",DesignMuted,17);
                return;
            }
            DesignLabel(new Rect(85,539,595,41),selected.Name + "    /    " + selected.Version,Color.white,16,true);
            DesignLabel(new Rect(85,581,599,34),DesignTest(module,selected,design.A),DesignMuted,14);
            DesignLabel(new Rect(85,617,599,34),DesignTest(module,selected,design.B),DesignMuted,14);
            if (selected.Status == ProductStatus.Launched)
            {
                DesignLabel(new Rect(702,526,300,49),"À venda    " + selected.UnitPrice.ToRawString(),DesignGreen,17,true);
                DesignLabel(new Rect(702,580,300,44),$"Vendas acumuladas    {selected.UnitsSoldTotal:N0}",DesignMuted);
                return;
            }
            bool ready = Simulation.CanRelease(selected);
            DesignLabel(new Rect(698,506,318,27),"Preço de venda (R$)",Color.white);
            _price = GUI.TextField(new Rect(700,536,308,32),_price,13,inputStyle);
            bool validPrice = decimal.TryParse(_price.Replace(',','.'),NumberStyles.AllowDecimalPoint,
                CultureInfo.InvariantCulture,out var price) && price >= .01m && price <= 100000000m &&
                decimal.Round(price,2) == price;
            string status = !ready ? "Conclua um investimento para lançar." :
                !validPrice ? "Informe de 0,01 a 100.000.000,00." : "Pronto para lançamento.";
            DesignLabel(new Rect(698,573,317,31),status,ready && validPrice ? DesignGreen : DesignWarning,14);
            if (DesignButton(new Rect(700,610,308,40),"Lançar produto",primary:true,enabled:ready && validPrice))
            {
                Simulation.LaunchProduct(selected,Money.FromUnits(price),Clock.CurrentDate);
                LastSaveMessage = selected.Name + " chegou ao mercado.";
                _studio = false;
            }
        }
    }
}
