using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Bolao.Infra.Persistencia.Migrations
{
    /// <inheritdoc />
    public partial class PixEBilhetes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "caminho_no_storage",
                table: "comprovantes");

            migrationBuilder.AddColumn<string>(
                name: "chave_pix",
                table: "boloes",
                type: "character varying(77)",
                maxLength: 77,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "recebedor_do_pix",
                table: "boloes",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "tipo_da_chave_pix",
                table: "boloes",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "arquivos_dos_comprovantes",
                columns: table => new
                {
                    comprovante_id = table.Column<Guid>(type: "uuid", nullable: false),
                    conteudo = table.Column<byte[]>(type: "bytea", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_arquivos_dos_comprovantes", x => x.comprovante_id);
                    table.ForeignKey(
                        name: "fk_arquivos_dos_comprovantes_comprovantes_comprovante_id",
                        column: x => x.comprovante_id,
                        principalTable: "comprovantes",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "arquivos_dos_comprovantes");

            migrationBuilder.DropColumn(
                name: "chave_pix",
                table: "boloes");

            migrationBuilder.DropColumn(
                name: "recebedor_do_pix",
                table: "boloes");

            migrationBuilder.DropColumn(
                name: "tipo_da_chave_pix",
                table: "boloes");

            migrationBuilder.AddColumn<string>(
                name: "caminho_no_storage",
                table: "comprovantes",
                type: "character varying(500)",
                maxLength: 500,
                nullable: false,
                defaultValue: "");
        }
    }
}
