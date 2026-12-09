using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Bolao.Infra.Persistencia.Migrations
{
    /// <inheritdoc />
    public partial class BolaoComPessoasProprias : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_boloes_grupo_id",
                table: "boloes");

            // Grupo que jogava vários bolões: o mais antigo fica com o grupo original (e os convites dele) e cada
            // um dos outros ganha uma cópia com as mesmas pessoas e papéis. O Id da cópia é o do próprio bolão.
            migrationBuilder.Sql("""
                CREATE TEMP TABLE boloes_a_separar ON COMMIT DROP AS
                SELECT id, grupo_id FROM (
                    SELECT id, grupo_id, row_number() OVER (PARTITION BY grupo_id ORDER BY criado_em, id) AS ordem FROM boloes
                ) b WHERE ordem > 1;

                INSERT INTO grupos (id, nome, dono_id, criado_em)
                SELECT s.id, g.nome, g.dono_id, g.criado_em FROM boloes_a_separar s JOIN grupos g ON g.id = s.grupo_id;

                INSERT INTO membros_do_grupo (id, grupo_id, usuario_id, papel, entrou_em)
                SELECT gen_random_uuid(), s.id, m.usuario_id, m.papel, m.entrou_em
                FROM boloes_a_separar s JOIN membros_do_grupo m ON m.grupo_id = s.grupo_id;

                UPDATE boloes b SET grupo_id = s.id FROM boloes_a_separar s WHERE b.id = s.id;
                UPDATE grupos g SET nome = b.nome FROM boloes b WHERE b.grupo_id = g.id;

                -- Jogos de outro tamanho nunca valeram (ficavam fora da conferência). Sem a marca, passariam a valer.
                DELETE FROM jogos WHERE precisa_de_ajuste;
                """);

            migrationBuilder.DropColumn(
                name: "precisa_de_ajuste",
                table: "jogos");

            migrationBuilder.CreateIndex(
                name: "ix_boloes_grupo_id",
                table: "boloes",
                column: "grupo_id",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_boloes_grupo_id",
                table: "boloes");

            migrationBuilder.AddColumn<bool>(
                name: "precisa_de_ajuste",
                table: "jogos",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateIndex(
                name: "ix_boloes_grupo_id",
                table: "boloes",
                column: "grupo_id");
        }
    }
}
