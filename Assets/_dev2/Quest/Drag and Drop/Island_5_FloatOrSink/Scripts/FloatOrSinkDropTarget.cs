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

        private void Awake()
        {
            m_SurfaceColor = m_Surface.color;
            m_BorderColor = m_Border.color;
        }

        public void SetHovered(bool hovered)
        {
            m_Surface.color = hovered ? m_HoverSurfaceColor : m_SurfaceColor;
            m_Border.color = hovered ? m_HoverBorderColor : m_BorderColor;
        }
    }
}
