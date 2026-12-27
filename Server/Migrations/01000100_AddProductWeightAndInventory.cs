using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Oqtane.Databases.Interfaces;
using Oqtane.Migrations;
using GIBS.Module.Shop.Migrations.EntityBuilders;
using GIBS.Module.Shop.Repository;

namespace GIBS.Module.Shop.Migrations
{
    [DbContext(typeof(ShopContext))]
    [Migration("GIBS.Module.Shop.01.00.01.00")]
    public class AddProductWeightAndInventory : MultiDatabaseMigration
    {
        public AddProductWeightAndInventory(IDatabase database) : base(database)
        {
        }

        protected override void Up(MigrationBuilder migrationBuilder)
        {
            var product = new ShopEntityBuilder(migrationBuilder, ActiveDatabase);
            product.AddIntegerColumn("WeightOunces", false, 0);
            product.AddIntegerColumn("Inventory", false, 0);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            var product = new ShopEntityBuilder(migrationBuilder, ActiveDatabase);
            product.DropColumn("Inventory");
            product.DropColumn("WeightOunces");
        }
    }
}
