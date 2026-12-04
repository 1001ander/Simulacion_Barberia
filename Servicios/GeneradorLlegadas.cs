using Simulacion_Barberia.Modelos;

namespace Simulacion_Barberia.Servicios;

public class GeneradorLlegadas
{
    private static readonly string[] NombresBase =
    [
        "Carlos", "Luis", "Mateo", "Andrés", "Sofía",
        "Diego", "Valentina", "Javier", "Lucía", "Fernando",
        "Camila", "Sebastián", "Elena", "Gabriel", "Mariana"
    ];

    private readonly Random _random;
    private int _consecutivo = 1;

    public double MediaMinutos { get; set; } = 15.0;

    public GeneradorLlegadas(Random random)
    {
        _random = random;
    }

    public double CalcularProximaLlegada(double ahora)
    {
        // Transformada inversa exponencial: t = -media * ln(1 - U).
        double u = _random.NextDouble();
        double delta = -MediaMinutos * Math.Log(1.0 - u);
        return Jornada.SumarMinutosApertura(ahora, delta);
    }

    public Cliente CrearClienteAleatorio(double horaLlegada)
    {
        string nombre = $"{NombresBase[_random.Next(NombresBase.Length)]} #{_consecutivo++}";
        Servicio servicio = Servicio.Catalogo[_random.Next(Servicio.Catalogo.Count)];
        NivelTolerancia[] tolerancias = Enum.GetValues<NivelTolerancia>();
        NivelTolerancia tolerancia = tolerancias[_random.Next(tolerancias.Length)];

        return new Cliente(nombre, servicio, tolerancia, horaLlegada);
    }
}

