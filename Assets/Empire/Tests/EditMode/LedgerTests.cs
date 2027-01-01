using System;
using NUnit.Framework;
using Empire.Core;
using Empire.Finance;
using Empire.Companies;
using Empire.Persistence;
using Empire.Sectors;

namespace Empire.Tests.EditMode
{
    public sealed class LedgerTests
    {
        [Test]
        public void StockTrades_PersistAndChargeFeesWithoutChangingIssuerCash()
        {
            var registry = new SectorRegistry();
            registry.RegisterDefaults();
            var sim = new SimulationController(registry, new DomainEventBus());
            var clock = new SimulationClock();
            var rival = sim.CreateCompetitorCompany(SectorId.Retail,"Test","BR","SP",clock.CurrentDate,Money.FromUnits(1000000m));
            var career = new CareerState { PersonalCashCents = 100000 };
            Assert.AreEqual(1000L, StockMarket.Quote(rival).Cents);
            StockMarket.Trade(career,rival,10);
            Assert.AreEqual(89950L, career.PersonalCashCents);
            var save = SaveService.BuildSave(sim,clock,career);
            var restored = SaveService.Deserialize(SaveService.Serialize(save));
            SaveService.ApplyToSimulation(restored,sim,clock);
            career = restored.Career;
            rival = sim.Companies[0];
            Assert.AreEqual(10, StockMarket.Owned(career,rival));
            Assert.AreEqual(1005L, StockMarket.AverageCost(career,rival).Cents);
            StockMarket.Trade(career,rival,-4);
            Assert.AreEqual(6, StockMarket.Owned(career,rival));
            Assert.AreEqual(1005L, StockMarket.AverageCost(career,rival).Cents);
            StockMarket.Trade(career,rival,-6);
            Assert.AreEqual(0, StockMarket.Owned(career,rival));
            Assert.AreEqual(99900L, career.PersonalCashCents);
            Assert.AreEqual(100000000L, rival.Ledger.GetBalance("1000").Cents);
            rival.Risk.BankruptcyRisk = 70f;
            Assert.Less(StockMarket.Quote(rival).Cents,1000L);
        }

        [Test]
        public void StockTrades_RejectInvalidOrdersWithoutMovingFunds()
        {
            var rival = new Company("Test","Retail",false,new DateTime(2027,1,1));
            var capital = Money.FromUnits(1000000m);
            rival.Ledger.Post(new DateTime(2027,1,1),"Capital",
                new LedgerEntryLine("1000",capital,Money.Zero),
                new LedgerEntryLine("3000",Money.Zero,capital));
            var career = new CareerState { PersonalCashCents = 1000, StockPositions = null };
            StockMarket.Trade(career,rival,1);
            Assert.AreEqual(1000L,career.PersonalCashCents);
            career.PersonalCashCents = 100000000L;
            StockMarket.Trade(career,rival,int.MinValue);
            StockMarket.Trade(career,rival,5001);
            rival.IsPlayerControlled = true;
            StockMarket.Trade(career,rival,1);
            rival.IsPlayerControlled = false;
            rival.Status = CompanyStatus.Bankrupt;
            StockMarket.Trade(career,rival,1);
            Assert.AreEqual(100000000L,career.PersonalCashCents);
            Assert.AreEqual(0,StockMarket.Owned(career,rival));
        }

        [Test]
        public void Post_BalancedEntry_UpdatesBalancesAndKeepsEquation()
        {
            Ledger ledger = new Ledger();
            DateTime date = new DateTime(2026, 1, 1);

            ledger.Post(date, "Aporte inicial",
                new LedgerEntryLine("1000", Money.FromUnits(1000m), Money.Zero, "Caixa"),
                new LedgerEntryLine("3000", Money.Zero, Money.FromUnits(1000m), "Capital"));

            Assert.AreEqual(100000, ledger.GetBalance("1000").Cents);
            Assert.AreEqual(100000, ledger.GetBalance("3000").Cents);
            Assert.IsTrue(ledger.IsBalanced());
        }

        [Test]
        public void Post_UnbalancedEntry_Throws()
        {
            Ledger ledger = new Ledger();
            DateTime date = new DateTime(2026, 1, 1);

            Assert.Throws<InvalidOperationException>(() =>
            {
                ledger.Post(date, "Entrada inválida",
                    new LedgerEntryLine("1000", Money.FromUnits(100m), Money.Zero),
                    new LedgerEntryLine("3000", Money.Zero, Money.FromUnits(50m)));
            });
        }

        [Test]
        public void RevenueAndExpense_ProduceNetIncome()
        {
            Ledger ledger = new Ledger();
            DateTime date = new DateTime(2026, 1, 1);

            ledger.Post(date, "Aporte",
                new LedgerEntryLine("1000", Money.FromUnits(5000m), Money.Zero),
                new LedgerEntryLine("3000", Money.Zero, Money.FromUnits(5000m)));

            ledger.Post(date, "Venda",
                new LedgerEntryLine("1000", Money.FromUnits(2000m), Money.Zero),
                new LedgerEntryLine("4000", Money.Zero, Money.FromUnits(2000m)));

            ledger.Post(date, "Salários",
                new LedgerEntryLine("5100", Money.FromUnits(800m), Money.Zero),
                new LedgerEntryLine("1000", Money.Zero, Money.FromUnits(800m)));

            Assert.AreEqual(200000, ledger.TotalRevenue().Cents);
            Assert.AreEqual(80000, ledger.TotalExpenses().Cents);
            Assert.AreEqual(120000, ledger.NetIncome().Cents);
            Assert.IsTrue(ledger.IsBalanced());
            Assert.AreEqual(620000, ledger.GetBalance("1000").Cents);
        }
    }
}
