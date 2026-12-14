using EduGame;
using UnityEngine;

namespace Rush.Kidemy
{
    public sealed class CalmDownChoiceItem : QuestMultipleChoicesItem
    {
        private const float c_RejectFadeSeconds = 0.35f;
        private static readonly Color s_RejectTint = new Color(1f, 0.55f, 0.55f);

        [SerializeField] private AudioClip m_RejectSound;

        public RectTransform TutorialTarget => m_Image ? m_Image.rectTransform : Rect;

        public override void OnClick()
        {
            if (m_Choice == null || !Button || !Button.IsInteractable() || Host == null)
                return;

            if (m_Choice.IsAnswer)
            {
                base.OnClick();
                return;
            }

            if (m_Image)
            {
                m_Image.CrossFadeColor(s_RejectTint, 0f, true, false);
                m_Image.CrossFadeColor(Color.white, c_RejectFadeSeconds, true, false);
            }

            var audioSource = Host.AudioSource;
            if (audioSource && m_RejectSound)
                audioSource.PlayOneShot(m_RejectSound);
        }
    }
}
