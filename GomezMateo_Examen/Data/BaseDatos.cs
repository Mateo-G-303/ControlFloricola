using Dapper;
using Microsoft.Data.Sqlite;
using GomezMateo_Examen.Models;
namespace GomezMateo_Examen.Data;

public class BaseDatos
{
    readonly string cadena =
        $"Data Source={Path.Combine(FileSystem.AppDataDirectory, "finca.db3")}";
    Task? inicio;
    Task Init() => inicio ??= Crear();
    SqliteConnection Abrir() => new(cadena);

    async Task Crear()
    {
        using var db = Abrir();
        await db.ExecuteAsync("""
            CREATE TABLE IF NOT EXISTS Variedad(
                Id INTEGER PRIMARY KEY AUTOINCREMENT, Nombre TEXT NOT NULL, Color TEXT NOT NULL,
                LongitudMinCm INTEGER NOT NULL, LongitudMaxCm INTEGER NOT NULL);
            CREATE TABLE IF NOT EXISTS Caja(
                Id INTEGER PRIMARY KEY AUTOINCREMENT, Cliente TEXT NOT NULL, TipoCaja TEXT NOT NULL,
                CodigoEtiqueta TEXT NOT NULL UNIQUE, Estado TEXT NOT NULL, FechaCierre TEXT,
                MotivoReapertura TEXT NOT NULL);
            CREATE TABLE IF NOT EXISTS Bonche(
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                CajaId INTEGER NOT NULL REFERENCES Caja(Id),
                VariedadId INTEGER NOT NULL REFERENCES Variedad(Id),
                Bloque TEXT NOT NULL, Cosechador TEXT NOT NULL, Tallos INTEGER NOT NULL,
                LongitudCm INTEGER NOT NULL, Rechazado INTEGER NOT NULL, CausaRechazo TEXT NOT NULL);

            INSERT INTO Variedad(Nombre, Color, LongitudMinCm, LongitudMaxCm)
            SELECT * FROM (VALUES ('Freedom','Rojo',40,90), ('Mondial','Blanco',50,90),
                                  ('Vendela','Crema',40,70))
            WHERE NOT EXISTS (SELECT 1 FROM Variedad);
            """);
    }

    static void Exigir(bool ok, string mensaje)
    {
        if (!ok) throw new InvalidOperationException(mensaje);
    }

    async Task<List<T>> Consultar<T>(string sql, object? p = null)
    {
        await Init();
        using var db = Abrir();
        return (await db.QueryAsync<T>(sql, p)).ToList();
    }

    async Task<int> Escalar(string sql, object? p = null)
    {
        await Init();
        using var db = Abrir();
        return await db.ExecuteScalarAsync<int>(sql, p);
    }

    public Task<List<Variedad>> Variedades() => Consultar<Variedad>("SELECT * FROM Variedad");
    public Task<List<Caja>> Cajas() => Consultar<Caja>("SELECT * FROM Caja ORDER BY Id DESC");
    public async Task<Caja> Caja(int id) =>
        (await Consultar<Caja>("SELECT * FROM Caja WHERE Id=@id", new { id })).Single();

    const string SelectBonche = """
        SELECT b.*, v.Nombre AS VariedadNombre, c.CodigoEtiqueta AS CodigoCaja
        FROM Bonche b
        JOIN Variedad v ON v.Id = b.VariedadId
        JOIN Caja c ON c.Id = b.CajaId
        """;

    public Task<List<Bonche>> Bonches(int cajaId) =>
        Consultar<Bonche>(SelectBonche + " WHERE b.CajaId=@cajaId", new { cajaId });
    public Task<List<Bonche>> Rechazos() =>
        Consultar<Bonche>(SelectBonche + " WHERE b.Rechazado=1");

    Task<int> Aceptados(int cajaId, int excluirId = 0) => Escalar(
        "SELECT COUNT(*) FROM Bonche WHERE CajaId=@cajaId AND Rechazado=0 AND Id<>@excluirId",
        new { cajaId, excluirId });

    async Task ExigirAbierta(int cajaId) =>
        Exigir(!(await Caja(cajaId)).Cerrada, "La caja está cerrada. Reábrela primero.");

