using RETSYS.Web.Services.WhatsApp;

namespace RETSYS.Web.Infrastructure
{
    /// <summary>
    /// "Hoje" e limites de dia no fuso de Brasília. O servidor roda em UTC: usar DateTime.UtcNow.Date fazia
    /// as OS lançadas depois das 21h caírem no dia seguinte e as datas sem hora (previsão da lente, entrega
    /// prevista, aniversário) virarem "atrasadas" ou "hoje" três horas antes da hora.
    /// </summary>
    public static class DataBrasil
    {
        /// <summary>Data de hoje em Brasília (00:00, Kind UTC), para comparar com campos de data sem hora.</summary>
        public static DateTime Hoje => DateTime.SpecifyKind(WhatsAppWorker.AgoraLocal().Date, DateTimeKind.Utc);

        /// <summary>Instante UTC em que começa o dia informado (data de calendário) em Brasília.</summary>
        public static DateTime InicioDoDia(DateTime dia) =>
            DateTime.SpecifyKind(
                TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(dia.Date, DateTimeKind.Unspecified), WhatsAppWorker.FusoBrasil),
                DateTimeKind.Utc);
    }
}
