#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
using System;
using System.Collections;
using Empire.Sectors;
using UnityEngine;

namespace Empire.World
{
    public sealed partial class GameBootstrap
    {
        // Opt-in smoke run in the Windows player. Never read or write career slots.
        private IEnumerator Start()
        {
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-empireSmoke") < 0) yield break;
            Application.runInBackground = true;
            yield return new WaitForSecondsRealtime(2);
            yield return Capture("Office");
            OpenSetup();
            _founder = "Ana Silva";
            _company = "Aurora";
            yield return Capture("Career");
            Found(Sectors.Get(SectorId.ArtificialIntelligence).Descriptor, 1000000m, 800000m);
            Clock.Pause();
            var product = Simulation.CreateProduct(PlayerCompany, "Aurora Atlas", "1.0");
            Simulation.LaunchProduct(product, Core.Money.FromUnits(49m), Clock.CurrentDate);
            for (int i=0; i<6; i++)
            {
                Clock.SetDate(Clock.CurrentDate.AddMonths(1));
                Simulation.ProcessMonth(Clock.CurrentDate);
            }
            yield return Capture("EmpireOS");
            var os = FindAnyObjectByType<UI.EmpireOSController>();
            foreach (var page in new int[]{1,2,5,6,0})
            {
                os.PreviewPage(page);
                if (page != 0) yield return Capture("Page" + page);
            }
            OpenStudio();
            yield return Capture("Studio");
            Debug.Log("[EMPIRE] Smoke complete");
            Application.Quit();
        }

        private static IEnumerator Capture(string name)
        {
            yield return new WaitForSecondsRealtime(.5f);
            yield return new WaitForEndOfFrame();
            var cam = FindAnyObjectByType<SimpleFirstPersonController>().GetComponentInChildren<Camera>();
            var canvas = FindAnyObjectByType<UI.EmpireOSController>().GetComponentInChildren<Canvas>();
            var target = RenderTexture.GetTemporary(1440,900,24,RenderTextureFormat.ARGB32);
            cam.targetTexture = target;
            if (canvas != null)
            {
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = cam;
                canvas.planeDistance = .15f;
                Canvas.ForceUpdateCanvases();
            }
            yield return null;
            yield return new WaitForEndOfFrame();
            Canvas.ForceUpdateCanvases();
            var request = new UnityEngine.Rendering.RenderPipeline.StandardRequest { destination = target };
            UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(cam,request);
            var previous = RenderTexture.active;
            RenderTexture.active = target;
            var screen = new Texture2D(target.width,target.height,TextureFormat.RGB24,false);
            screen.ReadPixels(new Rect(0,0,target.width,target.height),0,0);
            screen.Apply();
            RenderTexture.active = previous;
            cam.targetTexture = null;
            if (canvas != null) canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            RenderTexture.ReleaseTemporary(target);
            if (name == "Career" || name == "Studio")
            {
                Destroy(screen);
                yield break;
            }
            System.IO.File.WriteAllBytes("Empire-" + name + ".png", screen.EncodeToPNG());
            Destroy(screen);
        }
    }
}
namespace Empire.UI
{
    public sealed partial class EmpireOSController
    {
        internal void PreviewPage(int index) => ShowPage(index);
    }
}
#endif
