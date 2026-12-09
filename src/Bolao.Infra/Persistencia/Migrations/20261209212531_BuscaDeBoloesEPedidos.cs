using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Bolao.Infra.Persistencia.Migrations
{
    /// <inheritdoc />
    public partial class BuscaDeBoloesEPedidos : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "aparece_na_busca",
                table: "boloes",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "codigo",
                table: "boloes",
                type: "character varying(8)",
                maxLength: 8,
                nullable: false,
                defaultValueSql: "upper(substr(replace(gen_random_uuid()::text, '-', ''), 1, 8))");

            migrationBuilder.AddColumn<string>(
                name: "nome_de_busca",
                table: "boloes",
                type: "character varying(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateTable(
                name: "pedidos_de_entrada",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    grupo_id = table.Column<Guid>(type: "uuid", nullable: false),
                    usuario_id = table.Column<Guid>(type: "uuid", nullable: false),
                    pedido_em = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    situacao = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    respondido_em = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    respondido_por_id = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_pedidos_de_entrada", x => x.id);
                    table.ForeignKey(
                        name: "fk_pedidos_de_entrada_grupos_grupo_id",
                        column: x => x.grupo_id,
                        principalTable: "grupos",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_pedidos_de_entrada_usuarios_respondido_por_id",
                        column: x => x.respondido_por_id,
                        principalTable: "usuarios",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "fk_pedidos_de_entrada_usuarios_usuario_id",
                        column: x => x.usuario_id,
                        principalTable: "usuarios",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_boloes_codigo",
                table: "boloes",
                column: "codigo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_pedidos_de_entrada_grupo_id_usuario_id",
                table: "pedidos_de_entrada",
                columns: new[] { "grupo_id", "usuario_id" },
                unique: true,
                filter: "situacao = 'Pendente'");

            migrationBuilder.CreateIndex(
                name: "ix_pedidos_de_entrada_respondido_por_id",
                table: "pedidos_de_entrada",
                column: "respondido_por_id");

            migrationBuilder.CreateIndex(
                name: "ix_pedidos_de_entrada_usuario_id_pedido_em",
                table: "pedidos_de_entrada",
                columns: new[] { "usuario_id", "pedido_em" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "pedidos_de_entrada");

            migrationBuilder.DropIndex(
                name: "ix_boloes_codigo",
                table: "boloes");

            migrationBuilder.DropColumn(
                name: "aparece_na_busca",
                table: "boloes");

            migrationBuilder.DropColumn(
                name: "codigo",
                table: "boloes");

            migrationBuilder.DropColumn(
                name: "nome_de_busca",
                table: "boloes");
        }
    }
}
