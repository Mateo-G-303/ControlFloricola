using GomezMateo_Examen.Models;
namespace GomezMateo_Examen.Views;

public partial class CajaPage : ContentPage
{
    Caja caja;

    public CajaPage(Caja c)
    {
        InitializeComponent();
        caja = c;
        Tipo.ItemsSource = new[] { "QB", "HB" };
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await Cargar();
    }

    async Task Cargar()
    {
        if (caja.Id != 0) caja = await App.Db.Caja(caja.Id);
        Cliente.Text = caja.Cliente;
        Codigo.Text = caja.CodigoEtiqueta;
        Tipo.SelectedItem = caja.TipoCaja;
        var lista = await App.Db.Bonches(caja.Id);
        Lista.ItemsSource = lista;
        var ok = lista.Where(b => !b.Rechazado).ToList();
        Resumen.Text = $"Bonches: {ok.Count}/{caja.Capacidad} · Tallos: {ok.Sum(b => b.Tallos)}\n" +
            $"Variedades: {string.Join(", ", ok.Select(b => b.VariedadNombre).Distinct())}\n" +
            $"Rechazados: {lista.Count - ok.Count}" +
            (caja.MotivoReapertura == "" ? "" : $"\nReapertura: {caja.MotivoReapertura}");
        Datos.IsEnabled = !caja.Cerrada;
        BtnAgregar.IsEnabled = caja.Id != 0 && !caja.Cerrada;
        BtnEstado.IsEnabled = caja.Id != 0;
        BtnEstado.Text = caja.Cerrada ? "Reabrir caja" : "Cerrar caja";
    }

    async Task Intentar(Func<Task> accion)
    {
        try { await accion(); }
        catch (InvalidOperationException ex) { await DisplayAlert("Aviso", ex.Message, "OK"); }
        await Cargar();
    }

    async void Guardar(object? s, EventArgs e)
    {
        var nueva = new Caja
        {
            Id = caja.Id,
            MotivoReapertura = caja.MotivoReapertura,
            Cliente = Cliente.Text?.Trim() ?? "",
            CodigoEtiqueta = Codigo.Text?.Trim() ?? "",
            TipoCaja = (string)Tipo.SelectedItem
        };
        try
        {
            await App.Db.GuardarCaja(nueva);
            caja = nueva;
            await Cargar();
        }
        catch (InvalidOperationException ex) { await DisplayAlert("Aviso", ex.Message, "OK"); }
    }

    async void CambiarEstado(object? s, EventArgs e)
    {
        if (!caja.Cerrada) { await Intentar(() => App.Db.Cerrar(caja.Id)); return; }
        var motivo = await DisplayPromptAsync("Reabrir", "Motivo (obligatorio):");
        if (motivo != null) await Intentar(() => App.Db.Reabrir(caja.Id, motivo));
    }

    async void Agregar(object? s, EventArgs e) =>
        await Navigation.PushAsync(new BonchePage(new Bonche { CajaId = caja.Id }));

    async void Elegir(object? s, SelectionChangedEventArgs e)
    {
        if (e.CurrentSelection.FirstOrDefault() is not Bonche b) return;
        Lista.SelectedItem = null;
        if (!caja.Cerrada) await Navigation.PushAsync(new BonchePage(b));
    }
}