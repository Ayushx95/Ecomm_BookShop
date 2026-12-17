using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Ecomm_proj2.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class FixCoverTypeStoredProcedures : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
        CREATE OR ALTER PROCEDURE SP_CreateCoverType
            @name varchar(50)
        AS
        BEGIN
            INSERT INTO dbo.CoverTypes (Name)
            VALUES (@name)
        END
    ");

            migrationBuilder.Sql(@"
        CREATE OR ALTER PROCEDURE SP_UpdateCoverType
            @id int,
            @name varchar(50)
        AS
        BEGIN
            UPDATE dbo.CoverTypes
            SET Name = @name
            WHERE Id = @id
        END
    ");

            migrationBuilder.Sql(@"
        CREATE OR ALTER PROCEDURE SP_DeleteCoverType
            @id int
        AS
        BEGIN
            DELETE FROM dbo.CoverTypes
            WHERE Id = @id
        END
    ");

            migrationBuilder.Sql(@"
        CREATE OR ALTER PROCEDURE SP_GetCoverTypes
        AS
        BEGIN
            SELECT * FROM dbo.CoverTypes
        END
    ");

            migrationBuilder.Sql(@"
        CREATE OR ALTER PROCEDURE SP_GetCoverType
            @id int
        AS
        BEGIN
            SELECT * FROM dbo.CoverTypes
            WHERE Id = @id
        END
    ");
        
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP PROCEDURE IF EXISTS SP_CreateCoverType");
            migrationBuilder.Sql("DROP PROCEDURE IF EXISTS SP_UpdateCoverType");
            migrationBuilder.Sql("DROP PROCEDURE IF EXISTS SP_DeleteCoverType");
            migrationBuilder.Sql("DROP PROCEDURE IF EXISTS SP_GetCoverTypes");
            migrationBuilder.Sql("DROP PROCEDURE IF EXISTS SP_GetCoverType");
        }
    }
}
