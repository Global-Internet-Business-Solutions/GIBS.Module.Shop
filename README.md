# GIBS.Module.Shop

## Data schema

The initial Oqtane multi-database migration creates four auditable tables:
`GIBSShop_Product`, `GIBSShop_CartItem`, `GIBSShop_Order`, and
`GIBSShop_OrderItem`. The `Product` model maps to the product table and uses
`ProductId` as its key. Order items have fields for product name
and price snapshots and use a soft product reference.

This initial migration replaces the scaffold migration and is intended for a
new installation; databases that already applied the original migration need a
separate upgrade or a fresh database.

Add the Shop BackOffice module to an administrator page and manage products and
orders there. In each storefront's Shop settings, select the BackOffice instance
whose active products it should display. Multiple storefronts can use the same
BackOffice. Linking requires edit permission on both modules and records approval
in the BackOffice. Approval persists if the storefront changes its selection;
to revoke it, delete the private `CatalogApproval_<ShopModuleId>` setting from
the BackOffice. Storefront visitors do not need BackOffice access; order and
product management still require permissions on the BackOffice module. Manual
status changes do not verify payment, charge a customer, or issue a refund.

Products and orders are scoped to the BackOffice module ID. Data previously
created under a Shop module ID is not automatically reassigned and needs a
separate migration before it appears in the BackOffice. The storefront displays
the short description as text and the full rich-text description on the product
details view. Only trusted BackOffice editors should author rich-text descriptions.

Product and catalog API requests use the `Product` controller route; callers of
its former `Shop` controller route must update their URLs.

The storefront cart is stored in the visitor's browser, scoped to the site and
Shop module. It is not shared across browsers or devices and can be lost when
browser storage is cleared. Customers can update quantities or remove items in
the cart. Prices and availability are taken from the current catalog;
unavailable items can be removed from the cart. Server-side cart identity,
checkout, snapshot creation, payment processing, and store
configuration have not been implemented. Store configuration is intended to use
Oqtane module settings, not a separate
table. Oqtane private settings are omitted from ordinary module exports but are
not a dedicated encrypted secret store. Payment credential storage and handling
must be designed before keys are added.