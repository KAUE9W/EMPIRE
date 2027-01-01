using System.Collections.Generic;
using NUnit.Framework;
using Empire.Sectors;

namespace Empire.Tests.EditMode
{
    public sealed class CatalogTests
    {
        [Test]
        public void EverySectorHasUniqueAndReachableCatalogEntries()
        {
            var sectors = new SectorRegistry();
            sectors.RegisterDefaults();
            Assert.AreEqual(7, sectors.All.Count);
            foreach (var module in sectors.All)
            {
                var attributes = new HashSet<string>();
                var jobs = new HashSet<string>();
                var orders = new HashSet<string>();
                var targets = new HashSet<string>();
                foreach (var attr in module.ProductAttributes)
                {
                    Assert.IsTrue(attributes.Add(attr.Id), attr.Id);
                    Assert.That(attr.DefaultValue, Is.InRange(attr.MinValue, attr.MaxValue), attr.Id);
                }
                foreach (var role in module.Roles)
                {
                    Assert.IsTrue(jobs.Add(role.Id), role.Id);
                    Assert.IsTrue(role.MinSalary.Cents > 0 && role.MinSalary <= role.MaxSalary, role.Id);
                }
                foreach (var inv in module.Investments)
                {
                    Assert.IsTrue(orders.Add(inv.Id), inv.Id);
                    Assert.IsTrue(inv.MinCost.Cents > 0 && inv.MinCost <= inv.MaxCost, inv.Id);
                    Assert.IsTrue(inv.MinDays > 0 && inv.MinDays <= inv.MaxDays, inv.Id);
                    Assert.That(inv.Risk, Is.InRange(0f, 1f), inv.Id);
                    Assert.IsNotEmpty(inv.AffectedAttributes, inv.Id);
                    Assert.IsNotEmpty(inv.RequiredRoles, inv.Id);
                    foreach (var job in inv.RequiredRoles)
                        Assert.IsTrue(jobs.Contains(job), inv.Id + " -> " + job);
                    targets.UnionWith(inv.AffectedAttributes);
                }
                CollectionAssert.AreEquivalent(attributes, targets, module.Descriptor.Name);
            }
        }

        [Test]
        public void GameStudio_PreservesOriginalAttributeOrderAndAddsSpecializations()
        {
            var sectors = new SectorRegistry();
            sectors.RegisterDefaults();
            var studio = sectors.Get(SectorId.GameDevelopment);
            string[] expected = {
                "gameplay", "graphics", "story", "performance", "content", "monetization", "retention", "polish",
                "stability", "originality", "audio", "animation", "ai", "physics", "ui", "multiplayer"
            };
            for (int i = 0; i < expected.Length; i++)
                Assert.AreEqual(expected[i], studio.ProductAttributes[i].Id);
            Assert.AreEqual("gd_game_designer", studio.Roles[0].Id);
            Assert.AreEqual("gd_gameplay", studio.Investments[0].Id);
        }
    }
}