using Microsoft.EntityFrameworkCore;
using RETSYS.Domain.Entities;
using RETSYS.Infrastructure.Tenancy;

namespace RETSYS.Infrastructure.Data
{
    /// <summary>
    /// Contexto EF Core do RETSYS.
    ///
    /// ISOLAMENTO MULTI-ÓTICA (defesa em profundidade, ver docs/multi-tenancy.md):
    ///  1. Filtros globais (HasQueryFilter) em todas as entidades da ótica: nenhuma consulta devolve
    ///     dados de óticas fora de <see cref="ContextoTenant.OticasPermitidas"/>, mesmo que o controller
    ///     esqueça o "Where OticaId == ...".
    ///  2. <see cref="GuardiaoIsolamento"/> no SaveChanges: bloqueia inserir/alterar/excluir registros
    ///     de outra ótica e referenciar (FK) registros que o usuário não enxerga.
    ///  Sem ContextoTenant (testes/design-time) os filtros ficam desligados.
    /// </summary>
    public class ApplicationDbContext : DbContext, Microsoft.AspNetCore.DataProtection.EntityFrameworkCore.IDataProtectionKeyContext
    {
        private readonly ContextoTenant? _tenant;

        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
        {
        }

        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options, ContextoTenant tenant) : base(options)
        {
            _tenant = tenant;
        }

        /// <summary>Contexto de isolamento da requisição (nulo em testes/design-time).</summary>
        public ContextoTenant? Tenant => _tenant;

        // Membros lidos pelos filtros globais (o EF os parametriza a cada consulta desta instância)
        private bool FiltroDesligado => _tenant == null || _tenant.IgnorarFiltros;
        private Guid[] OticasPermitidasFiltro => _tenant?.OticasPermitidas ?? Array.Empty<Guid>();
        private Guid[] OticasCatalogoFiltro => _tenant?.OticasCatalogo ?? Array.Empty<Guid>();

        public override int SaveChanges(bool acceptAllChangesOnSuccess)
        {
            AntesDeSalvar();
            return base.SaveChanges(acceptAllChangesOnSuccess);
        }

        public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
        {
            AntesDeSalvar();
            return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
        }

        private void AntesDeSalvar()
        {
            ChangeTracker.DetectChanges();
            GatilhosWhatsapp.EnfileirarEventos(this);
            if (!FiltroDesligado)
            {
                new GuardiaoIsolamento(this, _tenant!).Validar();
            }
        }

        public DbSet<Otica> Oticas => Set<Otica>();
        public DbSet<Usuario> Usuarios => Set<Usuario>();
        public DbSet<Marca> Marcas => Set<Marca>();
        public DbSet<Armacao> Armacoes => Set<Armacao>();
        public DbSet<Lente> Lentes => Set<Lente>();
        public DbSet<LentePreco> LentesTabelaPrecos => Set<LentePreco>();
        public DbSet<Cliente> Clientes => Set<Cliente>();
        public DbSet<ReceitaCliente> ReceitasCliente => Set<ReceitaCliente>();
        public DbSet<VendaBalcao> VendasBalcao => Set<VendaBalcao>();
        public DbSet<ItemVendaBalcao> ItensVendaBalcao => Set<ItemVendaBalcao>();
        public DbSet<OrdemServico> OrdensServico => Set<OrdemServico>();
        public DbSet<OsReceita> OsReceitas => Set<OsReceita>();
        public DbSet<OsFinanceiro> OsFinanceiros => Set<OsFinanceiro>();
        public DbSet<ParcelaPagamento> ParcelasPagamento => Set<ParcelaPagamento>();
        public DbSet<ConfiguracaoLoja> ConfiguracoesLoja => Set<ConfiguracaoLoja>();

        public DbSet<ConfiguracaoComissao> ConfiguracoesComissao => Set<ConfiguracaoComissao>();
        public DbSet<Comissao> Comissoes => Set<Comissao>();
        public DbSet<FechamentoComissao> FechamentosComissao => Set<FechamentoComissao>();
        public DbSet<OsAuditoriaLog> OsAuditoriaLogs => Set<OsAuditoriaLog>();
        public DbSet<MensagemWhatsapp> MensagensWhatsapp => Set<MensagemWhatsapp>();
        public DbSet<CobrancaPagamento> CobrancasPagamento => Set<CobrancaPagamento>();

        /// <summary>
        /// Chaves do ASP.NET Data Protection (cookie de login e tokens de integração cifrados).
        /// Ficam no banco para sobreviver aos deploys. Não pertencem a nenhuma ótica.
        /// </summary>
        public DbSet<Microsoft.AspNetCore.DataProtection.EntityFrameworkCore.DataProtectionKey> DataProtectionKeys { get; set; } = null!;

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // OTICAS (Tenant)
            modelBuilder.Entity<Otica>(b =>
            {
                b.ToTable("oticas");
                b.HasKey(o => o.Id);
                b.Property(o => o.Nome).IsRequired().HasMaxLength(150);

                b.HasOne(o => o.Matriz)
                 .WithMany(m => m.Filiais)
                 .HasForeignKey(o => o.MatrizId)
                 .IsRequired(false)
                 .OnDelete(DeleteBehavior.Restrict);
            });

