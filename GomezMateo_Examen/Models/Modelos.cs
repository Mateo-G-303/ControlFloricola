using System;
using System.Collections.Generic;
using System.Text;

namespace GomezMateo_Examen.Models;


public class Variedad
{
    public int Id { get; set; }
    public string Nombre { get; set; } = "";
    public string Color { get; set; } = "";
    public int LongitudMinCm { get; set; }
    public int LongitudMaxCm { get; set; }
    public string Descripcion => $"{Nombre} ({Color}) {LongitudMinCm}-{LongitudMaxCm} cm";
}

public class Caja
{
    public int Id { get; set; }
    public string Cliente { get; set; } = "";
    public string TipoCaja { get; set; } = "QB";
    public string CodigoEtiqueta { get; set; } = "";
    public string Estado { get; set; } = "Armando";
    public DateTime? FechaCierre { get; set; }
    public string MotivoReapertura { get; set; } = "";
    public bool Cerrada => Estado == "Cerrada";
    public int Capacidad => TipoCaja == "HB" ? 8 : 4;
    public string Titulo => $"{CodigoEtiqueta} · {Cliente}";
    public string Subtitulo => $"{TipoCaja} · {Estado} {FechaCierre:dd/MM/yyyy HH:mm}";
}

public class Bonche
{
    public int Id { get; set; }
    public int CajaId { get; set; }
    public int VariedadId { get; set; }
    public string Bloque { get; set; } = "";
    public string Cosechador { get; set; } = "";
    public int Tallos { get; set; }
    public int LongitudCm { get; set; }
    public bool Rechazado { get; set; }
    public string CausaRechazo { get; set; } = "";

    public string VariedadNombre { get; set; } = "";
    public string CodigoCaja { get; set; } = "";
    public string Titulo => $"{VariedadNombre} · {LongitudCm} cm · {Tallos} tallos";
    public string Subtitulo => $"Bloque {Bloque} · {Cosechador}" +
        (Rechazado ? $" · RECHAZADO: {CausaRechazo}" : "");
}
