public static class Tiempo
{
    private static readonly TimeZoneInfo Zona = ObtenerZona();

    private static TimeZoneInfo ObtenerZona()
    {
        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById("America/Bogota");
        }
        catch (Exception)
        {
            return TimeZoneInfo.CreateCustomTimeZone("Bogota", TimeSpan.FromHours(-5), "Bogotá", "Bogotá");
        }
    }

    public static DateTime ALocal(DateTime utc)
    {
        var local = TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), Zona);
        return DateTime.SpecifyKind(local, DateTimeKind.Unspecified);
    }

    // Las 23:59:59 (hora de Colombia) de la fecha dada, convertidas a UTC.
    public static DateTime FinDelDiaUtc(DateTime fechaLocal)
    {
        var fin = DateTime.SpecifyKind(fechaLocal.Date.AddDays(1).AddSeconds(-1), DateTimeKind.Unspecified);
        return TimeZoneInfo.ConvertTimeToUtc(fin, Zona);
    }

    public static DateTime VencimientoDesde(DateTime ahoraUtc, int dias)
    {
        return FinDelDiaUtc(ALocal(ahoraUtc).AddDays(dias));
    }

    public static bool Vencido(DateTime vencimientoUtc)
    {
        return vencimientoUtc < DateTime.UtcNow;
    }

    public static string Restante(DateTime vencimientoUtc)
    {
        var diferencia = vencimientoUtc - DateTime.UtcNow;
        var vencido = diferencia < TimeSpan.Zero;
        var t = vencido ? diferencia.Negate() : diferencia;

        string texto;
        if (t.TotalDays >= 1)
        {
            texto = $"{(int)t.TotalDays} día(s) {t.Hours} h";
        }
        else if (t.TotalHours >= 1)
        {
            texto = $"{(int)t.TotalHours} h {t.Minutes} min";
        }
        else
        {
            texto = $"{Math.Max(1, (int)t.TotalMinutes)} min";
        }

        return vencido ? "Vencido hace " + texto : "Quedan " + texto;
    }
}