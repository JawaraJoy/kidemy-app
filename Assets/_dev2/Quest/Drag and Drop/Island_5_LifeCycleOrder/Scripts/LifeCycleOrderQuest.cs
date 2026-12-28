using EduGame;
using TMPro;
using UnityEngine;

namespace Rush.Kidemy
{
    public sealed class LifeCycleOrderQuest : QuestDragNDrop
    {
        [SerializeField] private QuestDragNDropZone m_CardTray;
        [SerializeField] private TMP_Text m_Topic;

        protected override void Start()
        {
            base.Start();

            m_Topic.text = Data.Title;

            // A shuffle can produce the solution. Rotate the cards if that happens.
            Transform tray = m_CardTray.transform;
            if (tray.childCount == 3 &&
                tray.GetChild(0).GetComponent<QuestDragNDropItem>().ItemData.Id == 0 &&
                tray.GetChild(1).GetComponent<QuestDragNDropItem>().ItemData.Id == 1)
            {
                tray.GetChild(0).SetAsLastSibling();
            }

            m_CardTray.RegisterItems();
        }

        protected override void ResetInternal()
        {
            if (!Data || !m_CardTray)
                return;

            base.ResetInternal();

            foreach (Transform card in m_CardTray.transform)
            {
                if (card.TryGetComponent(out QuestDragNDropItem item))
                {
                    item.RegisterZone();
                    item.SetContainerVisible(true);
                }
            }

            m_CardTray.RegisterItems();
        }
    }
}