            // USUARIOS
            modelBuilder.Entity<Usuario>(b =>
            {
                b.ToTable("usuarios");
                b.HasKey(u => u.Id);
                b.Property(u => u.Nome).IsRequired().HasMaxLength(100);
                b.Property(u => u.Email).IsRequired().HasMaxLength(150);
                b.Property(u => u.SenhaHash).IsRequired();
                b.Property(u => u.FilialLoja).HasMaxLength(100);
                b.Property(u => u.Perfil).HasConversion<int>();
                b.Property(u => u.LimiteDesconto).HasPrecision(5, 2);
                b.Property(u => u.MetaMensal).HasPrecision(18, 2);
                b.Property(u => u.PercentualComissao).HasPrecision(5, 2);
                b.HasIndex(u => u.Email).IsUnique();

                b.HasOne(u => u.Otica)
                 .WithMany(o => o.Usuarios)
                 .HasForeignKey(u => u.OticaId)
                 .OnDelete(DeleteBehavior.Restrict);
            });

            // MARCAS
            modelBuilder.Entity<Marca>(b =>
            {
                b.ToTable("marcas");
                b.HasKey(m => m.Id);
                b.Property(m => m.Nome).IsRequired().HasMaxLength(100);
                b.Property(m => m.Descricao).HasMaxLength(250);

                b.HasOne(m => m.Otica)
                 .WithMany()
                 .HasForeignKey(m => m.OticaId)
                 .OnDelete(DeleteBehavior.Restrict);
            });

            // ARMACOES
            modelBuilder.Entity<Armacao>(b =>
            {
                b.ToTable("armacoes");
                b.HasKey(a => a.Id);
                b.Property(a => a.CodigoSku).IsRequired().HasMaxLength(50);
                b.Property(a => a.ModeloReferencia).IsRequired().HasMaxLength(100);
                b.Property(a => a.Cor).HasMaxLength(50);
                b.Property(a => a.Tamanho).HasMaxLength(50);
                b.Property(a => a.Material).HasMaxLength(100);
                b.Property(a => a.Formato).HasMaxLength(50).HasDefaultValue("Retangular");
                b.Property(a => a.Genero).HasMaxLength(30).HasDefaultValue("Unissex");
                b.Property(a => a.Aro).HasPrecision(4, 1);
                b.Property(a => a.Ponte).HasPrecision(4, 1);
                b.Property(a => a.Haste).HasPrecision(4, 1);
                b.Property(a => a.Fornecedor).HasMaxLength(100);
                b.Property(a => a.PrecoCusto).HasPrecision(18, 2);
                b.Property(a => a.PrecoVenda).HasPrecision(18, 2);

                b.HasOne(a => a.Marca)
                 .WithMany(m => m.Armacoes)
                 .HasForeignKey(a => a.MarcaId)
                 .OnDelete(DeleteBehavior.Restrict);

                b.HasOne(a => a.Otica)
                 .WithMany()
                 .HasForeignKey(a => a.OticaId)
                 .OnDelete(DeleteBehavior.Restrict);
            });

            // LENTES
            modelBuilder.Entity<Lente>(b =>
            {
                b.ToTable("lentes");
                b.HasKey(l => l.Id);
                b.Property(l => l.CodigoSku).IsRequired().HasMaxLength(50);
                b.Property(l => l.Laboratorio).IsRequired().HasMaxLength(100);
                b.Property(l => l.Tipo).IsRequired().HasMaxLength(50);
                b.Property(l => l.GraduacaoMin).HasPrecision(5, 2);
                b.Property(l => l.GraduacaoMax).HasPrecision(5, 2);

                b.HasMany(l => l.Precos)
                 .WithOne(lp => lp.Lente)
                 .HasForeignKey(lp => lp.LenteId)
                 .OnDelete(DeleteBehavior.Cascade);

                b.HasOne(l => l.Otica)
                 .WithMany()
                 .HasForeignKey(l => l.OticaId)
                 .OnDelete(DeleteBehavior.Restrict);
            });

            // LENTE_PRECO
            modelBuilder.Entity<LentePreco>(b =>
            {
                b.ToTable("lentes_tabela_precos");
                b.HasKey(lp => lp.Id);
                b.Property(lp => lp.IndiceRefracao).HasPrecision(4, 2);
                b.Property(lp => lp.PrecoCusto).HasPrecision(10, 2);
                b.Property(lp => lp.PrecoVenda).HasPrecision(10, 2);
                b.Property(lp => lp.Tratamento).HasMaxLength(100);
            });