    public async Task GuardarCaja(Caja c)
    {
        Exigir(c.Cliente != "" && c.CodigoEtiqueta != "", "Cliente y código son obligatorios.");
        Exigir(await Escalar("SELECT COUNT(*) FROM Caja WHERE CodigoEtiqueta=@CodigoEtiqueta AND Id<>@Id", c) == 0,
            "El código ya existe.");
        if (c.Id == 0)
        {
            c.Id = await Escalar("""
                INSERT INTO Caja(Cliente, TipoCaja, CodigoEtiqueta, Estado, FechaCierre, MotivoReapertura)
                VALUES(@Cliente, @TipoCaja, @CodigoEtiqueta, @Estado, @FechaCierre, @MotivoReapertura);
                SELECT last_insert_rowid();
                """, c);
            return;
        }
        await ExigirAbierta(c.Id);
        Exigir(await Aceptados(c.Id) <= c.Capacidad, $"Hay más bonches de los que admite una {c.TipoCaja}.");
        await Actualizar(c);
    }

    Task<int> Actualizar(Caja c) => Escalar("""
        UPDATE Caja SET Cliente=@Cliente, TipoCaja=@TipoCaja, CodigoEtiqueta=@CodigoEtiqueta,
        Estado=@Estado, FechaCierre=@FechaCierre, MotivoReapertura=@MotivoReapertura WHERE Id=@Id
        """, c);

    public async Task GuardarBonche(Bonche b)
    {
        await ExigirAbierta(b.CajaId);
        var v = (await Variedades()).Single(x => x.Id == b.VariedadId);
        Exigir(b.LongitudCm >= v.LongitudMinCm && b.LongitudCm <= v.LongitudMaxCm,
            $"{v.Nombre} admite de {v.LongitudMinCm} a {v.LongitudMaxCm} cm.");
        Exigir(b.Bloque != "" && b.Cosechador != "", "Bloque y cosechador son obligatorios.");
        Exigir(!b.Rechazado || b.CausaRechazo != "", "Indica la causa del rechazo.");
        var caja = await Caja(b.CajaId);
        Exigir(b.Rechazado || await Aceptados(caja.Id, b.Id) < caja.Capacidad,
            $"Una caja {caja.TipoCaja} admite máximo {caja.Capacidad} bonches.");
        b.Tallos = b.LongitudCm >= 80 ? 20 : 25;
        if (!b.Rechazado) b.CausaRechazo = "";
        await Escalar(b.Id == 0
            ? """
              INSERT INTO Bonche(CajaId, VariedadId, Bloque, Cosechador, Tallos, LongitudCm, Rechazado, CausaRechazo)
              VALUES(@CajaId, @VariedadId, @Bloque, @Cosechador, @Tallos, @LongitudCm, @Rechazado, @CausaRechazo)
              """
            : """
              UPDATE Bonche SET VariedadId=@VariedadId, Bloque=@Bloque, Cosechador=@Cosechador, Tallos=@Tallos,
              LongitudCm=@LongitudCm, Rechazado=@Rechazado, CausaRechazo=@CausaRechazo WHERE Id=@Id
              """, b);
    }

    public async Task EliminarBonche(Bonche b)
    {
        await ExigirAbierta(b.CajaId);
        await Escalar("DELETE FROM Bonche WHERE Id=@Id", b);
    }

    public async Task Cerrar(int id)
    {
        var c = await Caja(id);
        Exigir(!c.Cerrada, "La caja ya está cerrada.");
        Exigir(await Aceptados(id) > 0, "No se puede cerrar una caja vacía o solo con rechazados.");
        c.Estado = "Cerrada";
        c.FechaCierre = DateTime.Now;
        await Actualizar(c);
    }

    public async Task Reabrir(int id, string motivo)
    {
        Exigir(!string.IsNullOrWhiteSpace(motivo), "El motivo es obligatorio.");
        var c = await Caja(id);
        c.Estado = "Armando";
        c.FechaCierre = null;
        c.MotivoReapertura = motivo.Trim();
        await Actualizar(c);
    }
}