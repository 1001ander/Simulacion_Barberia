using System.Globalization;
using Simulacion_Barberia.Modelos;
using Simulacion_Barberia.Servicios;

namespace Simulacion_Barberia;

internal static class Program
{
    private static void Main()
    {
        var random = new Random();
        var simulador = new SimuladorBarberia(random);

        try
        {
            while (true)
            {
                MostrarMenu(simulador);
                int opcion = LeerEntero("Seleccione una opción: ", 0, 9);
                Console.WriteLine();

                if (opcion == 0)
                    break;

                switch (opcion)
                {
                    case 1:
                        AgendarCliente(simulador);
                        break;
                    case 2:
                        simulador.SiguienteEvento();
                        break;
                    case 3:
                        int n = LeerEntero("Cantidad de eventos a avanzar: ", 1, 10000);
                        int ejecutados = simulador.AvanzarEventos(n);
                        Console.WriteLine($"Se ejecutaron {ejecutados} evento(s).");
                        break;
                    case 4:
                        simulador.AvanzarHastaCierre();
                        break;
                    case 5:
                        if (!simulador.AgregarBarberoManual())
                            Console.WriteLine($"No se pueden agregar más barberos (máximo {SimuladorBarberia.MaxBarberos}).");
                        break;
                    case 6:
                        RetirarCliente(simulador);
                        break;
                    case 7:
                        MostrarEstado(simulador);
                        break;
                    case 8:
                        Configurar(simulador);
                        break;
                    case 9:
                        SimularDias(simulador);
                        break;
                }

                MostrarBitacora(simulador);
            }
        }
        catch (EndOfStreamException)
        {
            Console.WriteLine();
        }
    }

    private static void MostrarMenu(SimuladorBarberia simulador)
    {
        Console.WriteLine();
        Console.WriteLine("=========================================");
        Console.WriteLine($"  BARBERÍA - {Jornada.FormatearHora(simulador.Reloj)}");
        Console.WriteLine("=========================================");
        Console.WriteLine("1) Agendar cliente manualmente");
        Console.WriteLine("2) Siguiente evento");
        Console.WriteLine("3) Avanzar N eventos");
        Console.WriteLine("4) Avanzar hasta el cierre del día");
        Console.WriteLine("5) Agregar barbero");
        Console.WriteLine("6) Retirar un cliente de la fila");
        Console.WriteLine("7) Ver estado");
        Console.WriteLine("8) Configuración");
        Console.WriteLine("9) Simular D días completos");
        Console.WriteLine("0) Salir");
    }

    private static void AgendarCliente(SimuladorBarberia simulador)
    {
        string nombre = LeerTextoNoVacio("Nombre del cliente: ");

        Console.WriteLine("Servicios disponibles:");
        for (int i = 0; i < Servicio.Catalogo.Count; i++)
        {
            Servicio s = Servicio.Catalogo[i];
            Console.WriteLine($"  {i + 1}) {s.Nombre} ({s.DuracionMinutos} min)");
        }
        int idxServicio = LeerEntero("Seleccione servicio: ", 1, Servicio.Catalogo.Count) - 1;
        Servicio servicio = Servicio.Catalogo[idxServicio];

        Console.WriteLine("Niveles de tolerancia:");
        Console.WriteLine("  1) Alta (120 min)");
        Console.WriteLine("  2) Media (75 min)");
        Console.WriteLine("  3) Baja (40 min)");
        int opTol = LeerEntero("Seleccione tolerancia: ", 1, 3);
        NivelTolerancia tolerancia = opTol switch
        {
            1 => NivelTolerancia.Alta,
            2 => NivelTolerancia.Media,
            _ => NivelTolerancia.Baja
        };

        Cliente cliente = simulador.AgendarClienteManual(nombre, servicio, tolerancia);
        string cita = cliente.HoraCita.HasValue ? Jornada.FormatearHora(cliente.HoraCita.Value) : "Sin asignar";
        string barbero = cliente.BarberoAsignado?.Nombre ?? "Sin asignar";
        Console.WriteLine($"Cita asignada: {cita} con {barbero}.");
    }

