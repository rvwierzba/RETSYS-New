using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace RETSYS.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class PagamentosMercadoPagoPix : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "MercadoPagoAccessToken",
                table: "configuracoes_loja",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "MercadoPagoConectado",
                table: "configuracoes_loja",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTime>(
                name: "MercadoPagoConectadoEm",
                table: "configuracoes_loja",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "MercadoPagoContaNome",
                table: "configuracoes_loja",
                type: "character varying(150)",
                maxLength: 150,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "MercadoPagoModoConexao",
                table: "configuracoes_loja",
                type: "character varying(10)",
                maxLength: 10,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "MercadoPagoModoTeste",
                table: "configuracoes_loja",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "MercadoPagoParcelasMaximas",
                table: "configuracoes_loja",
                type: "integer",
                nullable: false,
                defaultValue: 12);

            migrationBuilder.AddColumn<string>(
                name: "MercadoPagoRefreshToken",
                table: "configuracoes_loja",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "MercadoPagoTerminalId",
                table: "configuracoes_loja",
                type: "character varying(80)",
                maxLength: 80,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "MercadoPagoTerminalNome",
                table: "configuracoes_loja",
                type: "character varying(120)",
                maxLength: 120,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "MercadoPagoTokenExpiraEm",
                table: "configuracoes_loja",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "MercadoPagoUserId",
                table: "configuracoes_loja",
                type: "character varying(40)",
                maxLength: 40,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PixChave",
                table: "configuracoes_loja",
                type: "character varying(150)",
                maxLength: 150,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PixCidade",
                table: "configuracoes_loja",
                type: "character varying(40)",
                maxLength: 40,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PixNomeRecebedor",
                table: "configuracoes_loja",
                type: "character varying(60)",
                maxLength: 60,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "cobrancas_pagamento",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OticaId = table.Column<Guid>(type: "uuid", nullable: false),
                    Alvo = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    OrdemServicoId = table.Column<Guid>(type: "uuid", nullable: true),
                    ParcelaId = table.Column<Guid>(type: "uuid", nullable: true),
                    VendaBalcaoId = table.Column<Guid>(type: "uuid", nullable: true),
                    Provedor = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Meio = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Valor = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: false),
                    Descricao = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: false),
                    Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    GatewayId = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: true),
                    GatewayPagamentoId = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: true),
                    GatewayStatusDetalhe = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: true),
                    PixCopiaECola = table.Column<string>(type: "text", nullable: true),
                    QrCodeBase64 = table.Column<string>(type: "text", nullable: true),
                    LinkPagamento = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    TerminalId = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: true),
                    TipoPagamento = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: true),
                    Bandeira = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: true),
                    Parcelas = table.Column<int>(type: "integer", nullable: true),
                    CodigoAutorizacao = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: true),
                    Nsu = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: true),
                    UltimosDigitos = table.Column<string>(type: "character varying(8)", maxLength: 8, nullable: true),
                    ValorPago = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: true),
                    CriadoEm = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ExpiraEm = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    AprovadaEm = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CriadoPorId = table.Column<Guid>(type: "uuid", nullable: true),
                    BaixaAplicada = table.Column<bool>(type: "boolean", nullable: false),
                    UltimoErro = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_cobrancas_pagamento", x => x.Id);
                    table.ForeignKey(
                        name: "FK_cobrancas_pagamento_ordens_servico_OrdemServicoId",
                        column: x => x.OrdemServicoId,
                        principalTable: "ordens_servico",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_cobrancas_pagamento_oticas_OticaId",
                        column: x => x.OticaId,
                        principalTable: "oticas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_cobrancas_pagamento_parcelas_pagamento_ParcelaId",
                        column: x => x.ParcelaId,
                        principalTable: "parcelas_pagamento",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_cobrancas_pagamento_vendas_balcao_VendaBalcaoId",
                        column: x => x.VendaBalcaoId,
                        principalTable: "vendas_balcao",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "DataProtectionKeys",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    FriendlyName = table.Column<string>(type: "text", nullable: true),
                    Xml = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DataProtectionKeys", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_cobrancas_pagamento_GatewayId",
                table: "cobrancas_pagamento",
                column: "GatewayId");

            migrationBuilder.CreateIndex(
                name: "IX_cobrancas_pagamento_GatewayPagamentoId",
                table: "cobrancas_pagamento",
                column: "GatewayPagamentoId");

            migrationBuilder.CreateIndex(
                name: "IX_cobrancas_pagamento_OrdemServicoId",
                table: "cobrancas_pagamento",
                column: "OrdemServicoId");

            migrationBuilder.CreateIndex(
                name: "IX_cobrancas_pagamento_OticaId_CriadoEm",
                table: "cobrancas_pagamento",
                columns: new[] { "OticaId", "CriadoEm" });

            migrationBuilder.CreateIndex(
                name: "IX_cobrancas_pagamento_ParcelaId",
                table: "cobrancas_pagamento",
                column: "ParcelaId");

            migrationBuilder.CreateIndex(
                name: "IX_cobrancas_pagamento_Status_CriadoEm",
                table: "cobrancas_pagamento",
                columns: new[] { "Status", "CriadoEm" });

            migrationBuilder.CreateIndex(
                name: "IX_cobrancas_pagamento_VendaBalcaoId",
                table: "cobrancas_pagamento",
                column: "VendaBalcaoId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "cobrancas_pagamento");

            migrationBuilder.DropTable(
                name: "DataProtectionKeys");

            migrationBuilder.DropColumn(
                name: "MercadoPagoAccessToken",
                table: "configuracoes_loja");

            migrationBuilder.DropColumn(
                name: "MercadoPagoConectado",
                table: "configuracoes_loja");

            migrationBuilder.DropColumn(
                name: "MercadoPagoConectadoEm",
                table: "configuracoes_loja");

            migrationBuilder.DropColumn(
                name: "MercadoPagoContaNome",
                table: "configuracoes_loja");

            migrationBuilder.DropColumn(
                name: "MercadoPagoModoConexao",
                table: "configuracoes_loja");

            migrationBuilder.DropColumn(
                name: "MercadoPagoModoTeste",
                table: "configuracoes_loja");

            migrationBuilder.DropColumn(
                name: "MercadoPagoParcelasMaximas",
                table: "configuracoes_loja");

            migrationBuilder.DropColumn(
                name: "MercadoPagoRefreshToken",
                table: "configuracoes_loja");

            migrationBuilder.DropColumn(
                name: "MercadoPagoTerminalId",
                table: "configuracoes_loja");

            migrationBuilder.DropColumn(
                name: "MercadoPagoTerminalNome",
                table: "configuracoes_loja");

            migrationBuilder.DropColumn(
                name: "MercadoPagoTokenExpiraEm",
                table: "configuracoes_loja");

            migrationBuilder.DropColumn(
                name: "MercadoPagoUserId",
                table: "configuracoes_loja");

            migrationBuilder.DropColumn(
                name: "PixChave",
                table: "configuracoes_loja");

            migrationBuilder.DropColumn(
                name: "PixCidade",
                table: "configuracoes_loja");

            migrationBuilder.DropColumn(
                name: "PixNomeRecebedor",
                table: "configuracoes_loja");
        }
    }
}
