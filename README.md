# GIBS.Module.Shop

A simple shopping cart for [Oqtane](https://www.oqtane.org). It has a customer-facing **Shop** storefront and a **BackOffice** module for products, orders and settings. Shipping rates come from Shippo and payment is taken through Stripe Checkout.

## Features

**Storefront (Shop module)**

- Paged product grid (9 per page, using the Oqtane Pager) with image, name, short description and price
- Product images and names link to a product details view with the full rich-text description
- Add to cart with a quantity field on both the grid and the details view
- Cart link with a live item count at the top of the storefront
- Cart page: change quantities, remove items, continue to checkout
- Browser-stored cart (no account needed), cleared automatically after confirmed payment
- Guest checkout with optional registration prompt
- Shipping rates from Shippo (UPS, USPS and other carriers) shown as selectable options
- Order summary with subtotal, a configurable sales tax line, shipping and total (see [Sales tax](#sales-tax))
- Secure payment on Stripe-hosted Checkout, with a cancel path back to checkout
- Order confirmation page that shows paid, pending, failed, expired or not-found states and re-checks automatically
- Helpful messages when the shop, shipping or payment has not been configured yet
- Localized text through Oqtane resource files

**BackOffice module**

- Product management: list, add and edit products
- Order management: order list, order details and items, payment information and manual status changes
- Orders flagged for review when something needs attention
- Settings for the ship-from address, shipping box, carriers and API credentials
- One BackOffice can serve several storefronts

**Server**

- Products with zero inventory show an **Out of stock** badge and a disabled **Add to cart** button
- Server-side price, inventory and weight validation; client-supplied prices are never trusted
- Quote re-validation before payment
- Signature-verified, replay-safe Stripe webhook with transactional updates
- Rate limiting on shipping quotes
- Database migrations for SQL Server, SQLite, MySQL and PostgreSQL through Oqtane's multi-database support

## Contents

- [Features](#features)
- [How it fits together](#how-it-fits-together)
- [Storefront and cart](#storefront-and-cart)
- [Checkout and payment](#checkout-and-payment)
- [Orders](#orders)
- [Products](#products)
- [BackOffice settings](#backoffice-settings)
- [API reference](#api-reference)
- [Security notes](#security-notes)
- [Data schema and upgrades](#data-schema-and-upgrades)

## How it fits together

| Module | Purpose |
| --- | --- |
| **Shop** | Public storefront: product list, product details, cart and checkout. |
| **BackOffice** | Administration: products, orders, shipping and payment settings. |

- Add the BackOffice module to an administrator page and manage products and orders there.
- In each storefront's Shop settings, select the BackOffice instance whose active products it should display. Multiple storefronts can share one BackOffice.
- Linking requires edit permission on both modules and records an approval in the BackOffice. If the selection is missing or unavailable, Shop editors are prompted to select an available BackOffice and save the Shop settings.
- Approval persists if the storefront changes its selection. To revoke it, delete the private `CatalogApproval_<ShopModuleId>` setting from the BackOffice.
- Storefront visitors do not need BackOffice access. Managing products and orders requires permissions on the BackOffice module.
- Products and orders are scoped to the **BackOffice** module ID. Data previously created under a Shop module ID is not reassigned automatically and needs a separate migration before it appears in the BackOffice.
- Product and catalog API requests use the `Product` controller route. Callers of the former `Shop` controller route must update their URLs.

## Storefront and cart

- The product list links to a details view. The short description is shown as text; the full rich-text description appears on the details view. Only trusted BackOffice editors should author rich-text descriptions.
- The cart is stored in the visitor's browser, scoped to the site and Shop module. It is not shared across browsers or devices and is lost if browser storage is cleared.
- Products and the cart are shown through query-string views of the same page: `shop<id>product=<productId>` (details), `shop<id>cart=1` (cart), `shop<id>checkout=1` (checkout) and `shop<id>order=<orderNumber>` (confirmation), where `<id>` is the Shop module ID.
- Each product has a quantity field and an **Add to cart** button. The cart link at the top right shows the number of items.
- Customers can update quantities or remove items in the cart.
- The cart is cleared only after the server confirms payment.
- A cancelled payment returns the customer to checkout with a notice; the cart is unchanged.
- If the BackOffice link or shipping settings are missing, visitors see a neutral unavailable message and editors see what to configure.

## Checkout and payment

### Checkout flow

1. **Guest checkout** collects an email and a US shipping address. Registration is offered when the site allows it; it preserves the browser cart, but checkout details must be re-entered.
2. The server validates current catalog prices, quantities, inventory and product weights, then sends the shipping address and package to **Shippo** to obtain rates. Rates and the subtotal are the amounts charged.
3. Before payment the server re-checks prices, inventory, weights and the selected rate, and asks the customer to review if anything changed.
4. Checkout creates a pending order and redirects the customer to a **Stripe-hosted Checkout** page. Card details never reach this site.
5. A flat sales tax, if configured, is added to the item subtotal and charged as its own line (see [Sales tax](#sales-tax)).
6. The customer returns to the storefront, which shows the confirmed, pending or failed result.

Checkout details are not saved until the customer proceeds to payment.

### Checkout form

The form is split into numbered steps: contact and shipping address, then shipping method, with a sticky order summary and the payment button beside it. Customers click **Get rates** to request shipping options.

- Fields: email, full name, street address, apartment or suite, city, state or territory and ZIP code. The country is fixed to the United States.
- Changing the address clears the quoted rates so they are recalculated.
- Rates appear as selectable cards with carrier, service, estimated days and price. A single rate is selected automatically.
- Customers must select a rate before the **Pay securely with Stripe** button will proceed.
- If prices, inventory or the selected rate changed, the quote is refreshed and the customer is asked to review before paying.
- Messages cover an invalid address or cart, unavailable items, shipping not configured, no rates for the address, too many requests, and payment not configured or unavailable.
- Your shipping address is shared with Shippo (rates) and Stripe (payment).

### Stripe setup

1. Enter the Stripe **secret key** and the webhook **signing secret** in the [BackOffice settings](#backoffice-settings).
2. Optional: configure a sales tax in the BackOffice settings (see [Sales tax](#sales-tax)).
3. Create a webhook endpoint:

   ```text
   https://<your-site>/api/gibsshop/stripe/webhook/<BackOfficeModuleId>
   ```

   Include any alias path prefix in the URL. Select these events:

   - `checkout.session.completed`
   - `checkout.session.async_payment_succeeded`
   - `checkout.session.async_payment_failed`
   - `checkout.session.expired`

4. Save the endpoint's signing secret (`whsec_...`) in the BackOffice settings.

Stripe stores the guest's name, email and address as a Stripe Customer.

### Sales tax

Sales tax is calculated by this module, not by Stripe Tax. In the BackOffice settings enter a **Tax label** (for example `Mass Sales Tax`; defaults to `Sales tax`) and a **Tax percentage** without a percent sign (`6.25` means 6.25%, up to four decimals). Leave the percentage blank for no tax.

- One flat rate applies to every order, regardless of the shipping destination.
- Tax is calculated on the item subtotal only; shipping is not taxed. It is rounded to the cent (half away from zero).
- The customer sees the tax line on the checkout summary, and it appears as its own line item, such as `Mass Sales Tax (6.25%)`, on the Stripe payment page.
- The tax amount is stored on the order. The label and rate are not stored per order, so past orders keep their amount if you change the rate later.
- The rate is re-checked before payment; if it changed since the quote, the customer is asked to review the new total.
- You collect the tax in your Stripe account and are responsible for reporting and remitting it. Refunds are made in the Stripe Dashboard.

### How payment is confirmed

- The browser's return to the site is **never** trusted as proof of payment: the URL alone cannot mark an order paid.
- There are two confirmation paths, and both read the Checkout Session from Stripe with your secret key and apply it through the same transaction:
  - the **webhook** (signature verified), and
  - the **order confirmation page**, which asks Stripe about a still-pending order while it polls. This confirms payment even if the webhook is delayed or cannot reach the site, such as on a development machine without the Stripe CLI forwarding.
- Each event is recorded once and the paid transition is claimed atomically, so retries, duplicates and the two paths racing each other apply the payment (and decrement inventory) only once.
- An order becomes paid only when Stripe reports the session as paid. The server compares Stripe's subtotal (items plus the tax line), shipping and total with the order and flags any difference for review. Inventory is decremented at that moment.
- The paid transition queues an order confirmation to the buyer and, if configured, an order notification to the BackOffice notification email. Both include order details; administrator messages include any review reason. Duplicate confirmations do not enqueue another email.
- Email uses Oqtane's notification queue and site SMTP settings. Configure SMTP and enable the Oqtane Notification Job for delivery; delivery can be delayed and failed sends remain queued for retry. Existing paid orders are not emailed retroactively.
- The module calls the Stripe REST API directly and pins an API version, so no Stripe SDK is packaged.

### Inventory and orders needing review

Inventory is **not reserved**, so concurrent checkouts can oversell. A paid order is never discarded; it is kept and flagged with a review reason, shown in the BackOffice order list and details, for:

- an inventory shortage,
- an amount mismatch between Stripe and the order, or
- payment received for a cancelled order.

Manual status changes in the BackOffice do not charge a customer or issue a refund. An order that is awaiting payment, failed or expired cannot be marked paid or fulfilled by hand.

### Not handled

- Refunds and partial payments (refund in the Stripe Dashboard).
- Label purchases.
- Purging orders left awaiting payment.
- Shipping to countries other than the United States.

## Orders

Orders are created when the customer proceeds to payment and are numbered `GS-XXXX-XXXX-XXXX` (unique per BackOffice). In the BackOffice, open **Orders** to see the list (order number, customer email, total, status, payment state and creation date, with a *Needs review* badge) and **Details** for the customer, shipping address and method, subtotal, tax, shipping, total, payment reference, paid time, review reason and line items.

| Payment state | Meaning |
| --- | --- |
| None | An order that did not go through online payment. |
| Pending | Sent to Stripe; payment not yet confirmed. Stripe sessions expire after one hour. |
| Paid | Confirmed by Stripe. |
| Failed | An asynchronous payment failed. A pending order is cancelled. |
| Expired | The Stripe session expired unpaid. A pending order is cancelled. |

The order status (Pending, Paid, Fulfilled, Cancelled) can be changed by BackOffice editors, for example to mark an order fulfilled. Stripe moves Pending orders to Paid, Failed or Expired automatically. Paid is final: later failed or expired events do not change it.

## Products

In the BackOffice open **Products** to list products (name, SKU, price, active flag and sort order) and add or edit them.

| Field | Notes |
| --- | --- |
| Name | Required, up to 200 characters. |
| SKU | Optional, up to 50 characters. |
| Short description | Plain text shown in the product grid. |
| Description | Rich text shown on the details view. |
| Price | Non-negative, two decimal places (USD). |
| Image URL | Optional, up to 500 characters. |
| Weight (ounces) | Used to size the Shippo shipment. Products without a weight cannot be shipped. |
| Inventory | Quantity on hand; decremented when payment is confirmed. At zero the storefront shows "Out of stock" and disables Add to cart. |
| Sort order | Lower numbers appear first, then by name. |
| Active | Only active products appear in the storefront. |

## BackOffice settings

| Setting | Notes |
| --- | --- |
| Ship-from address | US address. Can stay blank until configured; once started, contact name, street, city, state or territory, and ZIP code are required. ZIP format is checked, but the address is not verified with a carrier. |
| Shipping box | Fixed box: dimensions in inches and empty weight in ounces. |
| Tax label and percentage | Flat sales tax added to the item subtotal; see [Sales tax](#sales-tax). |
| Carrier controls | UPS, USPS and all other carriers are enabled by default. |
| Administrator notification email | Optional recipient for paid-order notifications; blank disables administrator emails, not buyer confirmations. |
| Stripe secret key | Private setting. |
| Stripe webhook signing secret | Private setting. |
| Shippo API token | Private setting. |

Carrier controls filter the rates Shippo returns; they do not configure carrier accounts or individual services. To allow only specific other carriers, disable all other carriers and enter their Shippo provider names separated by commas (matching ignores case and surrounding spaces). The UPS and USPS checkboxes always control their own rates.

Shops connected to the same BackOffice share these settings. Values previously saved at Shop scope are not copied automatically and remain stored, including any private credentials. Configure the values in the BackOffice and securely remove the old credentials when no longer needed.

Leave a credential field blank to keep the existing value, or use its remove checkbox to delete it.

## API reference

All routes are under Oqtane's module API root. Permissions are enforced on the server and the module ID is checked against the caller's access.

| Route | Method | Access | Purpose |
| --- | --- | --- | --- |
| `Product/catalog/{moduleId}` | GET | View | Active products for a storefront |
| `Product/catalog/{moduleId}/{backOfficeModuleId}` | PUT | Edit | Link a storefront to a BackOffice |
| `Product`, `Product/{id}/{moduleId}` | GET, POST, PUT, DELETE | View for reads, Edit for writes | Product management |
| `Orders/{moduleId}`, `Orders/{moduleId}/{orderId}`, `Orders/{moduleId}/{orderId}/items` | GET | Edit | Order list, order and items |
| `Orders/{moduleId}/{orderId}/status` | PUT | Edit | Change order status |
| `Checkout/quote/{moduleId}` | POST | View | Shipping quote |
| `Checkout/payment/{moduleId}` | POST | View | Create the order and Stripe session |
| `Checkout/status/{moduleId}/{orderNumber}` | GET | View | Payment state of an order |
| `ShopCredentials/{moduleId}` | PUT | Edit | Update private credentials |
| `api/gibsshop/stripe/webhook/{backOfficeModuleId}` | POST | Anonymous, signature required | Stripe webhook |

## Security notes

- Credentials are stored as **private Oqtane module settings, not encrypted**. BackOffice editors and database administrators can access them. Protect database backups and logs, and disable sensitive database request logging.
- The credential update endpoint avoids the standard settings API's value-containing update logs.
- Private settings are omitted from ordinary module exports.
- Use test credentials in test environments and live credentials only in production.
- The quote service has per-process IP (20 per minute), global (120 per minute) and concurrency limits. For multi-server deployments, configure trusted proxy forwarding and apply shared edge rate limits.
- The webhook is anonymous but rejects any request without a valid, recent Stripe signature, and limits the request body size.
- Payment return URLs are built on the server from the site alias and a validated page path.
- Quote and payment requests are limited to 32 KB and 64 KB; the webhook body is size-limited too.
- Checkout and webhook responses are sent with `Cache-Control: no-store`.

## Data schema and upgrades

The initial Oqtane multi-database migration creates four auditable tables: `GIBSShop_Product`, `GIBSShop_CartItem`, `GIBSShop_Order` and `GIBSShop_OrderItem`. The `Product` model maps to the product table and uses `ProductId` as its key. Order items store product name and price snapshots and use a soft product reference.

This initial migration replaces the scaffold migration and is intended for a new installation. Databases that already applied the original migration need a separate upgrade or a fresh database.

| Version | Changes |
| --- | --- |
| 1.0.1 | Adds product weight in ounces and inventory, defaulting to zero for existing products. Enter the correct values in the BackOffice. |
| 1.0.2 | Adds order payment fields (payment state, Stripe Checkout Session, shipping method, paid time and a review flag), a unique order number per BackOffice, and the `GIBSShop_StripeEvent` table that makes webhook processing replay-safe. |
| 1.0.3 | No schema changes. Adds a module-calculated sales tax (label and percentage settings), and the order confirmation page now confirms payment directly with Stripe in addition to the webhook. |