    private static void RetirarCliente(SimuladorBarberia simulador)
    {
        if (simulador.ColaEspera.Count == 0)
        {
            Console.WriteLine("No hay clientes en espera.");
            return;
        }

        Console.WriteLine("Clientes en espera:");
        for (int i = 0; i < simulador.ColaEspera.Count; i++)
        {
            Cliente c = simulador.ColaEspera[i];
            Console.WriteLine($"  {i + 1}) {c.Nombre} - {c.Servicio.Nombre} (estrés {c.CalcularEstres(simulador.Reloj):F1}%)");
        }

        int idx = LeerEntero("Seleccione cliente a retirar (0 para cancelar): ", 0, simulador.ColaEspera.Count);
        if (idx == 0)
            return;

        simulador.RetirarCliente(idx - 1);
    }

    private static void MostrarEstado(SimuladorBarberia simulador)
    {
        Console.WriteLine($"Hora actual: {Jornada.FormatearHora(simulador.Reloj)}");
        Console.WriteLine();

        Console.WriteLine("Barberos:");
        foreach (Barbero b in simulador.Barberos)
        {
            string estado = b.EstaLibre
                ? "Libre"
                : $"Atendiendo a {b.ClienteActual!.Nombre} hasta {Jornada.FormatearHora(b.ClienteActual.HoraFin!.Value)}";
            Console.WriteLine($"  - {b.Nombre}: {estado} | Ocupación: {b.CalcularOcupacion(simulador.Reloj):F1}%");
        }
        Console.WriteLine();

        Console.WriteLine($"Cola de espera ({simulador.ColaEspera.Count}):");
        if (simulador.ColaEspera.Count == 0)
        {
            Console.WriteLine("  (Vacía)");
        }
        else
        {
            foreach (Cliente c in simulador.ColaEspera)
            {
                double espera = c.CalcularEsperaActual(simulador.Reloj);
                double estres = c.CalcularEstres(simulador.Reloj);
                string cita = c.HoraCita.HasValue ? Jornada.FormatearHora(c.HoraCita.Value) : "N/A";
                Console.WriteLine(
                    $"  - {c.Nombre} | {c.Servicio.Nombre} | Cita: {cita} ({c.BarberoAsignado?.Nombre}) | Espera: {espera:F1} min | Estrés: {estres:F1}%");
            }
        }
        Console.WriteLine();

        Console.WriteLine("Próximos 6 eventos:");
        List<Evento> proximos = simulador.ObtenerProximosEventos(6);
        if (proximos.Count == 0)
        {
            Console.WriteLine("  (Sin eventos)");
        }
        else
        {
            foreach (Evento ev in proximos)
            {
                string detalle = ev.Tipo switch
                {
                    TipoEvento.Fin => $"{ev.Barbero?.Nombre} termina con {ev.Cliente?.Nombre}",
                    TipoEvento.Abandono => $"{ev.Cliente?.Nombre} abandona",
                    TipoEvento.Inicio => $"{ev.Barbero?.Nombre} inicia con {ev.Cliente?.Nombre}",
                    TipoEvento.Llegada => "Nueva llegada automática",
                    _ => ""
                };
                Console.WriteLine($"  - {Jornada.FormatearHora(ev.Hora)} | {ev.Tipo} | {detalle}");
            }
        }
        Console.WriteLine();

        MostrarEstadisticas(simulador.Estadisticas);
    }

    private static void MostrarEstadisticas(Estadisticas est)
    {
        Console.WriteLine("Estadísticas:");
        Console.WriteLine($"  Llegadas:                 {est.Llegadas}");
        Console.WriteLine($"  Atendidos:                {est.Atendidos}");
        Console.WriteLine($"  Abandonos:                {est.Abandonos}");
        Console.WriteLine($"  Tasa de abandono:         {est.TasaAbandonoPorcentaje:F2}%");
        Console.WriteLine($"  Reprogramados:            {est.Reprogramados}");
        Console.WriteLine($"  Espera promedio atendidos:{est.EsperaPromedioAtendidos:F2} min");
    }

