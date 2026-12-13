using System;
using UnityEngine;

namespace PereNoelDash
{
    /// <summary>
    /// Entrées unifiées : swipe tactile, drag souris, clavier (flèches / ZQSD-WASD,
    /// Espace = saut, E = capacité, P/Échap = pause, double-tap = capacité).
    /// Le swipe est émis dès le franchissement du seuil (pas à la relâche) et le
    /// point de départ est réinitialisé : les swipes enchaînés pendant une
    /// animation (saut, changement de voie) sont donc acceptés.
    /// Aucune dépendance aux autres managers sauf GameManager pour gater le
    /// double-tap (évite de déclencher la capacité en touchant l'UI des menus).
    /// </summary>
    public class InputManager : MonoBehaviour
    {
        public static InputManager Instance { get; private set; }

        public event Action OnSwipeLeft;
        public event Action OnSwipeRight;
        public event Action OnSwipeUp;
        public event Action OnSwipeDown;
        public event Action OnAbilityPressed;
        public event Action OnPausePressed;

        /// <summary>Peut être coupé par l'UI (ex. modale ouverte).</summary>
        public bool InputEnabled = true;

        // Seuil de swipe : proportionnel à l'écran, borné pour rester robuste
        // sur très petits / très grands écrans.
        private float SwipeThresholdPx
        {
            get { return Mathf.Clamp(Screen.height * 0.055f, 42f, 110f); }
        }

        private const float DominantAxisRatio = 1.15f; // évite les diagonales ambiguës
        private const float TapMaxDuration = 0.28f;
        private const float DoubleTapWindow = 0.38f;

        // État du geste en cours (tactile ou souris, un seul à la fois).
        private bool _gestureActive;
        private int _gestureTouchId = -1; // -1 = souris
        private Vector2 _gestureStart;
        private float _gestureStartTime;
        private bool _gestureSwiped;
        private float _lastTapTime = -10f;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            if (!InputEnabled) { _gestureActive = false; return; }
            ReadKeyboard();
            ReadTouch();
            ReadMouse();
        }

        private void ReadKeyboard()
        {
            if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.Q))
                Emit(OnSwipeLeft);
            else if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D))
                Emit(OnSwipeRight);
            else if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W) ||
                     Input.GetKeyDown(KeyCode.Z) || Input.GetKeyDown(KeyCode.Space))
                Emit(OnSwipeUp);
            else if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S))
                Emit(OnSwipeDown);

            if (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.LeftShift))
                Emit(OnAbilityPressed);
            if (Input.GetKeyDown(KeyCode.P) || Input.GetKeyDown(KeyCode.Escape))
                Emit(OnPausePressed);
        }

        private void ReadTouch()
        {
            if (Input.touchCount == 0) return;
            Touch touch = Input.GetTouch(0);

            switch (touch.phase)
            {
                case TouchPhase.Began:
                    BeginGesture(touch.fingerId, touch.position);
                    break;
                case TouchPhase.Moved:
                case TouchPhase.Stationary:
                    if (_gestureActive && _gestureTouchId == touch.fingerId)
                        UpdateGesture(touch.position);
                    break;
                case TouchPhase.Ended:
                case TouchPhase.Canceled:
                    if (_gestureActive && _gestureTouchId == touch.fingerId)
                        EndGesture(touch.position, touch.phase == TouchPhase.Ended);
                    break;
            }
        }

        private void ReadMouse()
        {
            // La souris ne prend le relais que si aucun doigt n'est posé.
            if (Input.touchCount > 0) return;

            if (Input.GetMouseButtonDown(0))
                BeginGesture(-1, Input.mousePosition);
            else if (_gestureActive && _gestureTouchId == -1 && Input.GetMouseButton(0))
                UpdateGesture(Input.mousePosition);
            else if (_gestureActive && _gestureTouchId == -1 && Input.GetMouseButtonUp(0))
                EndGesture(Input.mousePosition, true);
        }

        private void BeginGesture(int touchId, Vector2 position)
        {
            _gestureActive = true;
            _gestureTouchId = touchId;
            _gestureStart = position;
            _gestureStartTime = Time.unscaledTime;
            _gestureSwiped = false;
        }

        private void UpdateGesture(Vector2 position)
        {
            Vector2 delta = position - _gestureStart;
            float threshold = SwipeThresholdPx;
            if (delta.magnitude < threshold) return;

            float absX = Mathf.Abs(delta.x);
            float absY = Mathf.Abs(delta.y);

            if (absX > absY * DominantAxisRatio)
                Emit(delta.x > 0f ? OnSwipeRight : OnSwipeLeft);
            else if (absY > absX * DominantAxisRatio)
                Emit(delta.y > 0f ? OnSwipeUp : OnSwipeDown);
            else
                return; // diagonale ambiguë : on attend un axe dominant

            _gestureSwiped = true;
            // Réarme depuis la position courante : un second swipe dans le même
            // geste (ex. gauche puis haut) est reconnu immédiatement.
            _gestureStart = position;
        }

        private void EndGesture(Vector2 position, bool completed)
        {
            _gestureActive = false;
            if (!completed || _gestureSwiped) return;

            float duration = Time.unscaledTime - _gestureStartTime;
            float moved = Vector2.Distance(position, _gestureStart);
            if (duration > TapMaxDuration || moved > SwipeThresholdPx * 0.6f) return;

            // Tap simple : rien (les boutons UI gèrent leurs clics).
            // Double-tap pendant la course : capacité spéciale.
            float now = Time.unscaledTime;
            if (now - _lastTapTime <= DoubleTapWindow)
            {
                _lastTapTime = -10f;
                if (GameManager.Instance == null || GameManager.Instance.State == GameState.Playing)
                    Emit(OnAbilityPressed);
            }
            else
            {
                _lastTapTime = now;
            }
        }

        private static void Emit(Action handler)
        {
            if (handler != null) handler.Invoke();
        }
    }
}
