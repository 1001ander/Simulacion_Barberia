namespace Simulacion_Barberia.Modelos;

public class Servicio
{
    public string Nombre { get; }
    public int DuracionMinutos { get; }

    public Servicio(string nombre, int duracionMinutos)
    {
        Nombre = nombre;
        DuracionMinutos = duracionMinutos;
    }

    public static IReadOnlyList<Servicio> Catalogo { get; } =
    [
        new Servicio("Corte de cabello completo", 40),
        new Servicio("Cerquillo", 15),
        new Servicio("Cejas", 10),
        new Servicio("Limpieza de barba", 20),
        new Servicio("Afeitado de barba", 25),
        new Servicio("Limpieza facial", 30),
        new Servicio("Lavado y peinado", 20)
    ];
}

