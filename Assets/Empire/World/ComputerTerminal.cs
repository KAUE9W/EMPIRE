using UnityEngine;
using Empire.UI;

namespace Empire.World
{
    /// <summary>
    /// Terminal do computador no escritório. Interação abre/fecha o EmpireOS.
    /// </summary>
    public sealed class ComputerTerminal : MonoBehaviour
    {
        private SimpleFirstPersonController _player;
        private BoxCollider _area;
        public bool PlayerNear => _player != null && _area.bounds.Contains(_player.transform.position);
        private EmpireOSController _os;

        private void Start()
        {
            _area = GetComponent<BoxCollider>();
            _player = FindAnyObjectByType<SimpleFirstPersonController>();
            _os = FindAnyObjectByType<EmpireOSController>();
        }

        private void Update()
        {
            if (!PlayerNear) return;
            if (Input.GetKeyDown(KeyCode.E))
            {
                ToggleOs();
            }
        }

        private void ToggleOs()
        {
            var boot = GameBootstrap.Instance;
            if (boot == null || boot.MenuVisible) return;
            if (boot.InSetup) { boot.OpenSetup(); return; }
            if (_os == null) _os = FindAnyObjectByType<EmpireOSController>();
            if (_os != null) _os.SetOpen(!_os.transform.Find("EmpireOSCanvas").gameObject.activeSelf);
        }

        private void OnGUI()
        {
            if (!PlayerNear || GameBootstrap.Instance == null || GameBootstrap.Instance.MenuVisible || GameBootstrap.Instance.InSetup || (_os != null && _os.transform.Find("EmpireOSCanvas").gameObject.activeSelf)) return;
            const int width = 360;
            const int height = 40;
            var rect = new Rect((Screen.width - width) / 2f, Screen.height - 120f, width, height);
            GUI.Box(rect, "Pressione E para usar o computador (EmpireOS)");
        }
    }
}
