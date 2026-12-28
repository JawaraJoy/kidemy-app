using EduGame;
using UnityEngine;

namespace Rush.Kidemy
{
    public sealed class OrderedTrayQuestion : SO_QuestDragNDrop
    {
        [SerializeField] private int[] m_TrayOrder;

        public int[] TrayOrder => m_TrayOrder;
    }
}