    private static void Configurar(SimuladorBarberia simulador)
    {
        Console.WriteLine("Configuración actual:");
        Console.WriteLine($"  Llegadas automáticas: {(simulador.LlegadasAutomaticas ? "Sí" : "No")}");
        Console.WriteLine($"  Media de llegadas:    {simulador.MediaLlegadas.ToString(CultureInfo.InvariantCulture)} min");
        Console.WriteLine($"  Barbero automático:   {(simulador.BarberoAutomatico ? "Sí" : "No")}");
        Console.WriteLine($"  Límite de espera por barbero: {simulador.LimiteEsperaBarberoAutomatico}");
        Console.WriteLine();

        bool llegadasAuto = LeerSiNo("¿Activar llegadas automáticas? (s/n): ");
        simulador.ConfigurarLlegadasAutomaticas(llegadasAuto);

        double media = LeerDecimal("Media entre llegadas (minutos > 0): ", 0.1, 1000.0);
        simulador.MediaLlegadas = media;

        bool barberoAuto = LeerSiNo("¿Activar barbero automático? (s/n): ");
        simulador.BarberoAutomatico = barberoAuto;

        int limiteEspera = LeerEntero("Límite de espera por barbero (>= 1): ", 1, 100);
        simulador.LimiteEsperaBarberoAutomatico = limiteEspera;

        Console.WriteLine("Configuración actualizada.");
    }

    private static void SimularDias(SimuladorBarberia simulador)
    {
        int dias = LeerEntero("Cantidad de días completos a simular: ", 1, 365);
        for (int i = 0; i < dias; i++)
            simulador.AvanzarHastaCierre();

        Console.WriteLine($"Simulación completada hasta {Jornada.FormatearHora(simulador.Reloj)}.");
        MostrarEstadisticas(simulador.Estadisticas);
    }

    private static void MostrarBitacora(SimuladorBarberia simulador)
    {
        Console.WriteLine();
        Console.WriteLine("--- Últimos eventos de bitácora ---");
        foreach (string linea in simulador.ObtenerUltimosBitacora(8))
            Console.WriteLine(linea);
    }

    private static string LeerLinea()
    {
        return Console.ReadLine() ?? throw new EndOfStreamException();
    }

    private static string LeerTextoNoVacio(string prompt)
    {
        while (true)
        {
            Console.Write(prompt);
            string entrada = LeerLinea().Trim();
            if (!string.IsNullOrEmpty(entrada))
                return entrada;

            Console.WriteLine("Entrada inválida. No puede estar vacía.");
        }
    }

    private static int LeerEntero(string prompt, int min, int max)
    {
        while (true)
        {
            Console.Write(prompt);
            string entrada = LeerLinea().Trim();
            if (int.TryParse(entrada, NumberStyles.Integer, CultureInfo.InvariantCulture, out int valor)
                && valor >= min && valor <= max)
            {
                return valor;
            }

            Console.WriteLine($"Ingrese un entero válido entre {min} y {max}.");
        }
    }

    private static double LeerDecimal(string prompt, double min, double max)
    {
        while (true)
        {
            Console.Write(prompt);
            string entrada = LeerLinea().Trim();
            if (double.TryParse(entrada, NumberStyles.Float, CultureInfo.InvariantCulture, out double valor)
                && valor >= min && valor <= max)
            {
                return valor;
            }

            Console.WriteLine(
                $"Ingrese un número válido entre {min.ToString(CultureInfo.InvariantCulture)} y {max.ToString(CultureInfo.InvariantCulture)} (use '.' como separador decimal).");
        }
    }

    private static bool LeerSiNo(string prompt)
    {
        while (true)
        {
            Console.Write(prompt);
            string entrada = LeerLinea().Trim().ToLowerInvariant();
            if (entrada is "s" or "si" or "sí")
                return true;
            if (entrada is "n" or "no")
                return false;

            Console.WriteLine("Responda 's' o 'n'.");
        }
    }
}
