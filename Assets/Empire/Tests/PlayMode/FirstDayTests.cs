using System.Collections;
using System.IO;
using System.Reflection;
using Empire.Persistence;
using Empire.Sectors;
using Empire.UI;
using Empire.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Empire.Tests
{
    public class FirstDayTests
    {
        [UnityTest]
        public IEnumerator Terminal_FoundSaveAndReload()
        {
            yield return null;
            var game = GameBootstrap.Instance;
            Assert.NotNull(game);
            Assert.IsTrue(game.InSetup);
            Assert.IsTrue(game.Clock.IsPaused);
            var terminal = Object.FindAnyObjectByType<ComputerTerminal>();
            var player = Object.FindAnyObjectByType<SimpleFirstPersonController>();
            Assert.NotNull(terminal);
            Assert.NotNull(player);
            var flags = BindingFlags.NonPublic | BindingFlags.Instance;
            player.GetComponent<CharacterController>().Move(Vector3.forward * 2.6f);
            yield return new WaitForFixedUpdate();
            yield return null;
            Assert.IsTrue(terminal.PlayerNear, player.transform.position.ToString());
            typeof(ComputerTerminal).GetMethod("ToggleOs", flags).Invoke(terminal, null);
            Assert.IsTrue(game.MenuVisible);
            typeof(GameBootstrap).GetField("_founder",flags).SetValue(game,"Eva");
            typeof(GameBootstrap).GetField("_company",flags).SetValue(game,"Aurora");
            var sector = game.Sectors.Get(SectorId.ArtificialIntelligence).Descriptor;
            typeof(GameBootstrap).GetMethod("Found",flags).Invoke(game,new object[]{sector,1000000m,800000m});
            yield return null;
            var os = Object.FindAnyObjectByType<EmpireOSController>();
            Assert.IsTrue(os.transform.Find("EmpireOSCanvas").gameObject.activeInHierarchy);
            var show = typeof(EmpireOSController).GetMethod("ShowPage",flags);
            for (int index = 0; index < 7; index++)
            {
                show.Invoke(os,new object[]{index});
                yield return null;
            }
            Assert.AreEqual(8, game.Simulation.Companies.Count);
            Assert.AreEqual(0, game.GetPlayerProducts().Count);
            Assert.AreEqual(800000m,game.PlayerCompany.CashOnHand.ToUnits());
            string slot = "test_" + System.Guid.NewGuid().ToString("N");
            try
            {
                game.QuickSave(slot);
                game.Career.PlayerName = "Alterado";
                game.QuickLoad(slot);
                Assert.AreEqual("Eva",game.Career.PlayerName,game.LastSaveMessage);
                Assert.AreEqual("Aurora",game.PlayerCompany.Name);
                Assert.AreEqual(20000000L,game.Career.PersonalCashCents);
                game.OpenStudio();
                Assert.IsTrue(game.MenuVisible);
                yield return null;
            }
            finally
            {
                File.Delete(SaveService.SlotPath(slot));
            }
        }
    }
}
