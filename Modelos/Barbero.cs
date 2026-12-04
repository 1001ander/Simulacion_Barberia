using Simulacion_Barberia.Servicios;

namespace Simulacion_Barberia.Modelos;

public class Barbero
{
    public int Id { get; }
    public string Nombre { get; }
    public double HoraEntrada { get; }
    public Cliente? ClienteActual { get; private set; }
    public double MinutosOcupadoAcumulados { get; private set; }

    public bool EstaLibre => ClienteActual == null;

    public Barbero(int id, double horaEntrada)
    {
        Id = id;
        Nombre = $"Barbero {id}";
        HoraEntrada = horaEntrada;
    }

    public double LibreDesde(double ahora) => ClienteActual?.HoraFin ?? ahora;

    public void IniciarServicio(Cliente cliente)
    {
        ClienteActual = cliente;
    }

    public void FinalizarServicio(double duracionMinutos)
    {
        MinutosOcupadoAcumulados += duracionMinutos;
        ClienteActual = null;
    }

    public double CalcularOcupacion(double ahora)
    {
        double abiertoDesdeEntrada = Jornada.MinutosAbiertos(HoraEntrada, ahora);
        if (abiertoDesdeEntrada <= 0)
            return 0.0;

        double enCurso = ClienteActual?.HoraInicio is double inicio
            ? Jornada.MinutosAbiertos(inicio, ahora)
            : 0.0;

        return Math.Min(100.0, (MinutosOcupadoAcumulados + enCurso) / abiertoDesdeEntrada * 100.0);
    }
}

