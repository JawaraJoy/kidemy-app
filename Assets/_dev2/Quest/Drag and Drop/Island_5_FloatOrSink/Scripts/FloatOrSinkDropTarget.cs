using UnityEngine;
using UnityEngine.UI;

namespace Rush.Kidemy
{
    public sealed class FloatOrSinkDropTarget : MonoBehaviour
    {
        [SerializeField] private Image m_Surface;
        [SerializeField] private Image m_Border;
        [SerializeField] private Color m_HoverSurfaceColor;
        [SerializeField] private Color m_HoverBorderColor;

        private Color m_SurfaceColor;
        private Color m_BorderColor;
        private bool m_Available;

        private void Awake()
        {
            m_SurfaceColor = m_Surface.color;
            m_BorderColor = m_Border.color;
        }

        public void SetHovered(bool hovered)
        {
            float strength = hovered ? 1f : m_Available ? 0.55f : 0f;
            m_Surface.color = Color.Lerp(m_SurfaceColor, m_HoverSurfaceColor, strength);
            m_Border.color = Color.Lerp(m_BorderColor, m_HoverBorderColor, strength);
        }

        public void SetAvailable(bool available)
        {
            m_Available = available;
            SetHovered(false);
        }
    }
}
