using Simulacion_Barberia.Modelos;

namespace Simulacion_Barberia.Servicios;

public class Planificador
{
    public void Recalcular(
        double ahora,
        IReadOnlyList<Barbero> barberos,
        IReadOnlyList<Cliente> colaEspera,
        Estadisticas estadisticas,
        Action<string> registrarBitacora)
    {
        if (barberos.Count == 0)
            return;

        double[] libreDesde = new double[barberos.Count];
        for (int i = 0; i < barberos.Count; i++)
            libreDesde[i] = barberos[i].LibreDesde(ahora);

        // Asigna cada cliente en orden FIFO al barbero que ofrezca la cita más temprana.
        foreach (Cliente cliente in colaEspera)
        {
            int mejorBarbero = 0;
            double mejorInicio = double.MaxValue;
            bool mejorReprogramada = false;

            for (int i = 0; i < barberos.Count; i++)
            {
                double baseInicio = Math.Max(libreDesde[i], ahora);
                (double inicioAjustado, bool reprogramada) =
                    Jornada.AjustarCita(baseInicio, cliente.Servicio.DuracionMinutos);

                if (inicioAjustado < mejorInicio)
                {
                    mejorInicio = inicioAjustado;
                    mejorBarbero = i;
                    mejorReprogramada = reprogramada;
                }
            }

            if (cliente.HoraCita.HasValue && Math.Abs(cliente.HoraCita.Value - mejorInicio) > 1e-6)
            {
                registrarBitacora(
                    $"Cita de {cliente.Nombre} cambió de {Jornada.FormatearHora(cliente.HoraCita.Value)} a {Jornada.FormatearHora(mejorInicio)}.");
            }

            cliente.BarberoAsignado = barberos[mejorBarbero];
            cliente.HoraCita = mejorInicio;
            libreDesde[mejorBarbero] = mejorInicio + cliente.Servicio.DuracionMinutos;

            if (mejorReprogramada && !cliente.FueReprogramado)
            {
                cliente.FueReprogramado = true;
                estadisticas.RegistrarReprogramado();
            }
        }
    }
}

