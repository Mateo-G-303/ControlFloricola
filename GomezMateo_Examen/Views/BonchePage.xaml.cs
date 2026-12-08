using GomezMateo_Examen.Models;
namespace GomezMateo_Examen.Views;

public partial class BonchePage : ContentPage
{
    readonly Bonche bonche;

    public BonchePage(Bonche b)
    {
        InitializeComponent();
        bonche = b;
        Causa.ItemsSource = new[] { "Botrytis", "Tallo torcido", "Maltrato", "Plaga", "Botón abierto" };
        Bloque.Text = b.Bloque;
        Cosechador.Text = b.Cosechador;
        Longitud.Text = b.LongitudCm == 0 ? "" : b.LongitudCm.ToString();
        Rechazado.IsToggled = b.Rechazado;
        Causa.SelectedItem = b.CausaRechazo;
        BtnEliminar.IsVisible = b.Id != 0;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (Variedades.ItemsSource != null) return;
        var lista = await App.Db.Variedades();
        Variedades.ItemsSource = lista;
        Variedades.SelectedItem = lista.FirstOrDefault(v => v.Id == bonche.VariedadId);
    }

    void CalcularTallos(object? s, TextChangedEventArgs e) =>
        Tallos.Text = int.TryParse(e.NewTextValue, out var cm) ? $"Tallos: {(cm >= 80 ? 20 : 25)}" : "";

    async void Guardar(object? s, EventArgs e)
    {
        if (Variedades.SelectedItem is not Variedad v || !int.TryParse(Longitud.Text, out var cm))
        {
            await DisplayAlert("Aviso", "Elige la variedad y escribe una longitud válida.", "OK");
            return;
        }
        var nuevo = new Bonche
        {
            Id = bonche.Id,
            CajaId = bonche.CajaId,
            VariedadId = v.Id,
            LongitudCm = cm,
            Bloque = Bloque.Text?.Trim() ?? "",
            Cosechador = Cosechador.Text?.Trim() ?? "",
            Rechazado = Rechazado.IsToggled,
            CausaRechazo = Causa.SelectedItem as string ?? ""
        };
        try
        {
            await App.Db.GuardarBonche(nuevo);
            await Navigation.PopAsync();
        }
        catch (InvalidOperationException ex) { await DisplayAlert("Aviso", ex.Message, "OK"); }
    }

    async void Eliminar(object? s, EventArgs e)
    {
        if (!await DisplayAlert("Eliminar", "¿Eliminar este bonche?", "Sí", "No")) return;
        await App.Db.EliminarBonche(bonche);
        await Navigation.PopAsync();
    }
}