            // CLIENTES
            modelBuilder.Entity<Cliente>(b =>
            {
                b.ToTable("clientes");
                b.HasKey(c => c.Id);
                b.Property(c => c.Nome).IsRequired().HasMaxLength(150);
                b.Property(c => c.CPF).IsRequired(false).HasMaxLength(14);
                b.Property(c => c.Telefone).IsRequired(false).HasMaxLength(20);
                b.Property(c => c.Logradouro).IsRequired(false).HasMaxLength(150);
                b.Property(c => c.Numero).IsRequired(false).HasMaxLength(10);
                b.Property(c => c.Complemento).HasMaxLength(60);
                b.Property(c => c.Bairro).IsRequired(false).HasMaxLength(80);
                b.Property(c => c.Cidade).IsRequired(false).HasMaxLength(80);
                b.Property(c => c.Estado).IsRequired(false).HasMaxLength(2);
                b.Property(c => c.Cep).IsRequired(false).HasMaxLength(9);
                b.Property(c => c.Convenio).HasMaxLength(100);
                b.Property(c => c.Email).HasMaxLength(150);
                b.Property(c => c.Observacoes).HasColumnType("text");

                // Campos de migração
                b.Property(c => c.NumeroOsAntiga).HasMaxLength(50);
                b.Property(c => c.ValorGasto).HasPrecision(10, 2);
                b.Property(c => c.ProdutoAdquirido).HasMaxLength(150);

                // Precisões da última receita
                b.Property(c => c.UltimaOdEsferico).HasPrecision(5, 2);
                b.Property(c => c.UltimaOdCilindrico).HasPrecision(5, 2);
                b.Property(c => c.UltimaOeEsferico).HasPrecision(5, 2);
                b.Property(c => c.UltimaOeCilindrico).HasPrecision(5, 2);
                b.Property(c => c.UltimaAdicao).HasPrecision(4, 2);
                b.Property(c => c.UltimaDnpOd).HasPrecision(4, 1);
                b.Property(c => c.UltimaDnpOe).HasPrecision(4, 1);
                b.Property(c => c.UltimaAlturaMontagem).HasPrecision(4, 1);

                b.HasOne(c => c.Otica)
                 .WithMany()
                 .HasForeignKey(c => c.OticaId)
                 .OnDelete(DeleteBehavior.Restrict);

                b.HasIndex(c => new { c.OticaId, c.CPF }).IsUnique();
            });

            // RECEITAS_CLIENTE (Histórico Clínico Especialista)
            modelBuilder.Entity<ReceitaCliente>(b =>
            {
                b.ToTable("receitas_cliente");
                b.HasKey(r => r.Id);
                b.Property(r => r.MedicoNome).IsRequired().HasMaxLength(150);
                b.Property(r => r.MedicoCrm).HasMaxLength(30);
                b.Property(r => r.MedicoTipo).HasMaxLength(30).IsRequired().HasDefaultValue("OFTALMOLOGISTA");
                b.Property(r => r.Clinica).HasMaxLength(150);
                b.Property(r => r.FotoReceitaUrl).HasMaxLength(500);
                b.Property(r => r.Observacoes).HasColumnType("text");

                b.Property(r => r.OdEsferico).HasPrecision(5, 2);
                b.Property(r => r.OdCilindrico).HasPrecision(5, 2);
                b.Property(r => r.OdDnp).HasPrecision(4, 1);
                b.Property(r => r.OdAltura).HasPrecision(4, 1);
                b.Property(r => r.OdPrisma).HasPrecision(4, 2);
                b.Property(r => r.OdBasePrisma).HasMaxLength(30);

                b.Property(r => r.OeEsferico).HasPrecision(5, 2);
                b.Property(r => r.OeCilindrico).HasPrecision(5, 2);
                b.Property(r => r.OeDnp).HasPrecision(4, 1);
                b.Property(r => r.OeAltura).HasPrecision(4, 1);
                b.Property(r => r.OePrisma).HasPrecision(4, 2);
                b.Property(r => r.OeBasePrisma).HasMaxLength(30);

                b.Property(r => r.Adicao).HasPrecision(4, 2);
                b.Property(r => r.Aro).HasPrecision(4, 1);
                b.Property(r => r.Ponte).HasPrecision(4, 1);
                b.Property(r => r.MaiorDiagonal).HasPrecision(4, 1);
                b.Property(r => r.AlturaVertical).HasPrecision(4, 1);

                b.Ignore(r => r.OdEsfericoPerto);
                b.Ignore(r => r.OeEsfericoPerto);
                b.Ignore(r => r.EstaVencida);
                b.Ignore(r => r.PrecisaRetornoAnual);

                b.HasOne(r => r.Cliente)
                 .WithMany(c => c.Receitas)
                 .HasForeignKey(r => r.ClienteId)
                 .OnDelete(DeleteBehavior.Cascade);

                b.HasOne(r => r.Otica)
                 .WithMany()
                 .HasForeignKey(r => r.OticaId)
                 .OnDelete(DeleteBehavior.Restrict);
            });

