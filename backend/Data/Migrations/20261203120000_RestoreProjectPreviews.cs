using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PortfolioApi.Data.Migrations;

public partial class RestoreProjectPreviews : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "ImageFileName",
            table: "Projects",
            type: "nvarchar(255)",
            maxLength: 255,
            nullable: true);

        migrationBuilder.Sql("""
            DECLARE @LegacyProjects TABLE
            (
                Title nvarchar(100) NOT NULL PRIMARY KEY,
                [Type] nvarchar(50) NOT NULL,
                [Description] nvarchar(2000) NOT NULL,
                ImageFileName nvarchar(255) NOT NULL
            );

            INSERT INTO @LegacyProjects (Title, [Type], [Description], ImageFileName)
            VALUES
                (N'Task management platform', N'applicatie',
                 N'Een applicatie voor het maken van projecten, verdelen van taken en volgen van de voortgang.',
                 N'task-management.png'),
                (N'Event booking application', N'applicatie',
                 N'Een applicatie waarin gebruikers evenementen bekijken, plaatsen reserveren en boekingen beheren.',
                 N'event-booking.png'),
                (N'Inventory dashboard', N'dashboard',
                 N'Een dashboard voor productbeheer, voorraadupdates en meldingen bij lage voorraad.',
                 N'inventory-dashboard.png');

            UPDATE project
            SET ImageFileName = legacy.ImageFileName
            FROM Projects AS project
            JOIN @LegacyProjects AS legacy ON legacy.Title = project.Title
            WHERE project.ImageFileName IS NULL;

            INSERT INTO Projects (Title, [Type], [Description], ImageFileName)
            SELECT legacy.Title, legacy.[Type], legacy.[Description], legacy.ImageFileName
            FROM @LegacyProjects AS legacy
            WHERE NOT EXISTS (SELECT 1 FROM Projects AS project WHERE project.Title = legacy.Title);
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(name: "ImageFileName", table: "Projects");
    }
}
