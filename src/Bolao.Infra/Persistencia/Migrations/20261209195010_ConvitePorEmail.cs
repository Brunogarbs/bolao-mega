using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Bolao.Infra.Persistencia.Migrations
{
    /// <inheritdoc />
    public partial class ConvitePorEmail : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_convites_criado_por_id",
                table: "convites");

            migrationBuilder.AddColumn<Guid>(
                name: "convidado_id",
                table: "convites",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "enviado_por_email",
                table: "convites",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateIndex(
                name: "ix_convites_convidado_id",
                table: "convites",
                column: "convidado_id");

            migrationBuilder.CreateIndex(
                name: "ix_convites_criado_por_id_criado_em",
                table: "convites",
                columns: new[] { "criado_por_id", "criado_em" });

            migrationBuilder.AddForeignKey(
                name: "fk_convites_usuarios_convidado_id",
                table: "convites",
                column: "convidado_id",
                principalTable: "usuarios",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_convites_usuarios_convidado_id",
                table: "convites");

            migrationBuilder.DropIndex(
                name: "ix_convites_convidado_id",
                table: "convites");

            migrationBuilder.DropIndex(
                name: "ix_convites_criado_por_id_criado_em",
                table: "convites");

            migrationBuilder.DropColumn(
                name: "convidado_id",
                table: "convites");

            migrationBuilder.DropColumn(
                name: "enviado_por_email",
                table: "convites");

            migrationBuilder.CreateIndex(
                name: "ix_convites_criado_por_id",
                table: "convites",
                column: "criado_por_id");
        }
    }
}
