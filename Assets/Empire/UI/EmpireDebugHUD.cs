using System.Text;
using UnityEngine;
using UnityEngine.UI;
using Empire.Companies;
using Empire.Products;
using Empire.Core;
using Empire.World;
using Empire.Employees;

namespace Empire.UI
{
    /// <summary>
    /// HUD debug/runtime mínimo (sem depender de cena). Mostra estado real da simulação.
    /// Serve como base visual inicial até o EmpireOS completo.
    /// </summary>
    public sealed class EmpireDebugHUD : MonoBehaviour
    {
        private Text _leftText;
        private Text _rightText;
        private Text _headerText;
        private readonly StringBuilder _sb = new StringBuilder(1024);
        private float _refreshTimer;

        private void Awake()
        {
            BuildUi();
        }

        private void Update()
        {
            _refreshTimer -= Time.unscaledDeltaTime;
            if (_refreshTimer > 0f) return;
            _refreshTimer = 0.25f;
            Refresh();
        }

        private void BuildUi()
        {
            var canvasGo = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 1000;

            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            CreatePanel(canvasGo.transform, "Header", new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -40), new Vector2(0, 80), new Color(0.07f, 0.09f, 0.12f, 0.95f));
            _headerText = CreateText(canvasGo.transform, "HeaderText", new Vector2(0, 1), new Vector2(1, 1), new Vector2(20, -40), new Vector2(-40, 70), 22, TextAnchor.MiddleLeft, Color.white);

            CreatePanel(canvasGo.transform, "Left", new Vector2(0, 0), new Vector2(0.5f, 1), new Vector2(10, 10), new Vector2(-10, -90), new Color(0.09f, 0.11f, 0.15f, 0.92f));
            _leftText = CreateText(canvasGo.transform, "LeftText", new Vector2(0, 0), new Vector2(0.5f, 1), new Vector2(30, 20), new Vector2(-20, -100), 20, TextAnchor.UpperLeft, new Color(0.9f, 0.93f, 0.96f, 1f));

            CreatePanel(canvasGo.transform, "Right", new Vector2(0.5f, 0), new Vector2(1, 1), new Vector2(10, 10), new Vector2(-20, -90), new Color(0.08f, 0.10f, 0.14f, 0.92f));
            _rightText = CreateText(canvasGo.transform, "RightText", new Vector2(0.5f, 0), new Vector2(1, 1), new Vector2(20, 20), new Vector2(-30, -100), 20, TextAnchor.UpperLeft, new Color(0.9f, 0.93f, 0.96f, 1f));
        }

