namespace SocLite.Api.Detection;

/// <summary>
/// Política de horário comercial usada pela Regra 2 (login administrativo fora do
/// horário comercial), conforme <see cref="ADR-006"/>. Converte um instante em UTC
/// para o fuso de negócio configurável (<c>SOCLITE_BUSINESS_TIMEZONE</c>) e avalia
/// se cai dentro do expediente.
///
/// Horário comercial padrão: segunda a sexta, das 08:00 (inclusive) às 18:00
/// (exclusive), no fuso de negócio. Fins de semana ficam sempre fora do expediente.
/// </summary>
public class BusinessHoursPolicy
{
    private static readonly TimeOnly DefaultStart = new(8, 0);
    private static readonly TimeOnly DefaultEnd = new(18, 0);

    private readonly TimeZoneInfo _timeZone;
    private readonly TimeOnly _start;
    private readonly TimeOnly _end;

    public BusinessHoursPolicy(TimeZoneInfo timeZone, TimeOnly start, TimeOnly end)
    {
        _timeZone = timeZone;
        _start = start;
        _end = end;
    }

    public TimeZoneInfo TimeZone => _timeZone;

    /// <summary>
    /// Constrói a política a partir do ambiente. Lê <c>SOCLITE_BUSINESS_TIMEZONE</c>
    /// (default UTC) e cai de volta para UTC, de forma segura, se o id de fuso for
    /// inválido/indisponível no container (tz database).
    /// </summary>
    public static BusinessHoursPolicy FromEnvironment(
        string? timeZoneId = null,
        TimeOnly? start = null,
        TimeOnly? end = null)
    {
        var id = timeZoneId ?? Environment.GetEnvironmentVariable("SOCLITE_BUSINESS_TIMEZONE");
        return new BusinessHoursPolicy(ResolveTimeZone(id), start ?? DefaultStart, end ?? DefaultEnd);
    }

    private static TimeZoneInfo ResolveTimeZone(string? id)
    {
        if (string.IsNullOrWhiteSpace(id))
            return TimeZoneInfo.Utc;
        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById(id);
        }
        catch (TimeZoneNotFoundException)
        {
            return TimeZoneInfo.Utc;
        }
        catch (InvalidTimeZoneException)
        {
            return TimeZoneInfo.Utc;
        }
    }

    /// <summary>Converte um instante UTC para o horário local do fuso de negócio.</summary>
    public DateTime ToBusinessLocal(DateTime utc)
    {
        // ConvertTimeFromUtc exige Kind != Local; os eventos são armazenados em UTC.
        var asUtc = DateTime.SpecifyKind(utc, DateTimeKind.Utc);
        return TimeZoneInfo.ConvertTimeFromUtc(asUtc, _timeZone);
    }

    /// <summary>
    /// <c>true</c> se o instante (UTC) cai no horário comercial: segunda a sexta,
    /// dentro de [início, fim) no fuso de negócio.
    /// </summary>
    public bool IsWithinBusinessHours(DateTime utc)
    {
        var local = ToBusinessLocal(utc);
        if (local.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
            return false;

        var time = TimeOnly.FromDateTime(local);
        return time >= _start && time < _end;
    }
}
