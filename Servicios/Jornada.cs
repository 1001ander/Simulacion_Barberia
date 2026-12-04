namespace Simulacion_Barberia.Servicios;

public static class Jornada
{
    public const int MinutosPorDia = 1440;
    public const int AperturaDia = 480;
    public const int CierreDia = 1080;

    public static int ObtenerDia(double minutos) => (int)Math.Floor((minutos + 1e-9) / MinutosPorDia);

    public static string FormatearHora(double minutos)
    {
        int totalMin = (int)Math.Floor(minutos + 1e-9);
        int dia = totalMin / MinutosPorDia;
        int minDia = totalMin % MinutosPorDia;
        int hora24 = minDia / 60;
        int min = minDia % 60;
        string ampm = hora24 >= 12 ? "PM" : "AM";
        int hora12 = hora24 % 12;
        if (hora12 == 0)
            hora12 = 12;

        return $"Día {dia}, {hora12:00}:{min:00} {ampm}";
    }

    public static double MinutosAbiertos(double a, double b)
    {
        if (b <= a)
            return 0.0;

        int diaInicio = (int)Math.Floor(a / MinutosPorDia);
        int diaFin = (int)Math.Floor(b / MinutosPorDia);
        double total = 0.0;

        for (int d = diaInicio; d <= diaFin; d++)
        {
            double apertura = d * MinutosPorDia + AperturaDia;
            double cierre = d * MinutosPorDia + CierreDia;
            double inicio = Math.Max(a, apertura);
            double fin = Math.Min(b, cierre);
            if (fin > inicio)
                total += fin - inicio;
        }

        return total;
    }

    public static double SumarMinutosApertura(double t, double m)
    {
        if (m <= 0)
            return t;

        double actual = t;
        double restante = m;

        while (restante > 0)
        {
            int dia = (int)Math.Floor(actual / MinutosPorDia);
            double apertura = dia * MinutosPorDia + AperturaDia;
            double cierre = dia * MinutosPorDia + CierreDia;

            if (actual < apertura)
                actual = apertura;

            if (actual >= cierre)
            {
                actual = (dia + 1) * MinutosPorDia + AperturaDia;
                continue;
            }

            double disponibleHoy = cierre - actual;
            if (restante <= disponibleHoy)
                return actual + restante;

            restante -= disponibleHoy;
            actual = (dia + 1) * MinutosPorDia + AperturaDia;
        }

        return actual;
    }

    // Si la cita supera el cierre del día, se reprograma a las 8:00 AM del día siguiente.
    public static (double Inicio, bool Reprogramada) AjustarCita(double inicio, double duracion)
    {
        int dia = (int)Math.Floor(inicio / MinutosPorDia);
        double apertura = dia * MinutosPorDia + AperturaDia;
        double cierre = dia * MinutosPorDia + CierreDia;

        double inicioAjustado = inicio < apertura ? apertura : inicio;
        bool reprogramada = false;

        if (inicioAjustado + duracion > cierre)
        {
            inicioAjustado = (dia + 1) * MinutosPorDia + AperturaDia;
            reprogramada = true;
        }

        return (inicioAjustado, reprogramada);
    }
}