            // VENDAS_BALCAO (PDV Rápido)
            modelBuilder.Entity<VendaBalcao>(b =>
            {
                b.ToTable("vendas_balcao");
                b.HasKey(v => v.Id);
                b.Property(v => v.NumeroVenda).IsRequired().HasMaxLength(50);
                b.Property(v => v.ValorTotalBruto).HasPrecision(10, 2);
                b.Property(v => v.DescontoReais).HasPrecision(10, 2);
                b.Property(v => v.ValorTotalLiquido).HasPrecision(10, 2);
                b.Property(v => v.FormaPagamento).HasMaxLength(50).IsRequired();
                b.Property(v => v.Status).HasMaxLength(30).IsRequired().HasDefaultValue("CONCLUIDA");
                b.Property(v => v.LojaUnidade).HasMaxLength(100).IsRequired().HasDefaultValue("Matriz");
                b.Property(v => v.Observacoes).HasColumnType("text");

                b.HasOne(v => v.Otica)
                 .WithMany()
                 .HasForeignKey(v => v.OticaId)
                 .OnDelete(DeleteBehavior.Restrict);

                b.HasOne(v => v.Cliente)
                 .WithMany(c => c.VendasBalcao)
                 .HasForeignKey(v => v.ClienteId)
                 .IsRequired(false)
                 .OnDelete(DeleteBehavior.Restrict);

                b.HasOne(v => v.Vendedor)
                 .WithMany()
                 .HasForeignKey(v => v.VendedorId)
                 .IsRequired(false)
                 .OnDelete(DeleteBehavior.Restrict);

                b.HasIndex(v => new { v.OticaId, v.NumeroVenda }).IsUnique();
            });

            // ITENS_VENDA_BALCAO
            modelBuilder.Entity<ItemVendaBalcao>(b =>
            {
                b.ToTable("itens_venda_balcao");
                b.HasKey(i => i.Id);
                b.Property(i => i.TipoItem).HasMaxLength(50).IsRequired();
                b.Property(i => i.Descricao).HasMaxLength(200).IsRequired();
                b.Property(i => i.PrecoUnitario).HasPrecision(10, 2);
                b.Ignore(i => i.Subtotal);

                b.HasOne(i => i.VendaBalcao)
                 .WithMany(v => v.Itens)
                 .HasForeignKey(i => i.VendaBalcaoId)
                 .OnDelete(DeleteBehavior.Cascade);

                b.HasOne(i => i.Armacao)
                 .WithMany()
                 .HasForeignKey(i => i.ArmacaoId)
                 .IsRequired(false)
                 .OnDelete(DeleteBehavior.Restrict);
            });

            // ORDENS_SERVICO
            modelBuilder.Entity<OrdemServico>(b =>
            {
                b.ToTable("ordens_servico");
                b.HasKey(os => os.Id);
                b.Property(os => os.NumeroOS).IsRequired().HasMaxLength(50);
                b.Property(os => os.MedicoNome).HasMaxLength(100);
                b.Property(os => os.MedicoCrm).HasMaxLength(20);
                b.Property(os => os.Status).HasMaxLength(50).IsRequired();
                b.Property(os => os.EtapaLaboratorio).HasMaxLength(50).IsRequired().HasDefaultValue("BALCAO");
                b.Property(os => os.LaboratorioParceiro).HasMaxLength(100);
                b.Property(os => os.NumeroPedidoLaboratorio).HasMaxLength(100);
                b.Property(os => os.Observacoes).HasColumnType("text");
                b.Property(os => os.MedicoTipo).HasMaxLength(30).IsRequired().HasDefaultValue("NAO_ESPECIFICADO");

                b.Property(os => os.ArmacaoModeloManual).HasMaxLength(150);
                b.Property(os => os.LenteDescricaoManual).HasMaxLength(200);

                b.HasOne(os => os.Otica)
                 .WithMany()
                 .HasForeignKey(os => os.OticaId)
                 .OnDelete(DeleteBehavior.Restrict);

                b.HasOne(os => os.Cliente)
                 .WithMany(c => c.OrdensServico)
                 .HasForeignKey(os => os.ClienteId)
                 .OnDelete(DeleteBehavior.Restrict);

                b.HasOne(os => os.ReceitaCliente)
                 .WithMany()
                 .HasForeignKey(os => os.ReceitaClienteId)
                 .IsRequired(false)
                 .OnDelete(DeleteBehavior.SetNull);

                b.HasOne(os => os.Vendedor)
                 .WithMany()
                 .HasForeignKey(os => os.VendedorId)
                 .OnDelete(DeleteBehavior.Restrict);

                b.HasOne(os => os.PedidoLentePor)
                 .WithMany()
                 .HasForeignKey(os => os.PedidoLentePorId)
                 .IsRequired(false)
                 .OnDelete(DeleteBehavior.Restrict);

                b.HasOne(os => os.ConferidoLensometroPor)
                 .WithMany()
                 .HasForeignKey(os => os.ConferidoLensometroPorId)
                 .IsRequired(false)
                 .OnDelete(DeleteBehavior.Restrict);

                b.Property(os => os.UltimaEdicaoLog).HasMaxLength(250);

                b.HasIndex(os => new { os.OticaId, os.NumeroOS }).IsUnique();
            });

