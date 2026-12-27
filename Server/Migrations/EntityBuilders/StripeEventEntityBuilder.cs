using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Migrations.Operations;
using Microsoft.EntityFrameworkCore.Migrations.Operations.Builders;
using Oqtane.Databases.Interfaces;
using Oqtane.Migrations;
using Oqtane.Migrations.EntityBuilders;

namespace GIBS.Module.Shop.Migrations.EntityBuilders
{
    public class StripeEventEntityBuilder : BaseEntityBuilder<StripeEventEntityBuilder>
    {
        private const string _entityTableName = "GIBSShop_StripeEvent";
        private readonly PrimaryKey<StripeEventEntityBuilder> _primaryKey = new("PK_GIBSShop_StripeEvent", x => x.StripeEventId);
        private readonly ForeignKey<StripeEventEntityBuilder> _moduleForeignKey = new("FK_GIBSShop_StripeEvent_Module", x => x.ModuleId, "Module", "ModuleId", ReferentialAction.Cascade);

        public StripeEventEntityBuilder(MigrationBuilder migrationBuilder, IDatabase database) : base(migrationBuilder, database)
        {
            EntityTableName = _entityTableName;
            PrimaryKey = _primaryKey;
            ForeignKeys.Add(_moduleForeignKey);
        }

        protected override StripeEventEntityBuilder BuildTable(ColumnsBuilder table)
        {
            StripeEventId = AddAutoIncrementColumn(table, "StripeEventId");
            ModuleId = AddIntegerColumn(table, "ModuleId");
            EventId = AddStringColumn(table, "EventId", 255, false, false);
            EventType = AddStringColumn(table, "EventType", 100, false, false);
            OrderId = AddIntegerColumn(table, "OrderId", true);
            ProcessedOn = AddDateTimeColumn(table, "ProcessedOn");
            Outcome = AddStringColumn(table, "Outcome", 500, true);
            return this;
        }

        public OperationBuilder<AddColumnOperation> StripeEventId { get; set; }
        public OperationBuilder<AddColumnOperation> ModuleId { get; set; }
        public OperationBuilder<AddColumnOperation> EventId { get; set; }
        public OperationBuilder<AddColumnOperation> EventType { get; set; }
        public OperationBuilder<AddColumnOperation> OrderId { get; set; }
        public OperationBuilder<AddColumnOperation> ProcessedOn { get; set; }
        public OperationBuilder<AddColumnOperation> Outcome { get; set; }
    }
}
