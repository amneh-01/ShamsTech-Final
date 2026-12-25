using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ShamsTech.Data.Migrations
{
    /// <inheritdoc />
    public partial class UpdateWeatherRecord : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "CloudCover",
                table: "WeatherRecords",
                type: "decimal(18,2)",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "Humidity",
                table: "WeatherRecords",
                type: "decimal(18,2)",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "PM10",
                table: "WeatherRecords",
                type: "decimal(18,2)",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "PM25",
                table: "WeatherRecords",
                type: "decimal(18,2)",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "Precipitation",
                table: "WeatherRecords",
                type: "decimal(18,2)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SolarImpact",
                table: "WeatherRecords",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "WindSpeed",
                table: "WeatherRecords",
                type: "decimal(18,2)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CloudCover",
                table: "WeatherRecords");

            migrationBuilder.DropColumn(
                name: "Humidity",
                table: "WeatherRecords");

            migrationBuilder.DropColumn(
                name: "PM10",
                table: "WeatherRecords");

            migrationBuilder.DropColumn(
                name: "PM25",
                table: "WeatherRecords");

            migrationBuilder.DropColumn(
                name: "Precipitation",
                table: "WeatherRecords");

            migrationBuilder.DropColumn(
                name: "SolarImpact",
                table: "WeatherRecords");

            migrationBuilder.DropColumn(
                name: "WindSpeed",
                table: "WeatherRecords");
        }
    }
}
