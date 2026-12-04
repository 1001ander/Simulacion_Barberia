using Simulacion_Barberia.Servicios;

namespace Simulacion_Barberia.Modelos;

public class Cliente
{
    public string Nombre { get; }
    public Servicio Servicio { get; }
    public NivelTolerancia Tolerancia { get; }
    public int MinutosTolerancia { get; }
    public double HoraLlegada { get; }
    public double HoraAbandono { get; }
    public EstadoCliente Estado { get; set; }
    public Barbero? BarberoAsignado { get; set; }
    public double? HoraCita { get; set; }
    public double? HoraInicio { get; set; }
    public double? HoraFin { get; set; }
    public double EsperaReal { get; set; }
    public bool FueReprogramado { get; set; }

    public Cliente(string nombre, Servicio servicio, NivelTolerancia tolerancia, double horaLlegada)
    {
        Nombre = nombre;
        Servicio = servicio;
        Tolerancia = tolerancia;
        MinutosTolerancia = ObtenerMinutosTolerancia(tolerancia);
        HoraLlegada = horaLlegada;
        HoraAbandono = Jornada.SumarMinutosApertura(horaLlegada, MinutosTolerancia);
        Estado = EstadoCliente.EnEspera;
    }

    public static int ObtenerMinutosTolerancia(NivelTolerancia tolerancia) => tolerancia switch
    {
        NivelTolerancia.Alta => 120,
        NivelTolerancia.Media => 75,
        NivelTolerancia.Baja => 40,
        _ => 75
    };

    public double CalcularEsperaActual(double ahora) => Estado switch
    {
        EstadoCliente.EnEspera => Jornada.MinutosAbiertos(HoraLlegada, ahora),
        EstadoCliente.Atendiendo or EstadoCliente.Terminado or EstadoCliente.Abandono => EsperaReal,
        _ => 0
    };

    public double CalcularEstres(double ahora)
    {
        double espera = CalcularEsperaActual(ahora);
        return Math.Min(100.0, espera / MinutosTolerancia * 100.0);
    }
}