        private static void CreatePanel(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax, Color color)
        {
            var go = new GameObject(name, typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.color = color;
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
        }

        private static Text CreateText(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax, int fontSize, TextAnchor anchor, Color color)
        {
            var go = new GameObject(name, typeof(Text));
            go.transform.SetParent(parent, false);
            var t = go.GetComponent<Text>();
            t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            t.fontSize = fontSize;
            t.alignment = anchor;
            t.color = color;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.supportRichText = true;
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
            return t;
        }

        private void Refresh()
        {
            var boot = GameBootstrap.Instance;
            if (boot == null || boot.PlayerCompany == null)
            {
                if (_headerText != null) _headerText.text = "EMPIRE - aguardando bootstrap...";
                return;
            }

            Company c = boot.PlayerCompany;
            ProductInstance p = boot.DemoAiProduct;
            SimulationClock clock = boot.Clock;

            string speed = clock.IsPaused ? "PAUSADO" : clock.Speed.ToString();
            string saveMsg = string.IsNullOrEmpty(boot.LastSaveMessage) ? "" : $"  |  {boot.LastSaveMessage}";
            _headerText.text = $"  <b>EMPIRE</b>  |  {c.Name}  |  {clock.GetFormattedDate()}  |  Velocidade: {speed}  |  [Space]=Pausa [1-4]=Vel [D]=+1dia [W]=+1sem [H]=Contratar [J]=Demitir [O]=Ordem [F5]=Salvar [F9]=Carregar{saveMsg}";

            _sb.Clear();
            _sb.AppendLine("<b><color=#7CFF9B>RELATORIO FINANCEIRO</color></b>");
            _sb.AppendLine();
            _sb.AppendLine($"Empresa: {c.Name} ({c.SectorId})");
            _sb.AppendLine($"Status: {ColorStatus(c.Status.ToString())}");
            _sb.AppendLine();
            _sb.AppendLine($"Saldo em caixa: <color=#7CFF9B>{c.CashOnHand.ToRawString()}</color>");
            _sb.AppendLine($"Receita mensal: <color=#7CFF9B>{c.MonthlyRevenue.ToRawString()}</color>");
            _sb.AppendLine($"Despesas mensais: <color=#FF8A8A>{c.MonthlyExpenses.ToRawString()}</color>");
            _sb.AppendLine($"Divida total: <color=#FFB86B>{c.TotalDebt.ToRawString()}</color>");
            _sb.AppendLine();
            _sb.AppendLine("<b><color=#8EC5FF>RISCO / SAUDE</color></b>");
            _sb.AppendLine($"Risco de falencia: {RiskColor(c.Risk.BankruptcyRisk)}{c.Risk.BankruptcyRisk:0}%</color>");
            _sb.AppendLine($"Liquidez: {c.Risk.LiquidityScore:0}/100");
            _sb.AppendLine($"Credito: {c.Risk.CreditRatingScore:0}/100");
            _sb.AppendLine($"Runway: {c.Risk.MonthsOfRunway} mes(es)");
            _sb.AppendLine($"Reputacao: {c.Reputation:0}/100");
            _sb.AppendLine($"Moral: {c.EmployeeMorale:0}/100");

            int employeeCount = boot.Simulation != null ? boot.Simulation.CountEmployees(c.Id) : 0;
            Money payroll = boot.Simulation != null ? boot.Simulation.Hr.MonthlyPayroll(c, boot.Simulation.Employees) : Money.Zero;
            _sb.AppendLine();
            _sb.AppendLine("<b><color=#8EC5FF>RH / EQUIPE</color></b>");
            _sb.AppendLine($"Funcionarios: {employeeCount}");
            _sb.AppendLine($"Folha mensal estimada: <color=#FFB86B>{payroll.ToRawString()}</color>");

            if (boot.Simulation != null)
            {
                var emps = boot.Simulation.GetEmployees(c.Id);
                int max = emps.Count > 5 ? 5 : emps.Count;
                for (int i = 0; i < max; i++)
                {
                    Employee e = emps[i];
                    _sb.AppendLine($"- {e.Name} | {e.RoleId} | {e.DepartmentId} | {e.Seniority} | {e.Salary.ToRawString()}");
                }
                if (emps.Count > max) _sb.AppendLine($"- (+{emps.Count - max} funcionarios)");
            }

            if (c.Risk.ActiveAlerts.Count > 0)
            {
                _sb.AppendLine();
                _sb.AppendLine("<b><color=#FF8A8A>ALERTAS</color></b>");
                int max = c.Risk.ActiveAlerts.Count > 5 ? 5 : c.Risk.ActiveAlerts.Count;
                for (int i = c.Risk.ActiveAlerts.Count - max; i < c.Risk.ActiveAlerts.Count; i++)
                {
                    _sb.AppendLine($"- {c.Risk.ActiveAlerts[i]}");
                }
            }

            _leftText.text = _sb.ToString();

            _sb.Clear();
            _sb.AppendLine("<b><color=#7CFF9B>PRODUTO / INVESTIMENTOS</color></b>");
            _sb.AppendLine();
            if (p != null)
            {
                _sb.AppendLine($"Produto: {p.Name} v{p.Version} ({p.Status})");
                _sb.AppendLine($"Preco: {p.UnitPrice.ToRawString()}");
                _sb.AppendLine($"Qualidade: {p.QualityScore:0.0}/100");
                _sb.AppendLine($"Aderencia mercado: {p.MarketFitScore:0.0}/100");
                _sb.AppendLine($"Usuarios/Unidades ultimo mes: {p.UnitsSoldLastMonth}");
                _sb.AppendLine($"Total vendido: {p.UnitsSoldTotal}");
                _sb.AppendLine();
                _sb.AppendLine("<b>Atributos</b>");
                int count = p.Attributes.Count > 10 ? 10 : p.Attributes.Count;
                for (int i = 0; i < count; i++)
                {
                    var a = p.Attributes[i];
                    _sb.AppendLine($"- {a.AttributeId}: {a.Value:0.0} / alvo {a.TargetValue:0.0}");
                }
            }

            _sb.AppendLine();
            _sb.AppendLine("<b><color=#8EC5FF>INVESTIMENTOS / ORDENS</color></b>");
            int shown = 0;
            if (boot.Simulation != null)
            {
                for (int i = 0; i < boot.Simulation.Investments.Count && shown < 8; i++)
                {
                    InvestmentOrder o = boot.Simulation.Investments[i];
                    if (o.CompanyId != c.Id) continue;
                    _sb.AppendLine($"- {o.InvestmentDefinitionId} [{o.DepartmentId}]: {o.Status} {o.Progress:0}% ({o.ElapsedDays}/{o.DeadlineDays}d) {o.Budget.ToRawString()}");
                    shown++;
                }
                for (int i = 0; i < boot.Simulation.Projects.Count && shown < 10; i++)
                {
                    ProjectWorkItem pr = boot.Simulation.Projects[i];
                    if (pr.CompanyId != c.Id) continue;
                    _sb.AppendLine($"- PROJ {pr.DepartmentId}: {pr.Name} | {pr.Status} {pr.Progress:0}%");
                    shown++;
                }
            }
            if (shown == 0) _sb.AppendLine("- nenhum");

            _sb.AppendLine();
            _sb.AppendLine("<b>Controles debug</b>");
            _sb.AppendLine("H = contratar (auto) | J = demitir ultimo | O = emitir ordem de melhoria (coding +5)");
            _sb.AppendLine();
            _sb.AppendLine("<b>Meta do slice</b>");
            _sb.AppendLine("Contratar equipe -> emitir ordem/investimento -> melhorar produto -> vender -> observar risco/falencia.");

            _rightText.text = _sb.ToString();
        }

        private static string ColorStatus(string status)
        {
            if (status == "Active") return "<color=#7CFF9B>Ativa</color>";
            if (status == "FinancialStress") return "<color=#FFD37A>Estresse financeiro</color>";
            if (status == "Insolvent") return "<color=#FF8A8A>Insolvente</color>";
            if (status == "Bankrupt") return "<color=#FF5555>Falida</color>";
            if (status == "InRecovery") return "<color=#8EC5FF>Em recuperacao</color>";
            return status;
        }

        private static string RiskColor(float risk)
        {
            if (risk >= 75f) return "<color=#FF5555>";
            if (risk >= 50f) return "<color=#FFB86B>";
            if (risk >= 25f) return "<color=#FFD37A>";
            return "<color=#7CFF9B>";
        }
    }
}
