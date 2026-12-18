using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Bolao.Infra.Persistencia.Migrations
{
    /// <inheritdoc />
    public partial class PessoaSemConta : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<Guid>(
                name: "usuario_id",
                table: "participacoes",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AddColumn<string>(
                name: "nome",
                table: "participacoes",
                type: "character varying(60)",
                maxLength: 60,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "participacao_id",
                table: "convites",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "ck_participacoes_conta_ou_nome",
                table: "participacoes",
                sql: "(usuario_id is null) <> (nome is null)");

            migrationBuilder.CreateIndex(
                name: "ix_convites_participacao_id",
                table: "convites",
                column: "participacao_id");

            migrationBuilder.AddForeignKey(
                name: "fk_convites_participacoes_participacao_id",
                table: "convites",
                column: "participacao_id",
                principalTable: "participacoes",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_convites_participacoes_participacao_id",
                table: "convites");

            migrationBuilder.DropCheckConstraint(
                name: "ck_participacoes_conta_ou_nome",
                table: "participacoes");

            migrationBuilder.DropIndex(
                name: "ix_convites_participacao_id",
                table: "convites");

            migrationBuilder.DropColumn(
                name: "nome",
                table: "participacoes");

            migrationBuilder.DropColumn(
                name: "participacao_id",
                table: "convites");

            migrationBuilder.AlterColumn<Guid>(
                name: "usuario_id",
                table: "participacoes",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);
        }
    }
}
