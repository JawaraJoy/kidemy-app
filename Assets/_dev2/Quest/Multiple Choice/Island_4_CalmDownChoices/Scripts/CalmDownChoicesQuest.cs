using EduGame;

namespace Rush.Kidemy
{
    public sealed class CalmDownChoicesQuest : QuestMultipleChoices
    {
        public override void ShowTutorial()
        {
            var correctChoice = CorrectChoiceRect;
            if (correctChoice && correctChoice.TryGetComponent(out CalmDownChoiceItem item))
                Host.ShowTutorial(item.TutorialTarget);
            else
                base.ShowTutorial();
        }
    }
}
