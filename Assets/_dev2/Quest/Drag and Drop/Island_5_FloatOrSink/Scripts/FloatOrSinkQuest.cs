using System.Collections;
using EduGame;
using UnityEngine;

namespace Rush.Kidemy
{
    public sealed class FloatOrSinkQuest : QuestDragNDrop
    {
        private static readonly WaitForSeconds s_ChoiceGap = new WaitForSeconds(0.15f);

        protected override IEnumerator PlayChoiceVoices()
        {
            if (!(Data is SO_QuestDragNDrop questData))
                yield break;

            foreach (var group in questData.Groups)
            {
                var clip = group.Label.Audio;
                if (!clip)
                    continue;

                yield return s_ChoiceGap;
                PlayClipInternal(clip);
                yield return new WaitWhile(() => m_AudioSource.isPlaying);
            }
        }
    }
}
