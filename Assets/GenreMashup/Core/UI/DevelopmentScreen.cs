namespace GenreMashup.Core
{
    public sealed class DevelopmentScreen : ScreenView
    {
        protected override void Start()
        {
            base.Start();
            var card = Modal(gameObject.scene.name);
            Ui.Place(Ui.Text(card, "Режим в разработке", 62, Ui.Paper).rectTransform, .08f, .33f, .92f, .77f);
            Ui.ButtonAt(card, "В каталог", () => App.Menu(false), .20f, .10f, .80f, .25f, Ui.Gold);
        }

        protected override void OnLayout() { }
    }
}
