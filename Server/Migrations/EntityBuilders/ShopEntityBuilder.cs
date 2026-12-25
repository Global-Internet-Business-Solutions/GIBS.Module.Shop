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
        private const string _entityTableName = "GIBSShop_Product";
        private readonly PrimaryKey<ShopEntityBuilder> _primaryKey = new("PK_GIBSShop_Product", x => x.ProductId);
        private readonly ForeignKey<ShopEntityBuilder> _moduleForeignKey = new("FK_GIBSShop_Product_Module", x => x.ModuleId, "Module", "ModuleId", ReferentialAction.Cascade);

        public ShopEntityBuilder(MigrationBuilder migrationBuilder, IDatabase database) : base(migrationBuilder, database)
        {
            EntityTableName = _entityTableName;
            PrimaryKey = _primaryKey;
            ForeignKeys.Add(_moduleForeignKey);
        }

        protected override ShopEntityBuilder BuildTable(ColumnsBuilder table)
        {
            ProductId = AddAutoIncrementColumn(table, "ProductId");
            ModuleId = AddIntegerColumn(table, "ModuleId");
            Sku = AddStringColumn(table, "Sku", 50, true);
            Name = AddStringColumn(table, "Name", 200);
            ShortDescription = AddStringColumn(table, "ShortDescription", 500, true);
            Description = AddMaxStringColumn(table, "Description", true);
            Price = AddDecimalColumn(table, "Price", 18, 2);
            ImageUrl = AddStringColumn(table, "ImageUrl", 500, true);
            IsActive = AddBooleanColumn(table, "IsActive");
            SortOrder = AddIntegerColumn(table, "SortOrder");
            AddAuditableColumns(table);
            return this;
        }

        public OperationBuilder<AddColumnOperation> ProductId { get; set; }
        public OperationBuilder<AddColumnOperation> ModuleId { get; set; }
        public OperationBuilder<AddColumnOperation> Sku { get; set; }
        public OperationBuilder<AddColumnOperation> Name { get; set; }
        public OperationBuilder<AddColumnOperation> ShortDescription { get; set; }
        public OperationBuilder<AddColumnOperation> Description { get; set; }
        public OperationBuilder<AddColumnOperation> Price { get; set; }
        public OperationBuilder<AddColumnOperation> ImageUrl { get; set; }
        public OperationBuilder<AddColumnOperation> IsActive { get; set; }
        public OperationBuilder<AddColumnOperation> SortOrder { get; set; }
    }
}
