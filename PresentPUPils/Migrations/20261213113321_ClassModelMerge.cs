using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PresentPUPils.Migrations
{
    /// <inheritdoc />
    public partial class ClassModelMerge : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_AttendanceRecords_ClassSections_ClassSectionId",
                table: "AttendanceRecords");

            migrationBuilder.DropForeignKey(
                name: "FK_AttendanceRecords_Students_StudentId",
                table: "AttendanceRecords");

            migrationBuilder.DropForeignKey(
                name: "FK_ClassEnrollments_AspNetUsers_UserId",
                table: "ClassEnrollments");

            migrationBuilder.DropTable(
                name: "Students");

            migrationBuilder.DropIndex(
                name: "IX_AttendanceSessions_ClassSectionId_SessionDate",
                table: "AttendanceSessions");

            migrationBuilder.RenameColumn(
                name: "UserId",
                table: "ClassEnrollments",
                newName: "StudentId");

            migrationBuilder.RenameIndex(
                name: "IX_ClassEnrollments_UserId",
                table: "ClassEnrollments",
                newName: "IX_ClassEnrollments_StudentId");

            migrationBuilder.RenameIndex(
                name: "IX_ClassEnrollments_ClassSectionId_UserId",
                table: "ClassEnrollments",
                newName: "IX_ClassEnrollments_ClassSectionId_StudentId");

            migrationBuilder.AddColumn<bool>(
                name: "IsSecretary",
                table: "ClassEnrollments",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AlterColumn<string>(
                name: "StudentId",
                table: "AttendanceRecords",
                type: "nvarchar(450)",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AddColumn<string>(
                name: "Course",
                table: "AspNetUsers",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "AttendanceStatuses",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    StudentId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    ClassSectionId = table.Column<int>(type: "int", nullable: false),
                    PresentCount = table.Column<int>(type: "int", nullable: false),
                    LateCount = table.Column<int>(type: "int", nullable: false),
                    AbsentCount = table.Column<int>(type: "int", nullable: false),
                    EffectiveAbsences = table.Column<int>(type: "int", nullable: false),
                    Level = table.Column<int>(type: "int", nullable: false),
                    StatusLabel = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    LastEvaluatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AttendanceStatuses", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AttendanceStatuses_AspNetUsers_StudentId",
                        column: x => x.StudentId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AttendanceStatuses_ClassSections_ClassSectionId",
                        column: x => x.ClassSectionId,
                        principalTable: "ClassSections",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AttendanceSessions_ClassSectionId",
                table: "AttendanceSessions",
                column: "ClassSectionId");

            migrationBuilder.CreateIndex(
                name: "IX_AttendanceStatuses_ClassSectionId_StudentId",
                table: "AttendanceStatuses",
                columns: new[] { "ClassSectionId", "StudentId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AttendanceStatuses_StudentId",
                table: "AttendanceStatuses",
                column: "StudentId");

            migrationBuilder.AddForeignKey(
                name: "FK_AttendanceRecords_AspNetUsers_StudentId",
                table: "AttendanceRecords",
                column: "StudentId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_AttendanceRecords_ClassSections_ClassSectionId",
                table: "AttendanceRecords",
                column: "ClassSectionId",
                principalTable: "ClassSections",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_ClassEnrollments_AspNetUsers_StudentId",
                table: "ClassEnrollments",
                column: "StudentId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_AttendanceRecords_AspNetUsers_StudentId",
                table: "AttendanceRecords");

            migrationBuilder.DropForeignKey(
                name: "FK_AttendanceRecords_ClassSections_ClassSectionId",
                table: "AttendanceRecords");

            migrationBuilder.DropForeignKey(
                name: "FK_ClassEnrollments_AspNetUsers_StudentId",
                table: "ClassEnrollments");

            migrationBuilder.DropTable(
                name: "AttendanceStatuses");

            migrationBuilder.DropIndex(
                name: "IX_AttendanceSessions_ClassSectionId",
                table: "AttendanceSessions");

            migrationBuilder.DropColumn(
                name: "IsSecretary",
                table: "ClassEnrollments");

            migrationBuilder.DropColumn(
                name: "Course",
                table: "AspNetUsers");

            migrationBuilder.RenameColumn(
                name: "StudentId",
                table: "ClassEnrollments",
                newName: "UserId");

            migrationBuilder.RenameIndex(
                name: "IX_ClassEnrollments_StudentId",
                table: "ClassEnrollments",
                newName: "IX_ClassEnrollments_UserId");

            migrationBuilder.RenameIndex(
                name: "IX_ClassEnrollments_ClassSectionId_StudentId",
                table: "ClassEnrollments",
                newName: "IX_ClassEnrollments_ClassSectionId_UserId");

            migrationBuilder.AlterColumn<int>(
                name: "StudentId",
                table: "AttendanceRecords",
                type: "int",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(450)");

            migrationBuilder.CreateTable(
                name: "Students",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Course = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    FirstName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    LastName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Section = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    StudentNumber = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Students", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AttendanceSessions_ClassSectionId_SessionDate",
                table: "AttendanceSessions",
                columns: new[] { "ClassSectionId", "SessionDate" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_AttendanceRecords_ClassSections_ClassSectionId",
                table: "AttendanceRecords",
                column: "ClassSectionId",
                principalTable: "ClassSections",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_AttendanceRecords_Students_StudentId",
                table: "AttendanceRecords",
                column: "StudentId",
                principalTable: "Students",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_ClassEnrollments_AspNetUsers_UserId",
                table: "ClassEnrollments",
                column: "UserId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
