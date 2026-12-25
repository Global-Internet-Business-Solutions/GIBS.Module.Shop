using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Migrations.Operations;
using Microsoft.EntityFrameworkCore.Migrations.Operations.Builders;
using Oqtane.Databases.Interfaces;
using Oqtane.Migrations;
using Oqtane.Migrations.EntityBuilders;

namespace GIBS.Module.Shop.Migrations.EntityBuilders
{
    public class OrderItemEntityBuilder : AuditableBaseEntityBuilder<OrderItemEntityBuilder>
    {
        private const string _entityTableName = "GIBSShop_OrderItem";
        private readonly PrimaryKey<OrderItemEntityBuilder> _primaryKey = new("PK_GIBSShop_OrderItem", x => x.OrderItemId);
        private readonly ForeignKey<OrderItemEntityBuilder> _orderForeignKey = new("FK_GIBSShop_OrderItem_Order", x => x.OrderId, "GIBSShop_Order", "OrderId", ReferentialAction.Cascade);

        public OrderItemEntityBuilder(MigrationBuilder migrationBuilder, IDatabase database) : base(migrationBuilder, database)
        {
            EntityTableName = _entityTableName;
            PrimaryKey = _primaryKey;
            ForeignKeys.Add(_orderForeignKey);
        }

        protected override OrderItemEntityBuilder BuildTable(ColumnsBuilder table)
        {
            OrderItemId = AddAutoIncrementColumn(table, "OrderItemId");
            OrderId = AddIntegerColumn(table, "OrderId");
            ProductId = AddIntegerColumn(table, "ProductId", true);
            ProductName = AddStringColumn(table, "ProductName", 200);
            UnitPrice = AddDecimalColumn(table, "UnitPrice", 18, 2);
            Quantity = AddIntegerColumn(table, "Quantity");
            LineTotal = AddDecimalColumn(table, "LineTotal", 18, 2);
            AddAuditableColumns(table);
            return this;
        }

        public OperationBuilder<AddColumnOperation> OrderItemId { get; set; }
        public OperationBuilder<AddColumnOperation> OrderId { get; set; }
        public OperationBuilder<AddColumnOperation> ProductId { get; set; }
        public OperationBuilder<AddColumnOperation> ProductName { get; set; }
        public OperationBuilder<AddColumnOperation> UnitPrice { get; set; }
        public OperationBuilder<AddColumnOperation> Quantity { get; set; }
        public OperationBuilder<AddColumnOperation> LineTotal { get; set; }
    }
}
