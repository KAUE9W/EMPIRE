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
        private int _job, _grade = 2, _scope;
        private string _productName, _price;
        private static readonly string[] Grades = {"Estágio", "Júnior", "Pleno", "Sênior", "Especialista", "Elite"};

        public void OpenHiring()
        {
            if (InSetup || MenuVisible) return;
            _hiring = true;
            _job = 0;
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
            if (_hiring) {
            GUI.Label(new Rect(76,51,820,40),module.Descriptor.Name + (_hiring ? "    /    Contratação" : "    /    Desenvolvimento"),title);
            if (GUI.Button(new Rect(916,50,108,34),"Voltar   Esc")) { _studio = _hiring = false; return; }
            GUI.Label(new Rect(76,102,900,32),"Caixa disponível    " + PlayerCompany.CashOnHand.ToRawString());
                var roles = module.Roles;
                var names = new string[roles.Count];
                for (int i=0; i<names.Length; i++) names[i]=roles[i].Name;
                _job = GUI.SelectionGrid(new Rect(76,154,948,210),_job,names,3);
                _grade = GUI.Toolbar(new Rect(76,400,948,40),_grade,Grades);
                var role = roles[_job];
                var salary = role.MinSalary + (role.MaxSalary-role.MinSalary)*(_grade/5m);
                GUI.Label(new Rect(76,478,928,74),$"{role.Name}    /    {role.DepartmentId}\nSalário mensal    {salary.ToRawString()}");
                GUI.enabled = PlayerCompany.CashOnHand >= salary;
                if (GUI.Button(new Rect(76,580,310,48),"Contratar"))
                {
                    var hire = Simulation.HireEmployee(PlayerCompany,role.Id,role.DepartmentId,null,(SeniorityLevel)_grade);
                    hire.Salary = salary;
                    LastSaveMessage = $"Contratação concluída   {hire.Name} • {role.Name}";
                    _hiring=false;
                }
                GUI.enabled=true;
                return;
            }

            if (PlayerCompany.SectorId=="GameDevelopment" && (_newGame || SelectedProduct?.Game!=null))
                DrawGameStudio();
            else DrawSectorDesign(title);
        }
    }
}