            // OS_RECEITA (1:1)
            modelBuilder.Entity<OsReceita>(b =>
            {
                b.ToTable("os_receita");
                b.HasKey(r => r.OsId);

                b.Property(r => r.OdEsferico).HasPrecision(5, 2);
                b.Property(r => r.OdCilindrico).HasPrecision(5, 2);
                b.Property(r => r.OeEsferico).HasPrecision(5, 2);
                b.Property(r => r.OeCilindrico).HasPrecision(5, 2);
                b.Property(r => r.Adicao).HasPrecision(4, 2);

                b.Property(r => r.DnpOd).HasPrecision(4, 1);
                b.Property(r => r.DnpOe).HasPrecision(4, 1);
                b.Property(r => r.AlturaMontagemOd).HasPrecision(4, 1);
                b.Property(r => r.AlturaMontagemOe).HasPrecision(4, 1);

                b.Property(r => r.Aro).HasPrecision(4, 1);
                b.Property(r => r.Dm).HasPrecision(4, 1);
                b.Property(r => r.Vert).HasPrecision(4, 1);
                b.Property(r => r.Po).HasPrecision(4, 1);
                b.Property(r => r.CoOd).HasPrecision(4, 1);
                b.Property(r => r.CoOe).HasPrecision(4, 1);

                b.Property(r => r.ObsReceita).HasColumnType("text");

                b.Ignore(r => r.OdEsfericoPerto);
                b.Ignore(r => r.OeEsfericoPerto);
                b.Ignore(r => r.OdCilindricoPerto);
                b.Ignore(r => r.OeCilindricoPerto);
                b.Ignore(r => r.OdEixoPerto);
                b.Ignore(r => r.OeEixoPerto);

                b.HasOne(r => r.OrdemServico)
                 .WithOne(os => os.Receita)
                 .HasForeignKey<OsReceita>(r => r.OsId)
                 .OnDelete(DeleteBehavior.Cascade);
            });

            // OS_FINANCEIRO (1:1)
            modelBuilder.Entity<OsFinanceiro>(b =>
            {
                b.ToTable("os_financeiro");
                b.HasKey(f => f.OsId);

                b.Property(f => f.ValorTotalBruto).HasPrecision(10, 2);
                b.Property(f => f.DescontoReais).HasPrecision(10, 2);
                b.Property(f => f.DescontoPercentual).HasPrecision(5, 2);
                b.Property(f => f.ValorTotalLiquido).HasPrecision(10, 2);
                b.Property(f => f.FormaPagamento).HasMaxLength(50).IsRequired();
                b.Property(f => f.ValorEntrada).HasPrecision(10, 2);
                b.Property(f => f.ValorRestante).HasPrecision(10, 2);
                b.Property(f => f.ValorArmacao).HasPrecision(10, 2).IsRequired();
                b.Property(f => f.ValorLente).HasPrecision(10, 2).IsRequired();
                b.Property(f => f.Parcelas).IsRequired(false);

                b.Property(f => f.ValorRecebidoRetirada).HasPrecision(10, 2);
                b.Property(f => f.FormaPagamentoRetirada).HasMaxLength(50);

                b.HasOne(f => f.OrdemServico)
                 .WithOne(os => os.Financeiro)
                 .HasForeignKey<OsFinanceiro>(f => f.OsId)
                 .OnDelete(DeleteBehavior.Cascade);

                b.HasOne(f => f.Armacao)
                 .WithMany()
                 .HasForeignKey(f => f.ArmacaoId)
                 .IsRequired(false)
                 .OnDelete(DeleteBehavior.Restrict);

                b.HasOne(f => f.LentePreco)
                 .WithMany()
                 .HasForeignKey(f => f.LentePrecoId)
                 .IsRequired(false)
                 .OnDelete(DeleteBehavior.Restrict);

                b.HasOne(f => f.ConferidoPor)
                 .WithMany()
                 .HasForeignKey(f => f.ConferidoPorId)
                 .IsRequired(false)
                 .OnDelete(DeleteBehavior.Restrict);

                b.HasOne(f => f.QuitacaoRegistradaPor)
                 .WithMany()
                 .HasForeignKey(f => f.QuitacaoRegistradaPorId)
                 .IsRequired(false)
                 .OnDelete(DeleteBehavior.Restrict);
            });

            // PARCELAS_PAGAMENTO
            modelBuilder.Entity<ParcelaPagamento>(b =>
            {
                b.ToTable("parcelas_pagamento");
                b.HasKey(p => p.Id);
                b.Property(p => p.DescricaoParcela).IsRequired().HasMaxLength(150);
                b.Property(p => p.Valor).HasPrecision(18, 2);
                b.Property(p => p.Metodo).HasConversion<string>().HasMaxLength(50);
                b.Property(p => p.NumeroCarne).HasMaxLength(50);
                b.Property(p => p.JurosAtraso).HasPrecision(10, 2);
                b.Property(p => p.MultaAtraso).HasPrecision(10, 2);
                b.Property(p => p.ValorPago).HasPrecision(10, 2);
                b.Property(p => p.ObservacaoPagamento).HasMaxLength(250);
                b.Ignore(p => p.DiasAtraso);

                b.HasOne(p => p.OrdemServico)
                 .WithMany(os => os.Parcelas)
                 .HasForeignKey(p => p.OrdemServicoId)
                 .OnDelete(DeleteBehavior.Cascade);
            });

