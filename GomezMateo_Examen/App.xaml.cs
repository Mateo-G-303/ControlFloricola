namespace GomezMateo_Examen;

public partial class App : Application
{
    public static readonly Data.BaseDatos Db = new();
    public App() => InitializeComponent();
    protected override Window CreateWindow(IActivationState? s) =>
        new(new NavigationPage(new Views.ListaCajasPage()));
}