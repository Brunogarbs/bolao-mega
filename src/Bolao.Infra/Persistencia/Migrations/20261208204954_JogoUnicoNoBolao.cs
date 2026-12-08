using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Bolao.Infra.Persistencia.Migrations
{
    /// <inheritdoc />
    public partial class JogoUnicoNoBolao : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_jogos_bolao_id_chave",
                table: "jogos");

            migrationBuilder.CreateIndex(
                name: "ix_jogos_bolao_id_chave",
                table: "jogos",
                columns: new[] { "bolao_id", "chave" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_jogos_bolao_id_chave",
                table: "jogos");

            migrationBuilder.CreateIndex(
                name: "ix_jogos_bolao_id_chave",
                table: "jogos",
                columns: new[] { "bolao_id", "chave" });
        }
    }
}
