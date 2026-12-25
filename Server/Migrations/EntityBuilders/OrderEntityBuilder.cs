using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Migrations.Operations;
using Microsoft.EntityFrameworkCore.Migrations.Operations.Builders;
using Oqtane.Databases.Interfaces;
using Oqtane.Migrations;
using Oqtane.Migrations.EntityBuilders;

namespace GIBS.Module.Shop.Migrations.EntityBuilders
{
    public class OrderEntityBuilder : AuditableBaseEntityBuilder<OrderEntityBuilder>
    {
        private const string _entityTableName = "GIBSShop_Order";
        private readonly PrimaryKey<OrderEntityBuilder> _primaryKey = new("PK_GIBSShop_Order", x => x.OrderId);
        private readonly ForeignKey<OrderEntityBuilder> _moduleForeignKey = new("FK_GIBSShop_Order_Module", x => x.ModuleId, "Module", "ModuleId", ReferentialAction.Cascade);

        public OrderEntityBuilder(MigrationBuilder migrationBuilder, IDatabase database) : base(migrationBuilder, database)
        {
            EntityTableName = _entityTableName;
            PrimaryKey = _primaryKey;
            ForeignKeys.Add(_moduleForeignKey);
        }

        protected override OrderEntityBuilder BuildTable(ColumnsBuilder table)
        {
            OrderId = AddAutoIncrementColumn(table, "OrderId");
            ModuleId = AddIntegerColumn(table, "ModuleId");
            OrderNumber = AddStringColumn(table, "OrderNumber", 50);
            UserId = AddIntegerColumn(table, "UserId", true);
            CustomerEmail = AddStringColumn(table, "CustomerEmail", 256);
            CustomerName = AddStringColumn(table, "CustomerName", 200, true);
            ShippingAddress = AddMaxStringColumn(table, "ShippingAddress", true);
            SubTotal = AddDecimalColumn(table, "SubTotal", 18, 2);
            TaxAmount = AddDecimalColumn(table, "TaxAmount", 18, 2);
            ShippingAmount = AddDecimalColumn(table, "ShippingAmount", 18, 2);
            TotalAmount = AddDecimalColumn(table, "TotalAmount", 18, 2);
            Status = AddStringColumn(table, "Status", 50);
            PaymentReference = AddStringColumn(table, "PaymentReference", 200, true);
            AddAuditableColumns(table);
            return this;
        }

        public OperationBuilder<AddColumnOperation> OrderId { get; set; }
        public OperationBuilder<AddColumnOperation> ModuleId { get; set; }
        public OperationBuilder<AddColumnOperation> OrderNumber { get; set; }
        public OperationBuilder<AddColumnOperation> UserId { get; set; }
        public OperationBuilder<AddColumnOperation> CustomerEmail { get; set; }
        public OperationBuilder<AddColumnOperation> CustomerName { get; set; }
        public OperationBuilder<AddColumnOperation> ShippingAddress { get; set; }
        public OperationBuilder<AddColumnOperation> SubTotal { get; set; }
        public OperationBuilder<AddColumnOperation> TaxAmount { get; set; }
        public OperationBuilder<AddColumnOperation> ShippingAmount { get; set; }
        public OperationBuilder<AddColumnOperation> TotalAmount { get; set; }
        public OperationBuilder<AddColumnOperation> Status { get; set; }
        public OperationBuilder<AddColumnOperation> PaymentReference { get; set; }
    }
}
