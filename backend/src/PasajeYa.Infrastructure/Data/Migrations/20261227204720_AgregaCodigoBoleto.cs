using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PasajeYa.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AgregaCodigoBoleto : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "Codigo",
                table: "Boletos",
                type: "uniqueidentifier",
                nullable: false,
                defaultValueSql: "NEWID()");

            migrationBuilder.CreateIndex(
                name: "IX_Boletos_Codigo",
                table: "Boletos",
                column: "Codigo",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Boletos_Codigo",
                table: "Boletos");

            migrationBuilder.DropColumn(
                name: "Codigo",
                table: "Boletos");
        }
    }
}
