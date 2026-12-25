using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Migrations.Operations;
using Oqtane.Databases.Interfaces;
using Oqtane.Migrations;
using GIBS.Module.Shop.Migrations.EntityBuilders;
using GIBS.Module.Shop.Repository;

namespace GIBS.Module.Shop.Migrations
{
    [DbContext(typeof(ShopContext))]
    [Migration("GIBS.Module.Shop.01.00.00.00")]
    public class InitializeModule : MultiDatabaseMigration
    {
        public InitializeModule(IDatabase database) : base(database)
        {
        }

        protected override void Up(MigrationBuilder migrationBuilder)
        {
            var product = new ShopEntityBuilder(migrationBuilder, ActiveDatabase);
            product.Create();
            product.AddIndex("IX_GIBSShop_Product_ModuleId_IsActive", new[] { "ModuleId", "IsActive" });

            var cartItem = new CartItemEntityBuilder(migrationBuilder, ActiveDatabase);
            cartItem.Create();
            AddQuantityConstraint(migrationBuilder, "GIBSShop_CartItem");
            cartItem.AddIndex("IX_GIBSShop_CartItem_ModuleId_CartToken", new[] { "ModuleId", "CartToken" });
            cartItem.AddIndex("IX_GIBSShop_CartItem_ProductId", "ProductId");

            var order = new OrderEntityBuilder(migrationBuilder, ActiveDatabase);
            order.Create();

            var orderItem = new OrderItemEntityBuilder(migrationBuilder, ActiveDatabase);
            orderItem.Create();
            AddQuantityConstraint(migrationBuilder, "GIBSShop_OrderItem");
            orderItem.AddIndex("IX_GIBSShop_OrderItem_OrderId", "OrderId");
        }

        private void AddQuantityConstraint(MigrationBuilder migrationBuilder, string tableName)
        {
            var table = (CreateTableOperation)migrationBuilder.Operations[migrationBuilder.Operations.Count - 1];
            table.CheckConstraints.Add(new AddCheckConstraintOperation
            {
                Name = ActiveDatabase.RewriteName($"CK_{tableName}_Quantity"),
                Table = ActiveDatabase.RewriteName(tableName),
                Sql = $"{ActiveDatabase.DelimitName(ActiveDatabase.RewriteName("Quantity"))} > 0"
            });
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            new OrderItemEntityBuilder(migrationBuilder, ActiveDatabase).Drop();
            new CartItemEntityBuilder(migrationBuilder, ActiveDatabase).Drop();
            new OrderEntityBuilder(migrationBuilder, ActiveDatabase).Drop();
            new ShopEntityBuilder(migrationBuilder, ActiveDatabase).Drop();
        }
    }
}
