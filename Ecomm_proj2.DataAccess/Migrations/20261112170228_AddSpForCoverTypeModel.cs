using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Ecomm_proj2.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class AddSpForCoverTypeModel : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            //**** Cover Type SP
            migrationBuilder.Sql(@"CREATE PROCEDURE SP_CreateCoverType
	                             @name varchar(50)
                                 AS
	                             insert GetCoverTypes values(@name)");

            migrationBuilder.Sql(@"CREATE PROCEDURE SP_UpdateCoverType
                                 @id int,
                                 @name varchar(50)
                                 AS
                                 update GetCoverTypes set name=@name where id=@id");
            migrationBuilder.Sql(@"CREATE PROCEDURE SP_DeleteCoverType
                                 @id int
                                 As
                                 delete from GetCoverTypes where id=@id");
            migrationBuilder.Sql(@"CREATE PROCEDURE SP_GetCoverTypes
                                 AS
                                 select * from GetCoverTypes");
            migrationBuilder.Sql(@"CREATE PROCEDURE SP_GetCoverType
                                 @id int
                                 AS
                                 select * from GetCoverTypes where id=@id");



            //****
            migrationBuilder.AlterColumn<string>(
                name: "ImageUrl",
                table: "Products",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "ImageUrl",
                table: "Products",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);
        }
    }
}
