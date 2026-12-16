using CustosMotorista.App.Views;

namespace MauiApp1
{
    public partial class App : Application
    {
        private readonly CustosPage _custosPage;

        public App(CustosPage custosPage)
        {
            InitializeComponent();
            _custosPage = custosPage;
        }

        protected override Window CreateWindow(IActivationState? activationState)
        {
            return new Window(new NavigationPage(_custosPage));
        }
    }
}
