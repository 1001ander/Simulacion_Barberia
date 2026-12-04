namespace Simulacion_Barberia.Modelos;

public class Evento : IComparable<Evento>
{
    public double Hora { get; }
    public TipoEvento Tipo { get; }
    public Cliente? Cliente { get; }
    public Barbero? Barbero { get; }

    public Evento(double hora, TipoEvento tipo, Cliente? cliente = null, Barbero? barbero = null)
    {
        Hora = hora;
        Tipo = tipo;
        Cliente = cliente;
        Barbero = barbero;
    }

    public int CompareTo(Evento? other)
    {
        if (other is null)
            return 1;

        int cmpHora = Hora.CompareTo(other.Hora);
        if (cmpHora != 0)
            return cmpHora;

        return ((int)Tipo).CompareTo((int)other.Tipo);
    }
}

