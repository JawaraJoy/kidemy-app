using System.Collections;
using EduGame;
using UnityEngine;
using UnityEngine.UI;

namespace Rush.Kidemy
{
    public sealed class DecemberDragQuest : QuestDragNDrop
    {
        [SerializeField] private QuestDragNDropZone m_Tray;
        [SerializeField] private GridLayoutGroup m_FitTrayToCards;

        protected override void Start()
        {
            base.Start();
            ArrangeTray();
        }

        protected override void ResetInternal()
        {
            if (!Data || m_Host == null) return;
            base.ResetInternal();
            ArrangeTray();
        }

        protected override void SubmitInternal(int star = 1)
        {
            var question = (SO_QuestDragNDrop)Data;
            m_Host.Submit(Check() == question.Items.Length ? c_MaxStar : 1);
        }

        protected override IEnumerator PlayChoiceVoices()
        {
            foreach (Transform card in m_Tray.transform)
            {
                if (!card.TryGetComponent(out QuestDragNDropItem item) || !item.ItemData.Audio)
                    continue;

                yield return new WaitForSeconds(0.15f);
                PlayClipInternal(item.ItemData.Audio);
                yield return new WaitWhile(() => m_AudioSource.isPlaying);
            }
        }

        private void ArrangeTray()
        {
            if (!m_Tray || !Data) return;
            if (m_FitTrayToCards && Data is SO_QuestDragNDrop question)
            {
                int count = question.Items.Length;
                float width = m_FitTrayToCards.padding.horizontal + count * m_FitTrayToCards.cellSize.x
                    + Mathf.Max(0, count - 1) * m_FitTrayToCards.spacing.x;
                ((RectTransform)m_FitTrayToCards.transform).SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
            }
            if (Data is OrderedTrayQuestion ordered)
            {
                var cards = m_Tray.GetComponentsInChildren<QuestDragNDropItem>(true);
                for (int index = 0; index < ordered.TrayOrder.Length; index++)
                {
                    int itemId = ordered.TrayOrder[index];
                    foreach (var card in cards)
                        if (card.ItemData.Id == itemId)
                        {
                            card.transform.SetSiblingIndex(index);
                            break;
                        }
                }
            }

            foreach (Transform card in m_Tray.transform)
                if (card.TryGetComponent(out QuestDragNDropItem item))
                {
                    item.RegisterZone();
                    item.SetContainerVisible(true);
                }

            m_Tray.RegisterItems();
        }
    }
}
