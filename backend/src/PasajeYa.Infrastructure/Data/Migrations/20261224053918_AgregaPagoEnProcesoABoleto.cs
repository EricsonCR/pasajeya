using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PasajeYa.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AgregaPagoEnProcesoABoleto : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "PagoEnProcesoHasta",
                table: "Boletos",
                type: "datetime2",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "PagoEnProcesoHasta",
                table: "Boletos");
        }
    }
}
