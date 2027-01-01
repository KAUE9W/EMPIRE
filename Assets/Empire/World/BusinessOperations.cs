using System;
using System.Collections.Generic;
using Empire.Core;
using Empire.Employees;
using Empire.Products;
using Empire.Sectors;
using UnityEngine;

namespace Empire.World
{
    public sealed partial class GameBootstrap
    {
        private bool _studio, _hiring;
        private int _job, _deptIdx, _grade = 2, _scope, _hireQtyIdx, _hireMode;
        private string _productName, _price;
        private static readonly string[] Grades = {"Estágio", "Júnior", "Pleno", "Sênior", "Especialista", "Elite"};
        private static readonly int[] HireQtyOptions = { 1, 2, 3, 5 };
        private static readonly string[] HireQtyLabels = { "1x", "2x", "3x", "5x" };
        private static readonly string[] HireModes = { "Por departamento (rápido)", "Por cargo específico" };

        private static string DeptDisplayName(string deptId)
        {
            return (deptId ?? "operations").ToLowerInvariant() switch
            {
                "rnd" or "ai_research" or "research" => "P&D / Criação",
                "engineering" or "ai_platform" => "Engenharia",
                "operations" => "Operações",
                "quality" => "Qualidade / QA",
                "marketing" => "Marketing",
                "finance" => "Finanças",
                "sales" => "Vendas",
                "hr" => "RH",
                _ => deptId
            };
        }

        public void OpenHiring()
        {
            if (InSetup || MenuVisible) return;
            _hiring = true;
            _job = 0;
            _deptIdx = 0;
            _hireQtyIdx = 0;
            _hireMode = 0;
        }

        public void OpenStudio()
        {
            if (InSetup || MenuVisible) return;
            _studio = true;
            _newGame = PlayerCompany.SectorId=="GameDevelopment" && SelectedProduct==null;
            _design = new GameProject();
            _studioMessage="";
            _gamePrice=SelectedProduct?.Game?.Model==2?29:79;
            _scope = 0;
            _productName = PlayerCompany.Name + " " + GetSectorProductBaseName(PlayerCompany.SectorId).Replace("Astra ", "") + " " + (GetPlayerProducts().Count+1);
            _price = GetSectorDefaultPrice(PlayerCompany.SectorId).ToString();
        }

        private Money RoleSalary(JobRoleDefinition role) =>
            role.MinSalary + (role.MaxSalary - role.MinSalary) * (_grade / 5m);

