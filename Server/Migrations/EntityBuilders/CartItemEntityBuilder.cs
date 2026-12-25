using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Migrations.Operations;
using Microsoft.EntityFrameworkCore.Migrations.Operations.Builders;
using Oqtane.Databases.Interfaces;
using Oqtane.Migrations;
using Oqtane.Migrations.EntityBuilders;

namespace GIBS.Module.Shop.Migrations.EntityBuilders
{
    public class CartItemEntityBuilder : AuditableBaseEntityBuilder<CartItemEntityBuilder>
    {
        private const string _entityTableName = "GIBSShop_CartItem";
        private readonly PrimaryKey<CartItemEntityBuilder> _primaryKey = new("PK_GIBSShop_CartItem", x => x.CartItemId);
        private readonly ForeignKey<CartItemEntityBuilder> _productForeignKey = new("FK_GIBSShop_CartItem_Product", x => x.ProductId, "GIBSShop_Product", "ProductId", ReferentialAction.Cascade);

        public CartItemEntityBuilder(MigrationBuilder migrationBuilder, IDatabase database) : base(migrationBuilder, database)
        {
            EntityTableName = _entityTableName;
            PrimaryKey = _primaryKey;
            ForeignKeys.Add(_productForeignKey);
        }

        protected override CartItemEntityBuilder BuildTable(ColumnsBuilder table)
        {
            CartItemId = AddAutoIncrementColumn(table, "CartItemId");
            ModuleId = AddIntegerColumn(table, "ModuleId");
            CartToken = AddStringColumn(table, "CartToken", 64, true);
            UserId = AddIntegerColumn(table, "UserId", true);
            ProductId = AddIntegerColumn(table, "ProductId");
            Quantity = AddIntegerColumn(table, "Quantity");
            AddAuditableColumns(table);
            return this;
        }

        public OperationBuilder<AddColumnOperation> CartItemId { get; set; }
        public OperationBuilder<AddColumnOperation> ModuleId { get; set; }
        public OperationBuilder<AddColumnOperation> CartToken { get; set; }
        public OperationBuilder<AddColumnOperation> UserId { get; set; }
        public OperationBuilder<AddColumnOperation> ProductId { get; set; }
        public OperationBuilder<AddColumnOperation> Quantity { get; set; }
    }
}
