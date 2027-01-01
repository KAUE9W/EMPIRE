using UnityEngine;
using Empire.UI;

namespace Empire.World
{
    /// <summary>
    /// Controlador FPS simples (legacy input) para o escritório 3D.
    /// </summary>
    public sealed class SimpleFirstPersonController : MonoBehaviour
    {
        [SerializeField] private float moveSpeed = 4.0f;
        [SerializeField] private float lookSensitivity = 2.0f;
        [SerializeField] private float gravity = -9.81f;

        private CharacterController _cc;
        private Transform _camera;
        private float _pitch;
        private float _verticalVelocity;
        private EmpireOSController _os;

        public void Initialize(Transform cameraTransform)
        {
            _camera = cameraTransform;
        }

        private void Awake()
        {
            _cc = GetComponent<CharacterController>();
        }

        private void Start()
        {
            _os = FindAnyObjectByType<EmpireOSController>();
        }

        private bool _freePointer;

        private void Update()
        {
            if (_cc == null || _camera == null) return;
            var game = GameBootstrap.Instance;
            bool blocked = (game != null && game.MenuVisible) || IsOsOpen();
            if (!blocked && (Input.GetKeyDown(KeyCode.LeftControl) || Input.GetKeyDown(KeyCode.RightControl)))
                _freePointer = !_freePointer;

            bool free = blocked || _freePointer;
            CursorLockMode desired = free ? CursorLockMode.None : CursorLockMode.Locked;
            bool changed = Cursor.lockState != desired;
            if (changed) Cursor.lockState = desired;
            Cursor.visible = free;
            if (blocked) return;

            if (!free && !changed)
            {
                float mouseX = Input.GetAxis("Mouse X") * lookSensitivity;
                float mouseY = Input.GetAxis("Mouse Y") * lookSensitivity;
                transform.Rotate(Vector3.up * mouseX);
                _pitch = Mathf.Clamp(_pitch - mouseY, -80f, 80f);
                _camera.localEulerAngles = new Vector3(_pitch, 0f, 0f);
            }

            float h = Input.GetAxisRaw("Horizontal");
            float v = Input.GetAxisRaw("Vertical");
            Vector3 move = (transform.right * h + transform.forward * v);
            if (move.sqrMagnitude > 1f) move.Normalize();

            if (_cc.isGrounded && _verticalVelocity < 0f) _verticalVelocity = -1f;
            _verticalVelocity += gravity * Time.deltaTime;

            bool running = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
            float speed = running ? moveSpeed * 1.6f : moveSpeed;
            Vector3 velocity = move * speed + Vector3.up * _verticalVelocity;
            _cc.Move(velocity * Time.deltaTime);
        }

        private bool IsOsOpen()
        {
            if (_os == null) _os = FindAnyObjectByType<EmpireOSController>();
            if (_os == null) return false;
            Transform t = _os.transform.Find("EmpireOSCanvas");
            return t != null && t.gameObject.activeSelf;
        }
    }
}
