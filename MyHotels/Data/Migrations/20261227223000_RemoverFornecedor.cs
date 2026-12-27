using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MyHotels.Data.Migrations
{
    /// <inheritdoc />
    public partial class RemoverFornecedor : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Alojamentos_AspNetUsers_FornecedorId",
                table: "Alojamentos");

            migrationBuilder.DropIndex(
                name: "IX_Alojamentos_FornecedorId",
                table: "Alojamentos");

            migrationBuilder.DropColumn(
                name: "FornecedorId",
                table: "Alojamentos");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "FornecedorId",
                table: "Alojamentos",
                type: "nvarchar(450)",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Alojamentos_FornecedorId",
                table: "Alojamentos",
                column: "FornecedorId");

            migrationBuilder.AddForeignKey(
                name: "FK_Alojamentos_AspNetUsers_FornecedorId",
                table: "Alojamentos",
                column: "FornecedorId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }
    }
}
