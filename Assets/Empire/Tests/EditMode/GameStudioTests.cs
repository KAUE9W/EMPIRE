using System;
using NUnit.Framework;
using Empire.Core;
using Empire.Products;
using Empire.Companies;
using Empire.Sectors;
using Empire.Persistence;
using Empire.Employees;

namespace Empire.Tests.EditMode
{
    public class GameStudioTests
    {
        SimulationController sim;
        Company company;
        readonly DateTime date=new DateTime(2027,1,1);
        [SetUp] public void Start()
        {
            var sectors=new SectorRegistry();
            sectors.RegisterDefaults();
            sim=new SimulationController(sectors,new DomainEventBus());
            company=sim.CreatePlayerCompany(SectorId.GameDevelopment,"Teste","BR","SP",date,Money.FromUnits(500000m));
        }
        ProductInstance Create(GameProject project) => sim.StartGame(company,"Projeto",project,date);

        [Test] public void DevelopmentChargesOnceAndSurvivesReload()
        {
            var p=Create(new GameProject());
            var initial=company.CashOnHand;
            Assert.IsFalse(sim.CanRelease(p));
            sim.ProcessDay(date);
            Assert.AreEqual(initial.Cents-p.Game.Spent,company.CashOnHand.Cents);
            Assert.Greater(p.Game.Spent,0);
            var save=SaveService.BuildSave(sim,new SimulationClock(),new CareerState());
            SaveService.ApplyToSimulation(SaveService.Deserialize(SaveService.Serialize(save)),sim,new SimulationClock());
            var loaded=sim.Products[0];
            Assert.AreEqual(p.Game.Progress,loaded.Game.Progress);
            for(int i=1;i<200;i++)sim.ProcessDay(date.AddDays(i));
            Assert.AreEqual(100,loaded.Game.Progress);
            Assert.AreEqual(loaded.Game.Budget,loaded.Game.Spent);
            Assert.IsTrue(sim.CanRelease(loaded));
        }

        [Test] public void ScopeAndTeamChangeSchedule()
        {
            var p=Create(new GameProject());
            var large=Create(new GameProject{Scope=2,Online=true});
            sim.ProcessDay(date);
            Assert.Greater(p.Game.Progress,large.Game.Progress);
            float first=p.Game.Progress;
            sim.HireEmployee(company,"gd_programmer","engineering","Ana",SeniorityLevel.Senior);
            sim.ProcessDay(date.AddDays(1));
            Assert.Greater(p.Game.Progress-first,first);
        }
        [Test] public void EarlyReleaseHurtsReviewsAndUpdatesTakeTime()
        {
            var p=Create(new GameProject());
            var q=Create(new GameProject());
            while(p.Game.Progress<70)sim.ProcessDay(date);
            sim.LaunchProduct(p,Money.FromUnits(49),date);
            for(int i=0;i<160;i++)sim.ProcessDay(date);
            sim.LaunchProduct(q,Money.FromUnits(49),date);
            Assert.Greater(q.Game.Critics,p.Game.Critics);
            Assert.IsTrue(sim.ScheduleUpdate(p,1));
            Assert.IsFalse(sim.ScheduleUpdate(p,2));
            for(int i=0;i<30;i++)sim.ProcessDay(date);
            Assert.AreEqual(1,p.Game.Updates);
            Assert.Greater(p.Game.Players,0);
        }
    }
}
