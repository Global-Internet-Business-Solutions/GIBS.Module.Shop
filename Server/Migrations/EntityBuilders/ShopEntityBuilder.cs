using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Migrations.Operations;
using Microsoft.EntityFrameworkCore.Migrations.Operations.Builders;
using Oqtane.Databases.Interfaces;
using Oqtane.Migrations;
using Oqtane.Migrations.EntityBuilders;

namespace GIBS.Module.Shop.Migrations.EntityBuilders
{
    public class ShopEntityBuilder : AuditableBaseEntityBuilder<ShopEntityBuilder>
    {
        private const string _entityTableName = "GIBSShop";
        private readonly PrimaryKey<ShopEntityBuilder> _primaryKey = new("PK_GIBSShop", x => x.ShopId);
        private readonly ForeignKey<ShopEntityBuilder> _moduleForeignKey = new("FK_GIBSShop_Module", x => x.ModuleId, "Module", "ModuleId", ReferentialAction.Cascade);

        public ShopEntityBuilder(MigrationBuilder migrationBuilder, IDatabase database) : base(migrationBuilder, database)
        {
            EntityTableName = _entityTableName;
            PrimaryKey = _primaryKey;
            ForeignKeys.Add(_moduleForeignKey);
        }

        protected override ShopEntityBuilder BuildTable(ColumnsBuilder table)
        {
            ShopId = AddAutoIncrementColumn(table,"ShopId");
            ModuleId = AddIntegerColumn(table,"ModuleId");
            Name = AddMaxStringColumn(table,"Name");
            AddAuditableColumns(table);
            return this;
        }

        public OperationBuilder<AddColumnOperation> ShopId { get; set; }
        public OperationBuilder<AddColumnOperation> ModuleId { get; set; }
        public OperationBuilder<AddColumnOperation> Name { get; set; }
    }
}
