using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Bolao.Infra.Persistencia.Migrations
{
    /// <summary>
    /// Não muda o banco: só tira grupos.nome do modelo. A versão anterior da Api ainda cita a coluna nas consultas e segue
    /// no ar durante a troca, então a coluna só pode ser removida na publicação seguinte.
    /// </summary>
    public partial class NomeDoGrupoForaDoModelo : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
        }
    }
}
