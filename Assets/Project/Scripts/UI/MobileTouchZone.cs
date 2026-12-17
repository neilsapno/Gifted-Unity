using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Gifted
{
    public enum MobileTouchZoneMode
    {
        GameplayThrow,
        TriggerCallback
    }

    /// <summary>
    /// Zero-overdraw uGUI raycast zone anchored to the right half of the screen.
    /// Captures touch, mouse, and pen taps/holds without interfering with buttons layered above it.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public class MobileTouchZone : UnityEngine.UI.Graphic, IPointerDownHandler, IPointerUpHandler
    {
        [SerializeField] private MobileTouchZoneMode mode = MobileTouchZoneMode.GameplayThrow;

        private const int NoPointer = int.MinValue;
        private int _activePointerId = NoPointer;

        public MobileTouchZoneMode Mode
        {
            get => mode;
            set => mode = value;
        }

        public event Action OnTapped;

        protected override void Awake()
        {
            base.Awake();
            raycastTarget = true;
            color = new Color(0f, 0f, 0f, 0f);
        }

        public override void SetMaterialDirty() { }
        public override void SetVerticesDirty() { }

        protected override void OnPopulateMesh(UnityEngine.UI.VertexHelper vh)
        {
            vh.Clear();
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            CancelActivePointer();
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (eventData == null) return;
            if (_activePointerId != NoPointer) return;

            _activePointerId = eventData.pointerId;

            if (mode == MobileTouchZoneMode.GameplayThrow)
            {
                SleighController.Instance?.NotifyTouchThrowDown();
            }
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData == null || eventData.pointerId != _activePointerId) return;

            _activePointerId = NoPointer;

            if (mode == MobileTouchZoneMode.GameplayThrow)
            {
                SleighController.Instance?.NotifyTouchThrowUp();
            }
            else if (mode == MobileTouchZoneMode.TriggerCallback)
            {
                OnTapped?.Invoke();
            }
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus)
            {
                CancelActivePointer();
            }
        }

        private void CancelActivePointer()
        {
            if (_activePointerId == NoPointer) return;
            _activePointerId = NoPointer;

            if (mode == MobileTouchZoneMode.GameplayThrow)
            {
                SleighController.Instance?.NotifyTouchThrowCancel();
            }
        }
    }
}
