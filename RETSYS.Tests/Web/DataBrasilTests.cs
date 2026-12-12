using RETSYS.Web.Infrastructure;
using Xunit;

namespace RETSYS.Tests.Web
{
    public class DataBrasilTests
    {
        [Fact]
        public void InicioDoDia_EhMeiaNoiteDeBrasiliaEmUtc()
        {
            // Brasília não tem horário de verão desde 2019: UTC-3 o ano todo
            var inicio = DataBrasil.InicioDoDia(new DateTime(2026, 12, 12));
            Assert.Equal(new DateTime(2026, 12, 12, 3, 0, 0, DateTimeKind.Utc), inicio);
            Assert.Equal(DateTimeKind.Utc, inicio.Kind);
        }

        [Fact]
        public void Hoje_EhDataSemHoraEmUtcKind()
        {
            var hoje = DataBrasil.Hoje;
            Assert.Equal(TimeSpan.Zero, hoje.TimeOfDay);
            Assert.Equal(DateTimeKind.Utc, hoje.Kind);
            // Difere do dia UTC no máximo em um dia (entre 21h e 0h de Brasília)
            Assert.InRange((DateTime.UtcNow.Date - hoje).TotalDays, 0, 1);
        }
    }
}
