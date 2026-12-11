using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RETSYS.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class IsolamentoMeioParWhatsapp : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "MeioPar",
                table: "os_financeiro",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<decimal>(
                name: "percentual_meio_par",
                table: "lentes_tabela_precos",
                type: "numeric(5,2)",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "PercentualMeioPar",
                table: "configuracoes_loja",
                type: "numeric(5,2)",
                precision: 5,
                scale: 2,
                nullable: false,
                defaultValue: 50.00m);

            migrationBuilder.AddColumn<string>(
                name: "WhatsappApiToken",
                table: "configuracoes_loja",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "WhatsappApiUrl",
                table: "configuracoes_loja",
                type: "character varying(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "WhatsappAutoAniversario",
                table: "configuracoes_loja",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "WhatsappAutoOsCriada",
                table: "configuracoes_loja",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "WhatsappAutoOsPronta",
                table: "configuracoes_loja",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "WhatsappAutoParcelaVencendo",
                table: "configuracoes_loja",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "WhatsappAutoPosVenda",
                table: "configuracoes_loja",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "WhatsappAutoRecall",
                table: "configuracoes_loja",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "WhatsappClientToken",
                table: "configuracoes_loja",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "WhatsappDiasAntesVencimento",
                table: "configuracoes_loja",
                type: "integer",
                nullable: false,
                defaultValue: 2);

            migrationBuilder.AddColumn<int>(
                name: "WhatsappHoraRotinaDiaria",
                table: "configuracoes_loja",
                type: "integer",
                nullable: false,
                defaultValue: 9);

            migrationBuilder.AddColumn<string>(
                name: "WhatsappInstancia",
                table: "configuracoes_loja",
                type: "character varying(150)",
                maxLength: 150,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "WhatsappMsgAniversarioTemplate",
                table: "configuracoes_loja",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "WhatsappMsgParcelaTemplate",
                table: "configuracoes_loja",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "WhatsappMsgPosVendaTemplate",
                table: "configuracoes_loja",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "WhatsappMsgRecallTemplate",
                table: "configuracoes_loja",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "WhatsappProvedor",
                table: "configuracoes_loja",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "MANUAL");

            migrationBuilder.AddColumn<DateTime>(
                name: "WhatsappUltimaRotinaDiaria",
                table: "configuracoes_loja",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "mensagens_whatsapp",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OticaId = table.Column<Guid>(type: "uuid", nullable: false),
                    Tipo = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    ClienteId = table.Column<Guid>(type: "uuid", nullable: true),
                    OrdemServicoId = table.Column<Guid>(type: "uuid", nullable: true),
                    ParcelaId = table.Column<Guid>(type: "uuid", nullable: true),
                    Telefone = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    Texto = table.Column<string>(type: "text", nullable: true),
                    Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Tentativas = table.Column<int>(type: "integer", nullable: false),
                    UltimoErro = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    ChaveDeduplicacao = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    CriadoEm = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ProximaTentativaEm = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    EnviadoEm = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_mensagens_whatsapp", x => x.Id);
                    table.ForeignKey(
                        name: "FK_mensagens_whatsapp_clientes_ClienteId",
                        column: x => x.ClienteId,
                        principalTable: "clientes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_mensagens_whatsapp_ordens_servico_OrdemServicoId",
                        column: x => x.OrdemServicoId,
                        principalTable: "ordens_servico",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_mensagens_whatsapp_oticas_OticaId",
                        column: x => x.OticaId,
                        principalTable: "oticas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_mensagens_whatsapp_ClienteId",
                table: "mensagens_whatsapp",
                column: "ClienteId");

            migrationBuilder.CreateIndex(
                name: "IX_mensagens_whatsapp_OrdemServicoId",
                table: "mensagens_whatsapp",
                column: "OrdemServicoId");

            migrationBuilder.CreateIndex(
                name: "IX_mensagens_whatsapp_OticaId_ChaveDeduplicacao",
                table: "mensagens_whatsapp",
                columns: new[] { "OticaId", "ChaveDeduplicacao" });

            migrationBuilder.CreateIndex(
                name: "IX_mensagens_whatsapp_OticaId_CriadoEm",
                table: "mensagens_whatsapp",
                columns: new[] { "OticaId", "CriadoEm" });

            migrationBuilder.CreateIndex(
                name: "IX_mensagens_whatsapp_Status_ProximaTentativaEm",
                table: "mensagens_whatsapp",
                columns: new[] { "Status", "ProximaTentativaEm" });

            // =====================================================================================
            // CORREÇÃO DE DADOS LEGADOS: OSs gravadas na loja errada.
            // O antigo DatabaseSeeder (removido em 03/11/2026) reatribuía o OticaId das OSs por semelhança
            // de nome ("Matriz"), deixando OSs na matriz cujo CLIENTE e VENDEDORA são de uma filial.
            // Com os filtros globais de isolamento essas OSs ficariam invisíveis para a loja dona.
            // Regra (a mesma do código atual: "a OS pertence à loja da vendedora"):
            //   cliente e vendedora na MESMA loja, diferente da loja da OS, ambas da MESMA rede,
            //   e sem colisão de NumeroOS na loja de destino. Casos fora disso NÃO são tocados.
            // Cada OS movida ganha um registro em os_auditoria_logs.
            // =====================================================================================
            migrationBuilder.Sql("""
                CREATE TEMP TABLE _os_loja_corrigida ON COMMIT DROP AS
                SELECT o."Id", o."OticaId" AS antiga, c."OticaId" AS nova, o."VendedorId"
                FROM ordens_servico o
                JOIN clientes c ON c."Id" = o."ClienteId"
                JOIN usuarios u ON u."Id" = o."VendedorId"
                JOIN oticas lo ON lo."Id" = o."OticaId"
                JOIN oticas ln ON ln."Id" = c."OticaId"
                WHERE c."OticaId" = u."OticaId"
                  AND c."OticaId" <> o."OticaId"
                  AND COALESCE(lo."MatrizId", lo."Id") = COALESCE(ln."MatrizId", ln."Id")
                  AND NOT EXISTS (
                      SELECT 1 FROM ordens_servico x
                      WHERE x."OticaId" = c."OticaId" AND x."NumeroOS" = o."NumeroOS");

                INSERT INTO os_auditoria_logs ("Id", "OticaId", "OrdemServicoId", "UsuarioId", "DataAlteracao", "CampoAlterado", "ValorAntigo", "ValorNovo", "Descricao")
                SELECT gen_random_uuid(), t.nova, t."Id", t."VendedorId", now(), 'OticaId', t.antiga::text, t.nova::text,
                       'Correção automática (migração de isolamento): OS movida para a loja do cliente e da vendedora.'
                FROM _os_loja_corrigida t;

                UPDATE ordens_servico o SET "OticaId" = t.nova
                FROM _os_loja_corrigida t WHERE t."Id" = o."Id";

                UPDATE os_auditoria_logs l SET "OticaId" = o."OticaId"
                FROM ordens_servico o
                WHERE o."Id" = l."OrdemServicoId" AND l."OticaId" <> o."OticaId";
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "mensagens_whatsapp");

            migrationBuilder.DropColumn(
                name: "MeioPar",
                table: "os_financeiro");

            migrationBuilder.DropColumn(
                name: "percentual_meio_par",
                table: "lentes_tabela_precos");

            migrationBuilder.DropColumn(
                name: "PercentualMeioPar",
                table: "configuracoes_loja");

            migrationBuilder.DropColumn(
                name: "WhatsappApiToken",
                table: "configuracoes_loja");

            migrationBuilder.DropColumn(
                name: "WhatsappApiUrl",
                table: "configuracoes_loja");

            migrationBuilder.DropColumn(
                name: "WhatsappAutoAniversario",
                table: "configuracoes_loja");

            migrationBuilder.DropColumn(
                name: "WhatsappAutoOsCriada",
                table: "configuracoes_loja");

            migrationBuilder.DropColumn(
                name: "WhatsappAutoOsPronta",
                table: "configuracoes_loja");

            migrationBuilder.DropColumn(
                name: "WhatsappAutoParcelaVencendo",
                table: "configuracoes_loja");

            migrationBuilder.DropColumn(
                name: "WhatsappAutoPosVenda",
                table: "configuracoes_loja");

            migrationBuilder.DropColumn(
                name: "WhatsappAutoRecall",
                table: "configuracoes_loja");

            migrationBuilder.DropColumn(
                name: "WhatsappClientToken",
                table: "configuracoes_loja");

            migrationBuilder.DropColumn(
                name: "WhatsappDiasAntesVencimento",
                table: "configuracoes_loja");

            migrationBuilder.DropColumn(
                name: "WhatsappHoraRotinaDiaria",
                table: "configuracoes_loja");

            migrationBuilder.DropColumn(
                name: "WhatsappInstancia",
                table: "configuracoes_loja");

            migrationBuilder.DropColumn(
                name: "WhatsappMsgAniversarioTemplate",
                table: "configuracoes_loja");

            migrationBuilder.DropColumn(
                name: "WhatsappMsgParcelaTemplate",
                table: "configuracoes_loja");

            migrationBuilder.DropColumn(
                name: "WhatsappMsgPosVendaTemplate",
                table: "configuracoes_loja");

            migrationBuilder.DropColumn(
                name: "WhatsappMsgRecallTemplate",
                table: "configuracoes_loja");

            migrationBuilder.DropColumn(
                name: "WhatsappProvedor",
                table: "configuracoes_loja");

            migrationBuilder.DropColumn(
                name: "WhatsappUltimaRotinaDiaria",
                table: "configuracoes_loja");
        }
    }
}
