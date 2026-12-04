using Simulacion_Barberia.Modelos;

namespace Simulacion_Barberia.Servicios;

public class SimuladorBarberia
{
    public const int MaxBarberos = 5;

    private readonly List<Barbero> _barberos = [];
    private readonly List<Cliente> _colaEspera = [];
    private readonly List<string> _bitacora = [];
    private readonly GeneradorLlegadas _generadorLlegadas;
    private readonly Planificador _planificador = new();
    private readonly CalendarioEventos _calendario = new();

    private double? _proximaLlegada;

    public double Reloj { get; private set; } = Jornada.AperturaDia;
    public IReadOnlyList<Barbero> Barberos => _barberos;
    public IReadOnlyList<Cliente> ColaEspera => _colaEspera;
    public Estadisticas Estadisticas { get; } = new();
    public bool LlegadasAutomaticas { get; private set; } = true;
    public bool BarberoAutomatico { get; set; }
    public int LimiteEsperaBarberoAutomatico { get; set; } = 3;

    public double MediaLlegadas
    {
        get => _generadorLlegadas.MediaMinutos;
        set => _generadorLlegadas.MediaMinutos = value;
    }

    public SimuladorBarberia(Random random)
    {
        _generadorLlegadas = new GeneradorLlegadas(random);
        _barberos.Add(new Barbero(1, Reloj));
        _proximaLlegada = _generadorLlegadas.CalcularProximaLlegada(Reloj);
        RegistrarBitacora($"[{Jornada.FormatearHora(Reloj)}] Simulación iniciada con 1 barbero.");
    }

    public void ConfigurarLlegadasAutomaticas(bool activar)
    {
        LlegadasAutomaticas = activar;
        if (activar && _proximaLlegada is null)
            _proximaLlegada = _generadorLlegadas.CalcularProximaLlegada(Reloj);
        else if (!activar)
            _proximaLlegada = null;
    }

    public Cliente AgendarClienteManual(string nombre, Servicio servicio, NivelTolerancia tolerancia)
    {
        var cliente = new Cliente(nombre, servicio, tolerancia, Reloj);
        _colaEspera.Add(cliente);
        Estadisticas.RegistrarLlegada();
        RegistrarBitacora(
            $"[{Jornada.FormatearHora(Reloj)}] LLEGADA MANUAL: {cliente.Nombre} ({servicio.Nombre}, tolerancia {tolerancia}).");
        Recalcular();
        return cliente;
    }

    public List<Evento> ObtenerProximosEventos(int cantidad = 6)
    {
        List<Evento> eventos = _calendario.ConstruirEventos(_barberos, _colaEspera, _proximaLlegada);
        return eventos.Take(cantidad).ToList();
    }

    public bool SiguienteEvento()
    {
        List<Evento> eventos = _calendario.ConstruirEventos(_barberos, _colaEspera, _proximaLlegada);
        if (eventos.Count == 0)
        {
            RegistrarBitacora($"[{Jornada.FormatearHora(Reloj)}] No hay eventos pendientes.");
            return false;
        }

        Evento ev = eventos[0];
        AvanzarReloj(ev.Hora);

        switch (ev.Tipo)
        {
            case TipoEvento.Fin:
                ProcesarFin(ev);
                break;
            case TipoEvento.Abandono:
                ProcesarAbandono(ev);
                break;
            case TipoEvento.Inicio:
                ProcesarInicio(ev);
                break;
            case TipoEvento.Llegada:
                ProcesarLlegada();
                break;
        }

        RevisarBarberoAutomatico();
        return true;
    }

    public int AvanzarEventos(int cantidad)
    {
        int ejecutados = 0;
        for (int i = 0; i < cantidad; i++)
        {
            if (!SiguienteEvento())
                break;
            ejecutados++;
        }
        return ejecutados;
    }

    public void AvanzarHastaCierre()
    {
        int diaActual = Jornada.ObtenerDia(Reloj);
        double cierreHoy = diaActual * Jornada.MinutosPorDia + Jornada.CierreDia;
        double cierreObjetivo = Reloj >= cierreHoy
            ? (diaActual + 1) * Jornada.MinutosPorDia + Jornada.CierreDia
            : cierreHoy;

        while (true)
        {
            List<Evento> eventos = _calendario.ConstruirEventos(_barberos, _colaEspera, _proximaLlegada);
            if (eventos.Count == 0 || eventos[0].Hora >= cierreObjetivo)
                break;

            SiguienteEvento();
        }

        AvanzarReloj(cierreObjetivo);
        RegistrarBitacora(
            $"[{Jornada.FormatearHora(Reloj)}] CIERRE: Quedan {_colaEspera.Count} cliente(s) en espera para el día siguiente.");
    }

    public bool AgregarBarberoManual()
    {
        if (_barberos.Count >= MaxBarberos)
            return false;

        AgregarBarbero(automatico: false);
        return true;
    }

