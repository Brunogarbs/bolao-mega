using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Bolao.Infra.Persistencia.Migrations
{
    /// <inheritdoc />
    public partial class Inicial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "papeis",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    normalized_name = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    concurrency_stamp = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_papeis", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "precos_da_aposta",
                columns: table => new
                {
                    loteria = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    preco_da_aposta_simples = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: false),
                    atualizado_em = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_precos_da_aposta", x => x.loteria);
                    table.CheckConstraint("ck_precos_da_aposta_positivo", "preco_da_aposta_simples > 0");
                });

            migrationBuilder.CreateTable(
                name: "resultados",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    loteria = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    concurso = table.Column<int>(type: "integer", nullable: false),
                    dezenas = table.Column<int[]>(type: "integer[]", nullable: false),
                    fonte = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    data_do_sorteio = table.Column<DateOnly>(type: "date", nullable: true),
                    registrado_em = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_resultados", x => x.id);
                    table.CheckConstraint("ck_resultados_concurso", "concurso > 0");
                    table.CheckConstraint("ck_resultados_quantidade_de_dezenas", "cardinality(dezenas) = 6");
                });

            migrationBuilder.CreateTable(
                name: "usuarios",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    nome = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    user_name = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    normalized_user_name = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    email = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    normalized_email = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    email_confirmed = table.Column<bool>(type: "boolean", nullable: false),
                    password_hash = table.Column<string>(type: "text", nullable: true),
                    security_stamp = table.Column<string>(type: "text", nullable: true),
                    concurrency_stamp = table.Column<string>(type: "text", nullable: true),
                    phone_number = table.Column<string>(type: "text", nullable: true),
                    phone_number_confirmed = table.Column<bool>(type: "boolean", nullable: false),
                    two_factor_enabled = table.Column<bool>(type: "boolean", nullable: false),
                    lockout_end = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    lockout_enabled = table.Column<bool>(type: "boolean", nullable: false),
                    access_failed_count = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_usuarios", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "papel_claims",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    role_id = table.Column<Guid>(type: "uuid", nullable: false),
                    claim_type = table.Column<string>(type: "text", nullable: true),
                    claim_value = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_papel_claims", x => x.id);
                    table.ForeignKey(
                        name: "fk_papel_claims_papeis_role_id",
                        column: x => x.role_id,
                        principalTable: "papeis",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "grupos",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    nome = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    dono_id = table.Column<Guid>(type: "uuid", nullable: false),
                    criado_em = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_grupos", x => x.id);
                    table.ForeignKey(
                        name: "fk_grupos_usuarios_dono_id",
                        column: x => x.dono_id,
                        principalTable: "usuarios",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "usuario_claims",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    claim_type = table.Column<string>(type: "text", nullable: true),
                    claim_value = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_usuario_claims", x => x.id);
                    table.ForeignKey(
                        name: "fk_usuario_claims_usuarios_user_id",
                        column: x => x.user_id,
                        principalTable: "usuarios",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "usuario_logins",
                columns: table => new
                {
                    login_provider = table.Column<string>(type: "text", nullable: false),
                    provider_key = table.Column<string>(type: "text", nullable: false),
                    provider_display_name = table.Column<string>(type: "text", nullable: true),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_usuario_logins", x => new { x.login_provider, x.provider_key });
                    table.ForeignKey(
                        name: "fk_usuario_logins_usuarios_user_id",
                        column: x => x.user_id,
                        principalTable: "usuarios",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "usuario_papeis",
                columns: table => new
                {
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    role_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_usuario_papeis", x => new { x.user_id, x.role_id });
                    table.ForeignKey(
                        name: "fk_usuario_papeis_papeis_role_id",
                        column: x => x.role_id,
                        principalTable: "papeis",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_usuario_papeis_usuarios_user_id",
                        column: x => x.user_id,
                        principalTable: "usuarios",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "usuario_tokens",
                columns: table => new
                {
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    login_provider = table.Column<string>(type: "text", nullable: false),
                    name = table.Column<string>(type: "text", nullable: false),
                    value = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_usuario_tokens", x => new { x.user_id, x.login_provider, x.name });
                    table.ForeignKey(
                        name: "fk_usuario_tokens_usuarios_user_id",
                        column: x => x.user_id,
                        principalTable: "usuarios",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "boloes",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    grupo_id = table.Column<Guid>(type: "uuid", nullable: false),
                    nome = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    loteria = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    concurso = table.Column<int>(type: "integer", nullable: false),
                    dezenas_por_jogo = table.Column<int>(type: "integer", nullable: false),
                    preco_da_aposta_simples = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: false),
                    valor_por_pessoa = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    prazo_para_jogos = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    prazo_para_pagamento = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    criado_por_id = table.Column<Guid>(type: "uuid", nullable: false),
                    criado_em = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    valor_do_premio = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: true),
                    premio_informado_em = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_boloes", x => x.id);
                    table.CheckConstraint("ck_boloes_concurso", "concurso > 0");
                    table.CheckConstraint("ck_boloes_dezenas_por_jogo", "dezenas_por_jogo BETWEEN 6 AND 20");
                    table.CheckConstraint("ck_boloes_preco_da_aposta_simples", "preco_da_aposta_simples > 0");
                    table.CheckConstraint("ck_boloes_valor_por_pessoa", "valor_por_pessoa > 0");
                    table.ForeignKey(
                        name: "fk_boloes_grupos_grupo_id",
                        column: x => x.grupo_id,
                        principalTable: "grupos",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_boloes_usuarios_criado_por_id",
                        column: x => x.criado_por_id,
                        principalTable: "usuarios",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "convites",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    grupo_id = table.Column<Guid>(type: "uuid", nullable: false),
                    codigo = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    criado_por_id = table.Column<Guid>(type: "uuid", nullable: false),
                    criado_em = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    expira_em = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    revogado_em = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_convites", x => x.id);
                    table.ForeignKey(
                        name: "fk_convites_grupos_grupo_id",
                        column: x => x.grupo_id,
                        principalTable: "grupos",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_convites_usuarios_criado_por_id",
                        column: x => x.criado_por_id,
                        principalTable: "usuarios",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "membros_do_grupo",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    grupo_id = table.Column<Guid>(type: "uuid", nullable: false),
                    usuario_id = table.Column<Guid>(type: "uuid", nullable: false),
                    papel = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    entrou_em = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_membros_do_grupo", x => x.id);
                    table.ForeignKey(
                        name: "fk_membros_do_grupo_grupos_grupo_id",
                        column: x => x.grupo_id,
                        principalTable: "grupos",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_membros_do_grupo_usuarios_usuario_id",
                        column: x => x.usuario_id,
                        principalTable: "usuarios",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "comprovantes",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    bolao_id = table.Column<Guid>(type: "uuid", nullable: false),
                    nome_do_arquivo = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    tipo_de_conteudo = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    tamanho_em_bytes = table.Column<long>(type: "bigint", nullable: false),
                    caminho_no_storage = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    enviado_por_id = table.Column<Guid>(type: "uuid", nullable: false),
                    enviado_em = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_comprovantes", x => x.id);
                    table.ForeignKey(
                        name: "fk_comprovantes_boloes_bolao_id",
                        column: x => x.bolao_id,
                        principalTable: "boloes",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_comprovantes_usuarios_enviado_por_id",
                        column: x => x.enviado_por_id,
                        principalTable: "usuarios",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "participacoes",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    bolao_id = table.Column<Guid>(type: "uuid", nullable: false),
                    usuario_id = table.Column<Guid>(type: "uuid", nullable: false),
                    entrou_em = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    pago_em = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    premio_recebido_em = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_participacoes", x => x.id);
                    table.UniqueConstraint("ak_participacoes_id_bolao_id", x => new { x.id, x.bolao_id });
                    table.ForeignKey(
                        name: "fk_participacoes_boloes_bolao_id",
                        column: x => x.bolao_id,
                        principalTable: "boloes",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_participacoes_usuarios_usuario_id",
                        column: x => x.usuario_id,
                        principalTable: "usuarios",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "jogos",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    bolao_id = table.Column<Guid>(type: "uuid", nullable: false),
                    participacao_id = table.Column<Guid>(type: "uuid", nullable: false),
                    numero = table.Column<int>(type: "integer", nullable: false),
                    dezenas = table.Column<int[]>(type: "integer[]", nullable: false),
                    chave = table.Column<string>(type: "character varying(59)", maxLength: 59, nullable: false),
                    precisa_de_ajuste = table.Column<bool>(type: "boolean", nullable: false),
                    copiado_de_jogo_id = table.Column<Guid>(type: "uuid", nullable: true),
                    criado_em = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    atualizado_em = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_jogos", x => x.id);
                    table.CheckConstraint("ck_jogos_numero", "numero > 0");
                    table.CheckConstraint("ck_jogos_quantidade_de_dezenas", "cardinality(dezenas) BETWEEN 6 AND 20");
                    table.ForeignKey(
                        name: "fk_jogos_jogos_copiado_de_jogo_id",
                        column: x => x.copiado_de_jogo_id,
                        principalTable: "jogos",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "fk_jogos_participacoes_participacao_id_bolao_id",
                        columns: x => new { x.participacao_id, x.bolao_id },
                        principalTable: "participacoes",
                        principalColumns: new[] { "id", "bolao_id" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                table: "precos_da_aposta",
                columns: new[] { "loteria", "atualizado_em", "preco_da_aposta_simples" },
                values: new object[,]
                {
                    { "MegaDaVirada", new DateTimeOffset(new DateTime(2026, 12, 8, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 6.00m },
                    { "MegaSena", new DateTimeOffset(new DateTime(2026, 12, 8, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 6.00m }
                });

            migrationBuilder.CreateIndex(
                name: "ix_boloes_criado_por_id",
                table: "boloes",
                column: "criado_por_id");

            migrationBuilder.CreateIndex(
                name: "ix_boloes_grupo_id",
                table: "boloes",
                column: "grupo_id");

            migrationBuilder.CreateIndex(
                name: "ix_boloes_loteria_concurso",
                table: "boloes",
                columns: new[] { "loteria", "concurso" });

            migrationBuilder.CreateIndex(
                name: "ix_comprovantes_bolao_id",
                table: "comprovantes",
                column: "bolao_id");

            migrationBuilder.CreateIndex(
                name: "ix_comprovantes_enviado_por_id",
                table: "comprovantes",
                column: "enviado_por_id");

            migrationBuilder.CreateIndex(
                name: "ix_convites_codigo",
                table: "convites",
                column: "codigo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_convites_criado_por_id",
                table: "convites",
                column: "criado_por_id");

            migrationBuilder.CreateIndex(
                name: "ix_convites_grupo_id",
                table: "convites",
                column: "grupo_id");

            migrationBuilder.CreateIndex(
                name: "ix_grupos_dono_id",
                table: "grupos",
                column: "dono_id");

            migrationBuilder.CreateIndex(
                name: "ix_jogos_bolao_id_chave",
                table: "jogos",
                columns: new[] { "bolao_id", "chave" });

            migrationBuilder.CreateIndex(
                name: "ix_jogos_bolao_id_numero",
                table: "jogos",
                columns: new[] { "bolao_id", "numero" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_jogos_copiado_de_jogo_id",
                table: "jogos",
                column: "copiado_de_jogo_id");

            migrationBuilder.CreateIndex(
                name: "ix_jogos_participacao_id_bolao_id",
                table: "jogos",
                columns: new[] { "participacao_id", "bolao_id" });

            migrationBuilder.CreateIndex(
                name: "ix_membros_do_grupo_grupo_id_usuario_id",
                table: "membros_do_grupo",
                columns: new[] { "grupo_id", "usuario_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_membros_do_grupo_usuario_id",
                table: "membros_do_grupo",
                column: "usuario_id");

            migrationBuilder.CreateIndex(
                name: "ix_papeis_normalized_name",
                table: "papeis",
                column: "normalized_name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_papel_claims_role_id",
                table: "papel_claims",
                column: "role_id");

            migrationBuilder.CreateIndex(
                name: "ix_participacoes_bolao_id_usuario_id",
                table: "participacoes",
                columns: new[] { "bolao_id", "usuario_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_participacoes_usuario_id",
                table: "participacoes",
                column: "usuario_id");

            migrationBuilder.CreateIndex(
                name: "ix_resultados_loteria_concurso",
                table: "resultados",
                columns: new[] { "loteria", "concurso" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_usuario_claims_user_id",
                table: "usuario_claims",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "ix_usuario_logins_user_id",
                table: "usuario_logins",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "ix_usuario_papeis_role_id",
                table: "usuario_papeis",
                column: "role_id");

            migrationBuilder.CreateIndex(
                name: "ix_usuarios_normalized_email",
                table: "usuarios",
                column: "normalized_email",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_usuarios_normalized_user_name",
                table: "usuarios",
                column: "normalized_user_name",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "comprovantes");

            migrationBuilder.DropTable(
                name: "convites");

            migrationBuilder.DropTable(
                name: "jogos");

            migrationBuilder.DropTable(
                name: "membros_do_grupo");

            migrationBuilder.DropTable(
                name: "papel_claims");

            migrationBuilder.DropTable(
                name: "precos_da_aposta");

            migrationBuilder.DropTable(
                name: "resultados");

            migrationBuilder.DropTable(
                name: "usuario_claims");

            migrationBuilder.DropTable(
                name: "usuario_logins");

            migrationBuilder.DropTable(
                name: "usuario_papeis");

            migrationBuilder.DropTable(
                name: "usuario_tokens");

            migrationBuilder.DropTable(
                name: "participacoes");

            migrationBuilder.DropTable(
                name: "papeis");

            migrationBuilder.DropTable(
                name: "boloes");

            migrationBuilder.DropTable(
                name: "grupos");

            migrationBuilder.DropTable(
                name: "usuarios");
        }
    }
}