        private void DrawOperations(GUIStyle title)
        {
            var module = GetCurrentSectorModule();
            if (_hiring)
            {
                GUI.Label(new Rect(76,42,760,38), module.Descriptor.Name + "    /    Contratação", title);
                if (GUI.Button(new Rect(916,42,108,34), "Voltar   Esc")) { _studio = _hiring = false; return; }
                GUI.Label(new Rect(76,84,948,26), $"Caixa disponível    {PlayerCompany.CashOnHand.ToRawString()}    •    Equipe atual: {Simulation.CountEmployees(PlayerCompany.Id)}");

                _hireMode = GUI.Toolbar(new Rect(76,116,520,34), _hireMode, HireModes);
                GUI.Label(new Rect(618,116,76,34), "Nível:");
                _grade = GUI.Toolbar(new Rect(682,116,342,34), _grade, new[]{"Est.", "Jr.", "Pl.", "Sr.", "Esp.", "Eli."});

                var roles = module.Roles;
                var deptOrder = new List<string>();
                var byDept = new Dictionary<string, List<JobRoleDefinition>>(StringComparer.OrdinalIgnoreCase);
                for (int i = 0; i < roles.Count; i++)
                {
                    string d = string.IsNullOrWhiteSpace(roles[i].DepartmentId) ? "operations" : roles[i].DepartmentId;
                    if (!byDept.TryGetValue(d, out var list))
                    {
                        list = new List<JobRoleDefinition>();
                        byDept[d] = list;
                        deptOrder.Add(d);
                    }
                    list.Add(roles[i]);
                }

                List<JobRoleDefinition> selectedRoles = new List<JobRoleDefinition>();
                string selectionSummary;

                if (_hireMode == 0)
                {
                    // Modo rápido: escolher departamentos em vez de 15 cargos específicos.
                    _deptIdx = Mathf.Clamp(_deptIdx, 0, Math.Max(0, deptOrder.Count - 1));
                    var deptLabels = new string[deptOrder.Count];
                    for (int i = 0; i < deptOrder.Count; i++)
                    {
                        var list = byDept[deptOrder[i]];
                        int cur = Simulation.CountEmployees(PlayerCompany.Id, deptOrder[i]);
                        deptLabels[i] = $"{DeptDisplayName(deptOrder[i])}\n({list.Count} cargos • {cur} ativos)";
                    }
                    int cols = Math.Min(3, Math.Max(1, deptOrder.Count));
                    _deptIdx = GUI.SelectionGrid(new Rect(76,164,948,186), _deptIdx, deptLabels, cols);

                    string chosenDept = deptOrder[_deptIdx];
                    var deptRoles = byDept[chosenDept];
                    // Contrata o núcleo representativo do depto (até 2 cargos principais por clique).
                    int coreCount = Math.Min(deptRoles.Count, 2);
                    var names = new List<string>();
                    for (int i = 0; i < coreCount; i++)
                    {
                        selectedRoles.Add(deptRoles[i]);
                        names.Add(deptRoles[i].Name);
                    }
                    selectionSummary = $"{DeptDisplayName(chosenDept)}  •  Inclui: {string.Join(", ", names)}";
                }
                else
                {
                    _job = Mathf.Clamp(_job, 0, Math.Max(0, roles.Count - 1));
                    var names = new string[roles.Count];
                    for (int i = 0; i < roles.Count; i++) names[i] = roles[i].Name;
                    _job = GUI.SelectionGrid(new Rect(76,164,948,186), _job, names, 3);
                    selectedRoles.Add(roles[_job]);
                    selectionSummary = $"{roles[_job].Name}  •  {DeptDisplayName(roles[_job].DepartmentId)}";
                }

                GUI.Label(new Rect(76,368,120,34), "Quantidade:");
                _hireQtyIdx = GUI.Toolbar(new Rect(188,366,320,34), _hireQtyIdx, HireQtyLabels);
                int qty = HireQtyOptions[_hireQtyIdx];

                Money packSalary = Money.Zero;
                for (int i = 0; i < selectedRoles.Count; i++) packSalary += RoleSalary(selectedRoles[i]);
                Money totalBatchSalary = packSalary * qty;

                // Pacote essencial da empresa: 1 cargo principal de cada departamento (enxuto para todos os setores).
                var starterRoles = new List<JobRoleDefinition>();
                Money starterSalary = Money.Zero;
                for (int i = 0; i < deptOrder.Count; i++)
                {
                    var core = byDept[deptOrder[i]][0];
                    starterRoles.Add(core);
                    starterSalary += RoleSalary(core);
                }

                GUI.Label(new Rect(76,414,948,60),
                    $"{selectionSummary}\nNível: {Grades[_grade]}  •  Folha mensal deste lote ({qty * selectedRoles.Count} pessoas): {totalBatchSalary.ToRawString()}/mês");

                GUI.enabled = PlayerCompany.CashOnHand >= totalBatchSalary;
                string btnLabel = _hireMode == 0
                    ? $"Contratar departamento ({qty * selectedRoles.Count} pessoas)"
                    : (qty == 1 ? "Contratar 1" : $"Contratar {qty}x");
                if (GUI.Button(new Rect(76,486,430,48), btnLabel))
                {
                    int hired = 0;
                    for (int q = 0; q < qty; q++)
                    {
                        for (int i = 0; i < selectedRoles.Count; i++)
                        {
                            var r = selectedRoles[i];
                            var hire = Simulation.HireEmployee(PlayerCompany, r.Id, r.DepartmentId, null, (SeniorityLevel)_grade);
                            hire.Salary = RoleSalary(r);
                            hired++;
                        }
                    }
                    LastSaveMessage = $"Contratação concluída   +{hired} pessoa(s) ({Grades[_grade]})";
                }

                GUI.enabled = PlayerCompany.CashOnHand >= starterSalary;
                if (GUI.Button(new Rect(526,486,498,48), $"Montar equipe essencial ({starterRoles.Count} deptos • {starterSalary.ToRawString()}/mês)"))
                {
                    for (int i = 0; i < starterRoles.Count; i++)
                    {
                        var r = starterRoles[i];
                        var hire = Simulation.HireEmployee(PlayerCompany, r.Id, r.DepartmentId, null, (SeniorityLevel)_grade);
                        hire.Salary = RoleSalary(r);
                    }
                    LastSaveMessage = $"Equipe essencial montada   +{starterRoles.Count} pessoas ({Grades[_grade]})";
                }
                GUI.enabled = true;

                if (!string.IsNullOrWhiteSpace(LastSaveMessage))
                    GUI.Label(new Rect(76,552,948,32), LastSaveMessage);
                return;
            }

            if (PlayerCompany.SectorId=="GameDevelopment" && (_newGame || SelectedProduct?.Game!=null))
                DrawGameStudio();
            else DrawSectorDesign(title);
        }
    }
}
