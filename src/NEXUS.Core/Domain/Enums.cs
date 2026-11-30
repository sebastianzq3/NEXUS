namespace Nexus.Core
{
    public enum Anomalia
    {
        Tiempo,
        Espacio,
        Mente,
        Silencio
    }

    public enum EstadoIris
    {
        Dormida,
        Acechando,
        InvasionCritica
    }

    public enum TipoAtaque
    {
        Ligero,
        Pesado
    }

    public enum AccionCombate
    {
        Ligero,
        Pesado,
        Bloquear,
        Escapar
    }

    public enum ResultadoTurno
    {
        Continua,
        Escape,
        Victoria,
        Derrota
    }

    /// <summary>Objetivo secundario de una expedición.</summary>
    public enum ObjetivoExpedicion
    {
        Exterminador,
        Curioso,
        Chatarrero
    }

    /// <summary>Cómo terminó una incursión (coincide con la restricción CHECK de la base de datos).</summary>
    public enum ResultadoIncursion
    {
        Extraida,
        Evacuada,
        Colapso
    }
}
