using System;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Oqtane.Databases.Interfaces;
using Oqtane.Migrations;
using GIBS.Module.Shop.Migrations.EntityBuilders;
using GIBS.Module.Shop.Repository;

namespace GIBS.Module.Shop.Migrations
{
    [DbContext(typeof(ShopContext))]
    [Migration("GIBS.Module.Shop.01.00.02.00")]
    public class AddOrderPayments : MultiDatabaseMigration
    {
        public AddOrderPayments(IDatabase database) : base(database)
        {
        }

        protected override void Up(MigrationBuilder migrationBuilder)
        {
            var order = new OrderEntityBuilder(migrationBuilder, ActiveDatabase);
            order.AddStringColumn("PaymentState", 30, false, true, "None");
            order.AddStringColumn("StripeSessionId", 255, true, false);
            order.AddStringColumn("ShippingCarrier", 100, true);
            order.AddStringColumn("ShippingService", 100, true);
            order.AddDateTimeColumn("PaidOn", true);
            order.AddStringColumn("ReviewReason", 500, true);
            order.AddIndex("IX_GIBSShop_Order_ModuleId_OrderNumber", new[] { "ModuleId", "OrderNumber" }, true);
            order.AddIndex("IX_GIBSShop_Order_StripeSessionId", "StripeSessionId");

            var stripeEvent = new StripeEventEntityBuilder(migrationBuilder, ActiveDatabase);
            stripeEvent.Create();
            stripeEvent.AddIndex("IX_GIBSShop_StripeEvent_ModuleId_EventId", new[] { "ModuleId", "EventId" }, true);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            new StripeEventEntityBuilder(migrationBuilder, ActiveDatabase).Drop();
            var order = new OrderEntityBuilder(migrationBuilder, ActiveDatabase);
            order.DropIndex("IX_GIBSShop_Order_StripeSessionId");
            order.DropIndex("IX_GIBSShop_Order_ModuleId_OrderNumber");
            order.DropColumn("ReviewReason");
            order.DropColumn("PaidOn");
            order.DropColumn("ShippingService");
            order.DropColumn("ShippingCarrier");
            order.DropColumn("StripeSessionId");
            order.DropColumn("PaymentState");
        }
    }
}