    public bool RetirarCliente(int indice)
    {
        if (indice < 0 || indice >= _colaEspera.Count)
            return false;

        Cliente cliente = _colaEspera[indice];
        _colaEspera.RemoveAt(indice);
        cliente.Estado = EstadoCliente.Abandono;
        cliente.EsperaReal = Jornada.MinutosAbiertos(cliente.HoraLlegada, Reloj);
        Estadisticas.RegistrarAbandono();
        RegistrarBitacora($"[{Jornada.FormatearHora(Reloj)}] RETIRO MANUAL: {cliente.Nombre} salió de la fila.");
        Recalcular();
        return true;
    }

    public IReadOnlyList<string> ObtenerUltimosBitacora(int cantidad = 8)
    {
        int inicio = Math.Max(0, _bitacora.Count - cantidad);
        return _bitacora.GetRange(inicio, _bitacora.Count - inicio);
    }

    private void AvanzarReloj(double nuevaHora)
    {
        int diaAnterior = Jornada.ObtenerDia(Reloj);
        Reloj = Math.Max(Reloj, nuevaHora);
        int diaNuevo = Jornada.ObtenerDia(Reloj);
        if (diaNuevo > diaAnterior)
            RegistrarBitacora($"Nuevo día: Día {diaNuevo}");
    }

    private void ProcesarFin(Evento ev)
    {
        Barbero barbero = ev.Barbero!;
        Cliente cliente = ev.Cliente!;
        cliente.Estado = EstadoCliente.Terminado;
        Estadisticas.RegistrarAtendido(cliente.EsperaReal);
        barbero.FinalizarServicio(cliente.Servicio.DuracionMinutos);
        RegistrarBitacora(
            $"[{Jornada.FormatearHora(Reloj)}] FIN: {barbero.Nombre} terminó con {cliente.Nombre} ({cliente.Servicio.Nombre}).");
        Recalcular();
    }

    private void ProcesarAbandono(Evento ev)
    {
        Cliente cliente = ev.Cliente!;
        if (cliente.Estado != EstadoCliente.EnEspera)
            return;

        cliente.Estado = EstadoCliente.Abandono;
        cliente.EsperaReal = Jornada.MinutosAbiertos(cliente.HoraLlegada, Reloj);
        _colaEspera.Remove(cliente);
        Estadisticas.RegistrarAbandono();
        RegistrarBitacora(
            $"[{Jornada.FormatearHora(Reloj)}] ABANDONO: {cliente.Nombre} alcanzó 100% de estrés.");
        Recalcular();
    }

    private void ProcesarInicio(Evento ev)
    {
        Cliente cliente = ev.Cliente!;
        Barbero barbero = ev.Barbero!;
        if (cliente.Estado != EstadoCliente.EnEspera || !barbero.EstaLibre)
            return;

        cliente.Estado = EstadoCliente.Atendiendo;
        cliente.HoraInicio = Reloj;
        cliente.HoraFin = Reloj + cliente.Servicio.DuracionMinutos;
        cliente.EsperaReal = Jornada.MinutosAbiertos(cliente.HoraLlegada, Reloj);
        _colaEspera.Remove(cliente);
        barbero.IniciarServicio(cliente);
        RegistrarBitacora(
            $"[{Jornada.FormatearHora(Reloj)}] INICIO: {barbero.Nombre} atiende a {cliente.Nombre} ({cliente.Servicio.Nombre}).");
    }

    private void ProcesarLlegada()
    {
        Cliente cliente = _generadorLlegadas.CrearClienteAleatorio(Reloj);
        _colaEspera.Add(cliente);
        Estadisticas.RegistrarLlegada();
        RegistrarBitacora(
            $"[{Jornada.FormatearHora(Reloj)}] LLEGADA: {cliente.Nombre} ({cliente.Servicio.Nombre}, tolerancia {cliente.Tolerancia}).");
        Recalcular();

        _proximaLlegada = LlegadasAutomaticas
            ? _generadorLlegadas.CalcularProximaLlegada(Reloj)
            : null;
    }

    private void RevisarBarberoAutomatico()
    {
        if (!BarberoAutomatico || _barberos.Count >= MaxBarberos)
            return;

        if (_colaEspera.Count >= LimiteEsperaBarberoAutomatico * _barberos.Count)
            AgregarBarbero(automatico: true);
    }

    private void AgregarBarbero(bool automatico)
    {
        var barbero = new Barbero(_barberos.Count + 1, Reloj);
        _barberos.Add(barbero);
        string origen = automatico ? "automático" : "manual";
        RegistrarBitacora($"[{Jornada.FormatearHora(Reloj)}] BARBERO ({origen}): Se incorporó {barbero.Nombre}.");
        Recalcular();
    }

    private void Recalcular()
    {
        _planificador.Recalcular(Reloj, _barberos, _colaEspera, Estadisticas, RegistrarBitacora);
    }

    private void RegistrarBitacora(string mensaje)
    {
        _bitacora.Add(mensaje);
    }
}

