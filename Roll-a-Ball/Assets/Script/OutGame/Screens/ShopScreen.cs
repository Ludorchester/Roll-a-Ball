namespace Roll_a_Ball.OutGame
{
    public sealed class ShopScreen : AtelierScreen
    {
        public override void OnOpen(object arg) => OpenAtelier(false, false, arg as string);
    }
}
