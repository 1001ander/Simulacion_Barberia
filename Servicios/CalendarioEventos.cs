using Simulacion_Barberia.Modelos;

namespace Simulacion_Barberia.Servicios;

public class CalendarioEventos
{
    public List<Evento> ConstruirEventos(
        IReadOnlyList<Barbero> barberos,
        IReadOnlyList<Cliente> colaEspera,
        double? proximaLlegada)
    {
        var eventos = new List<Evento>();

        foreach (Barbero barbero in barberos)
        {
            if (barbero.ClienteActual?.HoraFin is double horaFin)
            {
                eventos.Add(new Evento(horaFin, TipoEvento.Fin, barbero.ClienteActual, barbero));
            }
        }

        foreach (Cliente cliente in colaEspera)
        {
            eventos.Add(new Evento(cliente.HoraAbandono, TipoEvento.Abandono, cliente));

            if (cliente.HoraCita is double horaCita && cliente.BarberoAsignado is not null)
            {
                eventos.Add(new Evento(horaCita, TipoEvento.Inicio, cliente, cliente.BarberoAsignado));
            }
        }

        if (proximaLlegada is double horaLlegada)
        {
            eventos.Add(new Evento(horaLlegada, TipoEvento.Llegada));
        }

        eventos.Sort();
        return eventos;
    }
}

