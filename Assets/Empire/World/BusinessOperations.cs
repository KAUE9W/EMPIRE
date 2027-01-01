using System;
using Empire.Core;
using Empire.Employees;
using Empire.Products;
using UnityEngine;

namespace Empire.World
{
    public sealed partial class GameBootstrap
    {
        private bool _studio, _hiring;
        private int _job, _grade = 2, _scope, _hireQtyIdx;
        private string _productName, _price;
        private static readonly string[] Grades = {"Estágio", "Júnior", "Pleno", "Sênior", "Especialista", "Elite"};
        private static readonly int[] HireQtyOptions = { 1, 3, 5, 10 };
        private static readonly string[] HireQtyLabels = { "1x", "3x", "5x", "10x" };

        public void OpenHiring()
        {
            if (InSetup || MenuVisible) return;
            _hiring = true;
            _job = 0;
            _hireQtyIdx = 0;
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

        private void DrawOperations(GUIStyle title)
        {
            var module = GetCurrentSectorModule();
            if (_hiring)
            {
                GUI.Label(new Rect(76,51,820,40), module.Descriptor.Name + "    /    Contratação", title);
                if (GUI.Button(new Rect(916,50,108,34), "Voltar   Esc")) { _studio = _hiring = false; return; }
                GUI.Label(new Rect(76,100,948,30), $"Caixa disponível    {PlayerCompany.CashOnHand.ToRawString()}    •    Equipe atual: {Simulation.CountEmployees(PlayerCompany.Id)}");

                var roles = module.Roles;
                var names = new string[roles.Count];
                for (int i = 0; i < names.Length; i++) names[i] = roles[i].Name;
                _job = GUI.SelectionGrid(new Rect(76,144,948,210), _job, names, 3);
                _grade = GUI.Toolbar(new Rect(76,374,948,38), _grade, Grades);

                GUI.Label(new Rect(76,426,180,34), "Quantidade:");
                _hireQtyIdx = GUI.Toolbar(new Rect(186,424,360,36), _hireQtyIdx, HireQtyLabels);
                int qty = HireQtyOptions[_hireQtyIdx];

                var role = roles[_job];
                var salary = role.MinSalary + (role.MaxSalary - role.MinSalary) * (_grade / 5m);
                var batchSalary = salary * qty;
                var allRolesSalary = Money.Zero;
                for (int i = 0; i < roles.Count; i++)
                    allRolesSalary += roles[i].MinSalary + (roles[i].MaxSalary - roles[i].MinSalary) * (_grade / 5m);

                GUI.Label(new Rect(76,474,928,68),
                    $"{role.Name}    /    {role.DepartmentId}\nSalário unitário    {salary.ToRawString()}    •    Folha do lote ({qty}x)    {batchSalary.ToRawString()}/mês");

                GUI.enabled = PlayerCompany.CashOnHand >= batchSalary;
                string btnLabel = qty == 1 ? "Contratar 1" : $"Contratar {qty} de uma vez";
                if (GUI.Button(new Rect(76,558,310,48), btnLabel))
                {
                    for (int i = 0; i < qty; i++)
                    {
                        var hire = Simulation.HireEmployee(PlayerCompany, role.Id, role.DepartmentId, null, (SeniorityLevel)_grade);
                        hire.Salary = salary;
                    }
                    LastSaveMessage = qty == 1
                        ? $"Contratação concluída   {role.Name}"
                        : $"Lote contratado   {qty}x {role.Name}";
                }

                GUI.enabled = PlayerCompany.CashOnHand >= allRolesSalary;
                if (GUI.Button(new Rect(406,558,340,48), $"Montar equipe ({roles.Count} cargos)"))
                {
                    for (int i = 0; i < roles.Count; i++)
                    {
                        var r = roles[i];
                        var sal = r.MinSalary + (r.MaxSalary - r.MinSalary) * (_grade / 5m);
                        var hire = Simulation.HireEmployee(PlayerCompany, r.Id, r.DepartmentId, null, (SeniorityLevel)_grade);
                        hire.Salary = sal;
                    }
                    LastSaveMessage = $"Equipe montada   +{roles.Count} pessoas ({Grades[_grade]})";
                }
                GUI.enabled = true;

                if (!string.IsNullOrWhiteSpace(LastSaveMessage))
                    GUI.Label(new Rect(76,620,948,30), LastSaveMessage);
                return;
            }

            if (PlayerCompany.SectorId=="GameDevelopment" && (_newGame || SelectedProduct?.Game!=null))
                DrawGameStudio();
            else DrawSectorDesign(title);
        }
    }
}
