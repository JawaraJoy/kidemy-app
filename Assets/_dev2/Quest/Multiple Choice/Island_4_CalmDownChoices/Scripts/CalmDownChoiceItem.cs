using System.Collections;
using EduGame;
using UnityEngine;

namespace Rush.Kidemy
{
    public sealed class CalmDownChoiceItem : QuestMultipleChoicesItem
    {
        private const float c_RejectFadeSeconds = 0.35f;
        private const float c_WrongIndicatorSeconds = 1f;
        private static readonly Color s_RejectTint = new Color(1f, 0.55f, 0.55f);

        [SerializeField] private AudioClip m_RejectSound;
        [SerializeField] private AudioClip m_RetryVoice;
        private float m_RetryVoiceEnds;
        private Coroutine m_WrongIndicator;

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

            if (m_Wrong)
            {
                ClearWrongIndicator();
                m_Wrong.SetActive(true);
                m_WrongIndicator = StartCoroutine(HideWrongIndicator());
            }

            if (m_RetryVoice)
            {
                if (Time.unscaledTime >= m_RetryVoiceEnds)
                {
                    m_Quest.PlayQuestionVoice(m_RetryVoice);
                    m_RetryVoiceEnds = Time.unscaledTime + m_RetryVoice.length;
                }
            }
            else if (Host.AudioSource && m_RejectSound)
                Host.AudioSource.PlayOneShot(m_RejectSound);
        }

        private IEnumerator HideWrongIndicator()
        {
            yield return new WaitForSecondsRealtime(c_WrongIndicatorSeconds);
            m_Wrong.SetActive(false);
            m_WrongIndicator = null;
        }

        protected override void DisableInternal()
        {
            ClearWrongIndicator();
            base.DisableInternal();
        }

        protected override void ResetInternal()
        {
            m_RetryVoiceEnds = 0f;
            ClearWrongIndicator();
            base.ResetInternal();
        }

        private void OnDisable() => ClearWrongIndicator();

        private void ClearWrongIndicator()
        {
            if (m_WrongIndicator != null)
            {
                StopCoroutine(m_WrongIndicator);
                m_WrongIndicator = null;
            }

            if (m_Wrong)
                m_Wrong.SetActive(false);
        }
    }
}
