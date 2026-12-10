using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Bolao.Infra.Persistencia.Migrations
{
    /// <summary>Remove a coluna que saiu do modelo em NomeDoGrupoForaDoModelo. Escrita à mão: o modelo não muda aqui.</summary>
    public partial class RemoveNomeDoGrupo : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(name: "nome", table: "grupos");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "nome", table: "grupos", type: "character varying(100)", maxLength: 100, nullable: false, defaultValue: "");
        }
    }
}
