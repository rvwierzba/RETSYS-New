using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RETSYS.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class GarantirCnpjConfiguracaoLoja : Migration
    {
        /// <inheritdoc />
        /// <summary>
        /// A coluna configuracoes_loja."Cnpj" existe no modelo (e no banco de produção, criado antes das migrations),
        /// mas nenhuma migration a criava: em instalação nova a emissão de OS falhava com
        /// "column c.Cnpj does not exist". IF NOT EXISTS = nada muda em bancos que já têm a coluna.
        /// </summary>
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                ALTER TABLE configuracoes_loja ADD COLUMN IF NOT EXISTS "Cnpj" character varying(20) NOT NULL DEFAULT '';
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Não remove: em bancos antigos a coluna já existia antes desta migration.
        }
    }
}
