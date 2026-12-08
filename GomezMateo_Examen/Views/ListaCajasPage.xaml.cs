using GomezMateo_Examen.Models;
namespace GomezMateo_Examen.Views;

public partial class ListaCajasPage : ContentPage
{
    public ListaCajasPage() => InitializeComponent();

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        Lista.ItemsSource = await App.Db.Cajas();
    }

    async void Nueva(object? s, EventArgs e) => await Navigation.PushAsync(new CajaPage(new Caja()));
    async void Reporte(object? s, EventArgs e) => await Navigation.PushAsync(new RechazosPage());

    async void Elegir(object? s, SelectionChangedEventArgs e)
    {
        if (e.CurrentSelection.FirstOrDefault() is not Caja c) return;
        Lista.SelectedItem = null;
        await Navigation.PushAsync(new CajaPage(c));
    }
}