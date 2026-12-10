using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Bolao.Infra.Persistencia.Migrations
{
    /// <inheritdoc />
    public partial class ResultadoDigitadoPorBolao : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_resultados_loteria_concurso",
                table: "resultados");

            migrationBuilder.AddColumn<Guid>(
                name: "bolao_id",
                table: "resultados",
                type: "uuid",
                nullable: true);

            // O digitado valia para todos os bolões do concurso: passa a valer só nos de quem digitou.
            migrationBuilder.Sql("""
                INSERT INTO resultados (id, bolao_id, loteria, concurso, dezenas, fonte, registrado_por_id, data_do_sorteio, corrige_a_reserva, registrado_em)
                SELECT gen_random_uuid(), b.id, r.loteria, r.concurso, r.dezenas, r.fonte, r.registrado_por_id, r.data_do_sorteio, r.corrige_a_reserva, r.registrado_em
                FROM resultados r
                JOIN boloes b ON b.loteria = r.loteria AND b.concurso = r.concurso AND b.prazo_para_jogos <= now()
                JOIN membros_do_grupo m ON m.grupo_id = b.grupo_id AND m.usuario_id = r.registrado_por_id AND m.papel IN ('Dono', 'Admin')
                WHERE r.fonte = 'Manual';
                DELETE FROM resultados WHERE fonte = 'Manual' AND bolao_id IS NULL;
                """);

            migrationBuilder.CreateIndex(
                name: "ix_resultados_bolao_id_loteria_concurso",
                table: "resultados",
                columns: new[] { "bolao_id", "loteria", "concurso" },
                unique: true,
                filter: "bolao_id IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "ix_resultados_loteria_concurso",
                table: "resultados",
                columns: new[] { "loteria", "concurso" },
                unique: true,
                filter: "bolao_id IS NULL");

            migrationBuilder.AddForeignKey(
                name: "fk_resultados_boloes_bolao_id",
                table: "resultados",
                column: "bolao_id",
                principalTable: "boloes",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_resultados_boloes_bolao_id",
                table: "resultados");

            migrationBuilder.DropIndex(
                name: "ix_resultados_bolao_id_loteria_concurso",
                table: "resultados");

            migrationBuilder.DropIndex(
                name: "ix_resultados_loteria_concurso",
                table: "resultados");

            // Antes só cabia um resultado por concurso.
            migrationBuilder.Sql("DELETE FROM resultados WHERE bolao_id IS NOT NULL;");

            migrationBuilder.DropColumn(
                name: "bolao_id",
                table: "resultados");

            migrationBuilder.CreateIndex(
                name: "ix_resultados_loteria_concurso",
                table: "resultados",
                columns: new[] { "loteria", "concurso" },
                unique: true);
        }
    }
}
