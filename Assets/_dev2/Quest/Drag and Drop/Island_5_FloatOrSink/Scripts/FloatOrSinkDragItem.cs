using EduGame;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Rush.Kidemy
{
    public sealed class FloatOrSinkDragItem : QuestDragNDropItem, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        [SerializeField] private GameObject m_DragHalo;
        [SerializeField] private AudioClip m_PickupSound;
        [SerializeField] private AudioClip m_HoverSound;
        [SerializeField] private bool m_HighlightAvailableTargets;

        private Vector2 m_ItemSize;
        private int? m_DragPointer;
        private FloatOrSinkDropTarget m_HoveredTarget;
        private FloatOrSinkDropTarget[] m_AvailableTargets;

        protected override void Awake()
        {
            base.Awake();
            m_ItemSize = Rect.sizeDelta;
        }

        void IBeginDragHandler.OnBeginDrag(PointerEventData eventData)
        {
            if (m_DragPointer.HasValue)
                return;

            m_DragPointer = eventData.pointerId;
            if (m_HighlightAvailableTargets && m_Quest)
            {
                m_AvailableTargets = m_Quest.GetComponentsInChildren<FloatOrSinkDropTarget>();
                foreach (var target in m_AvailableTargets)
                    target.SetAvailable(true);
            }
            base.OnBeginDrag(eventData);
            Rect.sizeDelta = m_ItemSize;
            m_DragHalo.SetActive(true);
            PlayFeedback(m_PickupSound);
        }

        void IDragHandler.OnDrag(PointerEventData eventData)
        {
            if (m_DragPointer != eventData.pointerId)
                return;

            base.OnDrag(eventData);

            var hitObject = eventData.pointerCurrentRaycast.gameObject;
            var target = hitObject ? hitObject.GetComponentInParent<FloatOrSinkDropTarget>() : null;
            if (target == m_HoveredTarget)
                return;

            SetHoveredTarget(target);
            if (target)
                PlayFeedback(m_HoverSound);
        }

        void IEndDragHandler.OnEndDrag(PointerEventData eventData)
        {
            if (m_DragPointer != eventData.pointerId)
                return;

            base.OnEndDrag(eventData);
            if (OriginalZone && !OriginalZone.Slot)
            {
                Rect.anchorMin = Rect.anchorMax = Rect.pivot = Vector2.one * 0.5f;
                Rect.anchoredPosition = Vector2.zero;
                Rect.sizeDelta = m_ItemSize;
            }
            ClearDragFeedback();
        }

        private void OnDisable()
        {
            ClearDragFeedback();
        }

        private void ClearDragFeedback()
        {
            m_DragPointer = null;
            m_DragHalo.SetActive(false);
            SetHoveredTarget(null);
            if (m_AvailableTargets == null)
                return;

            foreach (var target in m_AvailableTargets)
                if (target)
                    target.SetAvailable(false);
            m_AvailableTargets = null;
        }

        private void SetHoveredTarget(FloatOrSinkDropTarget target)
        {
            if (m_HoveredTarget)
                m_HoveredTarget.SetHovered(false);

            m_HoveredTarget = target;
            if (m_HoveredTarget)
                m_HoveredTarget.SetHovered(true);
        }

        private void PlayFeedback(AudioClip clip)
        {
            var source = Host?.AudioSource;
            if (clip && source)
                source.PlayOneShot(clip);
        }
    }
}
