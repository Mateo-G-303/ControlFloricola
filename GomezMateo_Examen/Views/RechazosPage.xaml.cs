namespace GomezMateo_Examen.Views;

public partial class RechazosPage : ContentPage
{
    public RechazosPage() => InitializeComponent();

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        var r = await App.Db.Rechazos();
        Lista.ItemsSource = r;
        Resumen.Text = $"Total rechazados: {r.Count}\n" +
            string.Join("\n", r.GroupBy(b => b.CausaRechazo).Select(g => $"{g.Key}: {g.Count()}"));
    }
}