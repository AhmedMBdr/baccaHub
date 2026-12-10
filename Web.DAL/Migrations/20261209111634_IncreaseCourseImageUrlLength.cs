using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Web.DAL.Migrations
{
    /// <summary>
    /// Intended to widen Course.ImageURL. The generated Up/Down below are empty,
    /// so applying this migration changes no schema yet. Re-scaffold it if the
    /// database column must actually grow.
    /// </summary>
    public partial class IncreaseCourseImageUrlLength : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {

        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {

        }
    }
}
