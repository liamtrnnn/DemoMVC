using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DemoMVC.Migrations
{
    /// <inheritdoc />
    public partial class DiversifySeedStudentData : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DECLARE @Student AS TABLE (StudentCode nvarchar(10), Number int);

                INSERT INTO @Student(StudentCode, Number)
                SELECT [StudentCode],
                       TRY_CONVERT(int, SUBSTRING([StudentCode], 7, 4))
                FROM [Students]
                WHERE [StudentCode] LIKE '202105%' AND LEN([StudentCode]) = 10;

                UPDATE s
                SET s.[DateOfBirth] = DATEFROMPARTS(
                        1998 + ((x.Number * 7) % 8),
                        1 + ((x.Number * 5) % 12),
                        1 + ((x.Number * 13) % 28))
                FROM [Students] s
                INNER JOIN @Student x ON x.StudentCode = s.StudentCode
                WHERE x.Number BETWEEN 1 AND 100;

                UPDATE s
                SET s.[Email] =
                    LOWER(s.[StudentCode]) + '@student.humg.edu.vn'
                FROM [Students] s
                INNER JOIN @Student x ON x.StudentCode = s.StudentCode
                WHERE x.Number BETWEEN 1 AND 100;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {

        }
    }
}