            // CONFIGURACOES_LOJA
            modelBuilder.Entity<ConfiguracaoLoja>(b =>
            {
                b.ToTable("configuracoes_loja");
                b.HasKey(c => c.Id);
                b.Property(c => c.NomeLoja).HasMaxLength(100).IsRequired();
                b.Property(c => c.Cnpj).HasMaxLength(20);
                b.Property(c => c.PixApiKey).HasMaxLength(500);
                b.Property(c => c.WhatsappNumero).HasMaxLength(30);
                b.Property(c => c.WhatsappMsgCadastroTemplate).HasColumnType("text");
                b.Property(c => c.WhatsappMsgProntoTemplate).HasColumnType("text");
                b.Property(c => c.WhatsappMsgAniversarioTemplate).HasColumnType("text");
                b.Property(c => c.WhatsappMsgRecallTemplate).HasColumnType("text");
                b.Property(c => c.WhatsappMsgPosVendaTemplate).HasColumnType("text");
                b.Property(c => c.WhatsappMsgParcelaTemplate).HasColumnType("text");
                b.Property(c => c.PercentualMeioPar).HasPrecision(5, 2).HasDefaultValue(50.00m);
                b.Property(c => c.WhatsappProvedor).HasMaxLength(20).IsRequired().HasDefaultValue(ProvedoresWhatsapp.Manual);
                b.Property(c => c.WhatsappApiUrl).HasMaxLength(300);
                b.Property(c => c.WhatsappApiToken).HasMaxLength(500);
                b.Property(c => c.WhatsappInstancia).HasMaxLength(150);
                b.Property(c => c.WhatsappClientToken).HasMaxLength(500);
                b.Property(c => c.WhatsappHoraRotinaDiaria).HasDefaultValue(9);
                b.Property(c => c.WhatsappDiasAntesVencimento).HasDefaultValue(2);
                b.Ignore(c => c.WhatsappAutomacaoAtiva);
                b.Property(c => c.PixChave).HasMaxLength(150);
                b.Property(c => c.PixNomeRecebedor).HasMaxLength(60);
                b.Property(c => c.PixCidade).HasMaxLength(40);
                b.Property(c => c.MercadoPagoModoConexao).HasMaxLength(10);
                b.Property(c => c.MercadoPagoAccessToken).HasColumnType("text");
                b.Property(c => c.MercadoPagoRefreshToken).HasColumnType("text");
                b.Property(c => c.MercadoPagoUserId).HasMaxLength(40);
                b.Property(c => c.MercadoPagoContaNome).HasMaxLength(150);
                b.Property(c => c.MercadoPagoTerminalId).HasMaxLength(80);
                b.Property(c => c.MercadoPagoTerminalNome).HasMaxLength(120);
                b.Property(c => c.MercadoPagoParcelasMaximas).HasDefaultValue(12);
                b.Ignore(c => c.PixAtivo);

                b.HasOne(c => c.Otica)
                 .WithMany()
                 .HasForeignKey(c => c.OticaId)
                 .OnDelete(DeleteBehavior.Restrict);

                b.HasIndex(c => c.OticaId).IsUnique();
            });

            // MÓDULO DE COMISSIONAMENTO
            modelBuilder.Entity<ConfiguracaoComissao>(b =>
            {
                b.ToTable("configuracao_comissao");
                b.HasKey(cc => cc.Id);
                b.Property(cc => cc.PercentualComissao).HasPrecision(5, 2);
                b.Property(cc => cc.BaseCalculo).HasMaxLength(50).IsRequired();
                b.Property(cc => cc.MomentoGeracao).HasMaxLength(50).IsRequired();

                b.HasOne(cc => cc.UpdatedBy)
                 .WithMany()
                 .HasForeignKey(cc => cc.UpdatedById)
                 .OnDelete(DeleteBehavior.Restrict);
            });

            // COMISSOES
            modelBuilder.Entity<Comissao>(b =>
            {
                b.ToTable("comissoes");
                b.HasKey(c => c.Id);
                b.Property(c => c.ValorBase).HasPrecision(18, 2);
                b.Property(c => c.PercentualAplicado).HasPrecision(5, 2);
                b.Property(c => c.ValorComissao).HasPrecision(18, 2);
                b.Property(c => c.Status).HasMaxLength(30).IsRequired();
                b.Property(c => c.PeriodoReferencia).HasMaxLength(7).IsRequired();
                b.Property(c => c.Observacoes).HasMaxLength(250);

                b.HasOne(c => c.OrdemServico)
                 .WithMany()
                 .HasForeignKey(c => c.OrdemServicoId)
                 .OnDelete(DeleteBehavior.Restrict);

                b.HasOne(c => c.Vendedor)
                 .WithMany()
                 .HasForeignKey(c => c.VendedorId)
                 .OnDelete(DeleteBehavior.Restrict);
            });

