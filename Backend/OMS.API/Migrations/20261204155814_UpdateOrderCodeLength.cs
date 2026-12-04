using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OMS.API.Migrations
{
    /// <inheritdoc />
    public partial class UpdateOrderCodeLength : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "Code",
                table: "Orders",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: false,
                defaultValueSql: "CONCAT('ORD', FORMAT(NEXT VALUE FOR dbo.OrderSequence, '000000'))",
                oldClrType: typeof(string),
                oldType: "nvarchar(30)",
                oldMaxLength: 30,
                oldDefaultValueSql: "CONCAT('ORD', FORMAT(NEXT VALUE FOR dbo.OrderSequence, '000000'))");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "Code",
                table: "Orders",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: false,
                defaultValueSql: "CONCAT('ORD', FORMAT(NEXT VALUE FOR dbo.OrderSequence, '000000'))",
                oldClrType: typeof(string),
                oldType: "nvarchar(50)",
                oldMaxLength: 50,
                oldDefaultValueSql: "CONCAT('ORD', FORMAT(NEXT VALUE FOR dbo.OrderSequence, '000000'))");
        }
    }
}
