namespace Capers.Interaction
{
    public interface IJourneyActions
    {
        void Primary();
        void Adjust(int step);
        void Select(int index);
        void Secondary();
        void ResetAction();
        void Finish();
    }
}