            // FECHAMENTOS_COMISSAO
            modelBuilder.Entity<FechamentoComissao>(b =>
            {
                b.ToTable("fechamentos_comissao");
                b.HasKey(fc => fc.Id);
                b.Property(fc => fc.PeriodoReferencia).HasMaxLength(7).IsRequired();
                b.Property(fc => fc.TotalVendasBrutas).HasPrecision(18, 2);
                b.Property(fc => fc.TotalComissao).HasPrecision(18, 2);
                b.Property(fc => fc.Status).HasMaxLength(30).IsRequired();

                b.HasOne(fc => fc.Vendedor)
                 .WithMany()
                 .HasForeignKey(fc => fc.VendedorId)
                 .OnDelete(DeleteBehavior.Restrict);

                b.HasOne(fc => fc.FechadoPor)
                 .WithMany()
                 .HasForeignKey(fc => fc.FechadoPorId)
                 .OnDelete(DeleteBehavior.Restrict);
            });

            // OS_AUDITORIA_LOGS
            modelBuilder.Entity<OsAuditoriaLog>(b =>
            {
                b.ToTable("os_auditoria_logs");
                b.HasKey(a => a.Id);
                b.Property(a => a.CampoAlterado).IsRequired().HasMaxLength(100);
                b.Property(a => a.Descricao).IsRequired().HasMaxLength(500);

                b.HasOne(a => a.Otica)
                 .WithMany()
                 .HasForeignKey(a => a.OticaId)
                 .OnDelete(DeleteBehavior.Restrict);

                b.HasOne(a => a.OrdemServico)
                 .WithMany()
                 .HasForeignKey(a => a.OrdemServicoId)
                 .OnDelete(DeleteBehavior.Cascade);

                b.HasOne(a => a.Usuario)
                 .WithMany()
                 .HasForeignKey(a => a.UsuarioId)
                 .OnDelete(DeleteBehavior.Restrict);
            });

            // MENSAGENS_WHATSAPP (fila de envio automático)
            modelBuilder.Entity<MensagemWhatsapp>(b =>
            {
                b.ToTable("mensagens_whatsapp");
                b.HasKey(m => m.Id);
                b.Property(m => m.Tipo).HasMaxLength(30).IsRequired();
                b.Property(m => m.Status).HasMaxLength(20).IsRequired();
                b.Property(m => m.Telefone).HasMaxLength(30);
                b.Property(m => m.Texto).HasColumnType("text");
                b.Property(m => m.UltimoErro).HasMaxLength(1000);
                b.Property(m => m.ChaveDeduplicacao).HasMaxLength(150).IsRequired();

                b.HasOne(m => m.Otica)
                 .WithMany()
                 .HasForeignKey(m => m.OticaId)
                 .OnDelete(DeleteBehavior.Restrict);

                b.HasOne(m => m.Cliente)
                 .WithMany()
                 .HasForeignKey(m => m.ClienteId)
                 .IsRequired(false)
                 .OnDelete(DeleteBehavior.Cascade);

                b.HasOne(m => m.OrdemServico)
                 .WithMany()
                 .HasForeignKey(m => m.OrdemServicoId)
                 .IsRequired(false)
                 .OnDelete(DeleteBehavior.Cascade);

                b.HasIndex(m => new { m.Status, m.ProximaTentativaEm });
                b.HasIndex(m => new { m.OticaId, m.ChaveDeduplicacao });
                b.HasIndex(m => new { m.OticaId, m.CriadoEm });
            });

            // COBRANCAS_PAGAMENTO (Pix, link, maquininha)
            modelBuilder.Entity<CobrancaPagamento>(b =>
            {
                b.ToTable("cobrancas_pagamento");
                b.HasKey(c => c.Id);
                b.Property(c => c.Alvo).HasMaxLength(20).IsRequired();
                b.Property(c => c.Provedor).HasMaxLength(20).IsRequired();
                b.Property(c => c.Meio).HasMaxLength(20).IsRequired();
                b.Property(c => c.Status).HasMaxLength(20).IsRequired();
                b.Property(c => c.Valor).HasPrecision(10, 2);
                b.Property(c => c.ValorPago).HasPrecision(10, 2);
                b.Property(c => c.Descricao).HasMaxLength(250).IsRequired();
                b.Property(c => c.GatewayId).HasMaxLength(80);
                b.Property(c => c.GatewayPagamentoId).HasMaxLength(80);
                b.Property(c => c.GatewayStatusDetalhe).HasMaxLength(120);
                b.Property(c => c.PixCopiaECola).HasColumnType("text");
                b.Property(c => c.QrCodeBase64).HasColumnType("text");
                b.Property(c => c.LinkPagamento).HasMaxLength(500);
                b.Property(c => c.TerminalId).HasMaxLength(80);
                b.Property(c => c.TipoPagamento).HasMaxLength(40);
                b.Property(c => c.Bandeira).HasMaxLength(40);
                b.Property(c => c.CodigoAutorizacao).HasMaxLength(40);
                b.Property(c => c.Nsu).HasMaxLength(40);
                b.Property(c => c.UltimosDigitos).HasMaxLength(8);
                b.Property(c => c.UltimoErro).HasMaxLength(1000);
                b.Ignore(c => c.Finalizada);

                b.HasOne(c => c.Otica).WithMany().HasForeignKey(c => c.OticaId).OnDelete(DeleteBehavior.Restrict);
                b.HasOne(c => c.OrdemServico).WithMany().HasForeignKey(c => c.OrdemServicoId).IsRequired(false).OnDelete(DeleteBehavior.Restrict);
                b.HasOne(c => c.Parcela).WithMany().HasForeignKey(c => c.ParcelaId).IsRequired(false).OnDelete(DeleteBehavior.Restrict);
                b.HasOne(c => c.VendaBalcao).WithMany().HasForeignKey(c => c.VendaBalcaoId).IsRequired(false).OnDelete(DeleteBehavior.Restrict);

                b.HasIndex(c => new { c.OticaId, c.CriadoEm });
                b.HasIndex(c => c.GatewayId);
                b.HasIndex(c => c.GatewayPagamentoId);
                b.HasIndex(c => new { c.Status, c.CriadoEm });
            });

