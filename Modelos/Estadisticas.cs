namespace Simulacion_Barberia.Modelos;

public class Estadisticas
{
    public int Llegadas { get; private set; }
    public int Atendidos { get; private set; }
    public int Abandonos { get; private set; }
    public int Reprogramados { get; private set; }
    private double _sumaEsperaAtendidos;

    public double TasaAbandonoPorcentaje =>
        Llegadas == 0 ? 0.0 : (double)Abandonos / Llegadas * 100.0;

    public double EsperaPromedioAtendidos =>
        Atendidos == 0 ? 0.0 : _sumaEsperaAtendidos / Atendidos;

    public void RegistrarLlegada() => Llegadas++;

    public void RegistrarAtendido(double esperaMinutos)
    {
        Atendidos++;
        _sumaEsperaAtendidos += esperaMinutos;
    }

    public void RegistrarAbandono() => Abandonos++;

    public void RegistrarReprogramado() => Reprogramados++;
}

