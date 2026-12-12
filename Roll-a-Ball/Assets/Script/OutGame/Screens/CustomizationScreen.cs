namespace Roll_a_Ball.OutGame
{
    public sealed class CustomizationScreen : AtelierScreen
    {
        public enum ReturnDestination { StageSelect, Shop }

        public override void OnOpen(object arg)
        {
            OpenAtelier(true, arg is ReturnDestination destination && destination == ReturnDestination.Shop);
        }
    }
}