            ConfigurarFiltrosDeIsolamento(modelBuilder);
        }

        /// <summary>
        /// Filtros globais de isolamento por ótica. Valem para TODA consulta LINQ (inclusive Include,
        /// Any, Count, ExecuteUpdate/ExecuteDelete). Para desligar pontualmente use IgnoreQueryFilters()
        /// — e só em código que filtra a ótica explicitamente (login, rotinas internas).
        /// </summary>
        private void ConfigurarFiltrosDeIsolamento(ModelBuilder modelBuilder)
        {
            // Ótica: a própria rede + a matriz (nome da matriz/catálogo herdado)
            modelBuilder.Entity<Otica>().HasQueryFilter(o => FiltroDesligado || OticasCatalogoFiltro.Contains(o.Id));

            // Entidades com OticaId direto
            modelBuilder.Entity<Usuario>().HasQueryFilter(e => FiltroDesligado || OticasPermitidasFiltro.Contains(e.OticaId));
            modelBuilder.Entity<Marca>().HasQueryFilter(e => FiltroDesligado || OticasPermitidasFiltro.Contains(e.OticaId));
            modelBuilder.Entity<Armacao>().HasQueryFilter(e => FiltroDesligado || OticasPermitidasFiltro.Contains(e.OticaId));
            modelBuilder.Entity<Cliente>().HasQueryFilter(e => FiltroDesligado || OticasPermitidasFiltro.Contains(e.OticaId));
            modelBuilder.Entity<ReceitaCliente>().HasQueryFilter(e => FiltroDesligado || OticasPermitidasFiltro.Contains(e.OticaId));
            modelBuilder.Entity<VendaBalcao>().HasQueryFilter(e => FiltroDesligado || OticasPermitidasFiltro.Contains(e.OticaId));
            modelBuilder.Entity<OrdemServico>().HasQueryFilter(e => FiltroDesligado || OticasPermitidasFiltro.Contains(e.OticaId));
            modelBuilder.Entity<ConfiguracaoLoja>().HasQueryFilter(e => FiltroDesligado || OticasPermitidasFiltro.Contains(e.OticaId));
            modelBuilder.Entity<OsAuditoriaLog>().HasQueryFilter(e => FiltroDesligado || OticasPermitidasFiltro.Contains(e.OticaId));
            modelBuilder.Entity<MensagemWhatsapp>().HasQueryFilter(e => FiltroDesligado || OticasPermitidasFiltro.Contains(e.OticaId));
            modelBuilder.Entity<CobrancaPagamento>().HasQueryFilter(e => FiltroDesligado || OticasPermitidasFiltro.Contains(e.OticaId));

            // Catálogo de lentes: filiais leem a tabela da matriz (gravação continua restrita pelo Guardião)
            modelBuilder.Entity<Lente>().HasQueryFilter(e => FiltroDesligado || OticasCatalogoFiltro.Contains(e.OticaId));
            modelBuilder.Entity<LentePreco>().HasQueryFilter(e => FiltroDesligado || OticasCatalogoFiltro.Contains(e.Lente.OticaId));

            // Entidades filhas (sem OticaId próprio): herdam a ótica do registro pai
            modelBuilder.Entity<OsReceita>().HasQueryFilter(e => FiltroDesligado || OticasPermitidasFiltro.Contains(e.OrdemServico.OticaId));
            modelBuilder.Entity<OsFinanceiro>().HasQueryFilter(e => FiltroDesligado || OticasPermitidasFiltro.Contains(e.OrdemServico.OticaId));
            modelBuilder.Entity<ParcelaPagamento>().HasQueryFilter(e => FiltroDesligado || OticasPermitidasFiltro.Contains(e.OrdemServico.OticaId));
            modelBuilder.Entity<Comissao>().HasQueryFilter(e => FiltroDesligado || OticasPermitidasFiltro.Contains(e.OrdemServico.OticaId));
            modelBuilder.Entity<ItemVendaBalcao>().HasQueryFilter(e => FiltroDesligado || OticasPermitidasFiltro.Contains(e.VendaBalcao.OticaId));
            modelBuilder.Entity<FechamentoComissao>().HasQueryFilter(e => FiltroDesligado || OticasPermitidasFiltro.Contains(e.Vendedor.OticaId));
            modelBuilder.Entity<ConfiguracaoComissao>().HasQueryFilter(e => FiltroDesligado || OticasPermitidasFiltro.Contains(e.UpdatedBy.OticaId));
        }
    }
}
