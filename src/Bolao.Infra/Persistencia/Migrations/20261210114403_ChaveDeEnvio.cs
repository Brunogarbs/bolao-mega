using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Bolao.Infra.Persistencia.Migrations
{
    /// <inheritdoc />
    public partial class ChaveDeEnvio : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_comprovantes_enviado_por_id",
                table: "comprovantes");

            migrationBuilder.DropIndex(
                name: "ix_boloes_criado_por_id",
                table: "boloes");

            migrationBuilder.AddColumn<Guid>(
                name: "chave_de_envio",
                table: "comprovantes",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "chave_de_envio",
                table: "boloes",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "ix_comprovantes_enviado_por_id_bolao_id_chave_de_envio",
                table: "comprovantes",
                columns: new[] { "enviado_por_id", "bolao_id", "chave_de_envio" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_boloes_criado_por_id_chave_de_envio",
                table: "boloes",
                columns: new[] { "criado_por_id", "chave_de_envio" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_comprovantes_enviado_por_id_bolao_id_chave_de_envio",
                table: "comprovantes");

            migrationBuilder.DropIndex(
                name: "ix_boloes_criado_por_id_chave_de_envio",
                table: "boloes");

            migrationBuilder.DropColumn(
                name: "chave_de_envio",
                table: "comprovantes");

            migrationBuilder.DropColumn(
                name: "chave_de_envio",
                table: "boloes");

            migrationBuilder.CreateIndex(
                name: "ix_comprovantes_enviado_por_id",
                table: "comprovantes",
                column: "enviado_por_id");

            migrationBuilder.CreateIndex(
                name: "ix_boloes_criado_por_id",
                table: "boloes",
                column: "criado_por_id");
        }
    }
}
